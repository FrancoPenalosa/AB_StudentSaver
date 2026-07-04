using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using MySqlConnector;
using StudentSaver.Helpers;
using StudentSaver.Models;

namespace StudentSaver.Windows;

public partial class MissionsWindow : Window
{
    private string _filter = "Active";
    private readonly List<MissionCard> _missions = new();

    public MissionsWindow()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadMissionsAsync();
    }

    private async Task LoadMissionsAsync()
    {
        try
        {
            await using var con = DatabaseHelper.GetConnection();
            await con.OpenAsync();

            await EnsureCloverRowAsync(con);
            await LoadTotalDropletsAsync(con);
            await LoadMissionCardsAsync(con);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Mission page error: " + ex.Message, "StudentSaver", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async Task EnsureCloverRowAsync(MySqlConnection con)
    {
        var cmd = new MySqlCommand(@"
            INSERT INTO Clover(UserID, DropletBalance, CurrentProgress, GrowthLevel)
            VALUES(@u, 0, 0, 1)
            ON DUPLICATE KEY UPDATE UserID = UserID;", con);

        cmd.Parameters.AddWithValue("@u", UserSession.UserID);
        await cmd.ExecuteNonQueryAsync();
    }

    private async Task LoadTotalDropletsAsync(MySqlConnection con)
    {
        var cmd = new MySqlCommand(@"
            SELECT IFNULL(DropletBalance, 0)
            FROM Clover
            WHERE UserID = @u;", con);

        cmd.Parameters.AddWithValue("@u", UserSession.UserID);
        var result = await cmd.ExecuteScalarAsync();

        TotalDropletsText.Text = Convert.ToInt32(result ?? 0).ToString();
    }

    private async Task LoadMissionCardsAsync(MySqlConnection con)
    {
        _missions.Clear();

        string filterSql = _filter switch
        {
            "Active" => "WHERE m.IsActive = 1 AND mc.CompletionID IS NULL",
            "Completed" => "WHERE mc.CompletionID IS NOT NULL",
            _ => "WHERE m.IsActive = 1 OR mc.CompletionID IS NOT NULL"
        };

        var cmd = new MySqlCommand($@"
            SELECT 
                m.MissionID,
                m.Title,
                IFNULL(m.Description, '') AS Description,
                m.DropletsReward,
                m.IsActive,
                mc.CompletionID IS NOT NULL AS IsCompleted
            FROM Missions m
            LEFT JOIN MissionCompletions mc
                ON mc.MissionID = m.MissionID
                AND mc.UserID = @u
            {filterSql}
            ORDER BY IsCompleted ASC, m.MissionID DESC;", con);

        cmd.Parameters.AddWithValue("@u", UserSession.UserID);

        await using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            bool completed = reader.GetBoolean("IsCompleted");
            bool active = reader.GetBoolean("IsActive");

            _missions.Add(new MissionCard
            {
                MissionID = reader.GetInt32("MissionID"),
                Title = reader.GetString("Title"),
                Description = reader.GetString("Description"),
                DropletsReward = reader.GetInt32("DropletsReward"),
                CanComplete = active && !completed,
                ButtonText = completed ? "Completed" : "Complete",
                StatusText = completed ? "Completed" : active ? "Active mission" : "Inactive mission"
            });
        }

        MissionsList.ItemsSource = null;
        MissionsList.ItemsSource = _missions;

        MissionStatusText.Text = _missions.Count == 0
            ? "No missions found"
            : $"Showing {_filter.ToLower()} missions";
    }

    private async void CompleteMission_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || button.Tag is null)
            return;

        int missionId = Convert.ToInt32(button.Tag);

        try
        {
            await using var con = DatabaseHelper.GetConnection();
            await con.OpenAsync();
            await using var transaction = await con.BeginTransactionAsync();

            var rewardCmd = new MySqlCommand(@"
                SELECT DropletsReward
                FROM Missions
                WHERE MissionID = @m
                AND IsActive = 1;", con, transaction);

            rewardCmd.Parameters.AddWithValue("@m", missionId);

            var rewardObj = await rewardCmd.ExecuteScalarAsync();

            if (rewardObj is null)
            {
                await transaction.RollbackAsync();
                MessageBox.Show("This mission is no longer active.", "StudentSaver");
                return;
            }

            int reward = Convert.ToInt32(rewardObj);

            var insertCmd = new MySqlCommand(@"
                INSERT INTO MissionCompletions
                (
                    MissionID,
                    UserID,
                    DropletsAwarded
                )
                SELECT
                    @m,
                    @u,
                    @d
                WHERE NOT EXISTS
                (
                    SELECT 1
                    FROM MissionCompletions
                    WHERE MissionID = @m
                    AND UserID = @u
                );", con, transaction);

            insertCmd.Parameters.AddWithValue("@m", missionId);
            insertCmd.Parameters.AddWithValue("@u", UserSession.UserID);
            insertCmd.Parameters.AddWithValue("@d", reward);

            int inserted = await insertCmd.ExecuteNonQueryAsync();

            if (inserted == 0)
            {
                await transaction.RollbackAsync();
                MessageBox.Show("You already completed this mission.", "StudentSaver");
                await LoadMissionsAsync();
                return;
            }

            var cloverCmd = new MySqlCommand(@"
                UPDATE Clover
                SET
                    DropletBalance = DropletBalance + @d,
                    CurrentProgress = CurrentProgress + @d
                WHERE UserID = @u;", con, transaction);

            cloverCmd.Parameters.AddWithValue("@u", UserSession.UserID);
            cloverCmd.Parameters.AddWithValue("@d", reward);

            await cloverCmd.ExecuteNonQueryAsync();

            await transaction.CommitAsync();

            MessageBox.Show($"Mission completed! You earned {reward} droplets.", "StudentSaver");
            await LoadMissionsAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Could not complete mission: " + ex.Message, "StudentSaver", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void ActiveFilter_Click(object sender, RoutedEventArgs e)
    {
        _filter = "Active";
        SetFilterButton(ActiveFilterButton);
        await LoadMissionsAsync();
    }

    private async void CompletedFilter_Click(object sender, RoutedEventArgs e)
    {
        _filter = "Completed";
        SetFilterButton(CompletedFilterButton);
        await LoadMissionsAsync();
    }

    private async void AllFilter_Click(object sender, RoutedEventArgs e)
    {
        _filter = "All";
        SetFilterButton(AllFilterButton);
        await LoadMissionsAsync();
    }

    private void SetFilterButton(Button selected)
    {
        ActiveFilterButton.Background = System.Windows.Media.Brushes.White;
        CompletedFilterButton.Background = System.Windows.Media.Brushes.White;
        AllFilterButton.Background = System.Windows.Media.Brushes.White;

        ActiveFilterButton.Foreground =
            (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString("#4F8E5C")!;

        CompletedFilterButton.Foreground = ActiveFilterButton.Foreground;
        AllFilterButton.Foreground = ActiveFilterButton.Foreground;

        selected.Background =
            (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString("#B9E35A")!;

        selected.Foreground =
            (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString("#315E3E")!;
    }

    private void Transactions_Click(object sender, RoutedEventArgs e)
    {
        new HomeWindow().Show();
        Close();
    }

    private void Analytics_Click(object sender, RoutedEventArgs e)
    {
        new AnalyticsWindow().Show();
        Close();
    }

    private void Streaks_Click(object sender, RoutedEventArgs e)
    {
        new StreakMissionWindow().Show();
        Close();
    }

    public class MissionCard
    {
        public int MissionID { get; set; }
        public string Title { get; set; } = "";
        public string Description { get; set; } = "";
        public int DropletsReward { get; set; }
        public bool CanComplete { get; set; }
        public string ButtonText { get; set; } = "Complete";
        public string StatusText { get; set; } = "Active mission";
    }
}

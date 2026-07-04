using MySqlConnector;
using StudentSaver.Helpers;
using StudentSaver.Models;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace StudentSaver.Windows;

public partial class StreakMissionWindow : Window
{
    private readonly CloverLevel[] _levels =
    {
        new(1, "Seed", 0, "/Assets/Clover/Seed.png"),
        new(2, "Sprout", 10, "/Assets/Clover/Sprout.png"),
        new(3, "Clover", 50, "/Assets/Clover/Clover.png"),
        new(4, "Blooming Clover", 100, "/Assets/Clover/Blooming Clover.png"),
        new(5, "Flourishing Clover", 150, "/Assets/Clover/Flourishing clover.png")
    };

    private int _DropletBalance;
    private int _currentProgress;
    private int _GrowthLevel = 1;
    public StreakMissionWindow()
    {
        InitializeComponent();
        MonthText.Text = $"▦   {DateTime.Now:MMMM, yyyy}   ▼";
        SetupUserHeader();
        Loaded += async (_, _) => await LoadPageAsync();
    }

    private void SetupUserHeader()
    {
        string displayName = string.IsNullOrWhiteSpace(UserSession.FullName) ? UserSession.Username : UserSession.FullName;
        string firstName = displayName?.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "User";
        string initial = firstName.Length > 0 ? firstName[0].ToString().ToUpper() : "U";

        WelcomeText.Text = $"Welcome back, {firstName}!";
        ProfileCircleButton.Content = initial;
        ProfileInitialText.Text = initial;
        ProfileFirstNameText.Text = firstName;
        ProfileFullNameText.Text = string.IsNullOrWhiteSpace(displayName) ? "StudentSaver User" : displayName;
        ProfileOccupationText.Text = string.IsNullOrWhiteSpace(UserSession.Occupation) ? "Student" : UserSession.Occupation;
    }

    private async Task LoadPageAsync()
    {
        try
        {
            await using var con = DatabaseHelper.GetConnection();
            await con.OpenAsync();

            await EnsureCloverLevelsAsync(con);
            await EnsureCloverRowAsync(con);
            await LoadSummaryCardsAsync(con);
            await LoadCloverAsync(con);
            UpdateUi();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Streak page error: " + ex.Message, "StudentSaver", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async Task EnsureCloverLevelsAsync(MySqlConnection con)
    {
        var cmd = new MySqlCommand(@"
            INSERT IGNORE INTO CloverLevels(LevelID, LevelName, RequiredDroplets, ImagePath) VALUES
            (1, 'Seed', 0, '/Assets/Clover/Seed.png'),
            (2, 'Sprout', 10, '/Assets/Clover/Sprout.png'),
            (3, 'Clover', 50, '/Assets/Clover/Clover.png'),
            (4, 'Blooming Clover', 100, '/Assets/Clover/Blooming Clover.png'),
            (5, 'Flourishing Clover', 150, '/Assets/Clover/Flourishing clover.png');", con);
        await cmd.ExecuteNonQueryAsync();
    }

    private async Task EnsureCloverRowAsync(MySqlConnection con)
    {
        var cmd = new MySqlCommand(@"
        INSERT INTO Clover
        (
            UserID,
            DropletBalance,
            CurrentProgress,
            GrowthLevel
        )
        VALUES
        (
            @u,
            0,
            0,
            1
        )
        ON DUPLICATE KEY UPDATE
            UserID = UserID;", con);

        cmd.Parameters.AddWithValue("@u", UserSession.UserID);
        await cmd.ExecuteNonQueryAsync();
    }

    private async Task LoadCloverAsync(MySqlConnection con)
    {
        var cmd = new MySqlCommand(@"
            SELECT IFNULL(DropletBalance,0), IFNULL(CurrentProgress,0), IFNULL(GrowthLevel,1)
            FROM Clover
            WHERE UserID=@u;", con);
        cmd.Parameters.AddWithValue("@u", UserSession.UserID);

        await using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            _DropletBalance = reader.GetInt32(0);
            _currentProgress = reader.GetInt32(1);
            _GrowthLevel= reader.GetInt32(2);
        }
    }

    private async Task LoadSummaryCardsAsync(MySqlConnection con)
    {
        decimal allowance = await GetDecimalAsync(con,
            "SELECT IFNULL(SUM(BudgetLimit),0) FROM Allowances WHERE UserID=@u");

        decimal savings = await GetDecimalAsync(con,
            "SELECT IFNULL(SUM(Balance),0) FROM Savings WHERE UserID=@u");

        decimal spent = await GetDecimalAsync(con, @"
        SELECT IFNULL(SUM(Amount),0)
        FROM Expense
        WHERE UserID=@u
          AND MONTH(ExpenseDateTime)=MONTH(CURDATE())
          AND YEAR(ExpenseDateTime)=YEAR(CURDATE())");

        decimal remaining = allowance + savings - spent;

        AllowanceText.Text = $"₱{allowance:N2}";
        SavingsText.Text = $"₱{savings:N2}";
        SpentText.Text = $"-₱{spent:N2}";
        RemainingText.Text = $"₱{remaining:N2}";
    }

    private async Task<decimal> GetDecimalAsync(MySqlConnection con, string sql)
    {
        var cmd = new MySqlCommand(sql, con);
        cmd.Parameters.AddWithValue("@u", UserSession.UserID);
        object? result = await cmd.ExecuteScalarAsync();
        return Convert.ToDecimal(result ?? 0);
    }

    private void UpdateUi()
    {
        _GrowthLevel  = GetLevelFromProgress(_currentProgress);
        var currentLevel = _levels.First(l => l.GrowthLevel== _GrowthLevel);
        var nextLevel = _levels.FirstOrDefault(l => l.GrowthLevel== _GrowthLevel + 1);
        int target = nextLevel?.RequiredDroplets ?? _levels[^1].RequiredDroplets;

        TotalDropletsText.Text = _DropletBalance.ToString();
        CloverImage.Source = new BitmapImage(new Uri(currentLevel.ImagePath, UriKind.Relative));

        WaterProgressBar.Maximum = target;
        WaterProgressBar.Value = Math.Min(_currentProgress, target);
        ProgressText.Text = _GrowthLevel  >= 5 ? "Full" : $"{_currentProgress}/{target}";

        SetLevelCard(1, _GrowthLevel  >= 1);
        SetLevelCard(2, _GrowthLevel >= 2);
        SetLevelCard(3, _GrowthLevel >= 3);
        SetLevelCard(4, _GrowthLevel >= 4);
        SetLevelCard(5, _GrowthLevel >= 5);
    }

    private int GetLevelFromProgress(int progress)
    {
        return _levels.Where(l => progress >= l.RequiredDroplets)
                      .OrderByDescending(l => l.GrowthLevel)
                      .First().GrowthLevel;
    }

    private void SetLevelCard(int level, bool unlocked)
    {
        var card = level switch
        {
            1 => Level1Card,
            2 => Level2Card,
            3 => Level3Card,
            4 => Level4Card,
            _ => Level5Card
        };

        var text = level switch
        {
            1 => Level1Text,
            2 => Level2Text,
            3 => Level3Text,
            4 => Level4Text,
            _ => Level5Text
        };

        string name = _levels[level - 1].LevelName;
        text.Text = $"{(unlocked ? "🔓" : "🔒")}  Lv. {level} ☘ {name}";
        text.Foreground = (Brush)new BrushConverter().ConvertFromString(unlocked ? "#5F9D68" : "#98C979")!;
        card.Background = (Brush)new BrushConverter().ConvertFromString(unlocked ? "White" : "#DDF7A9")!;
    }

    private async void WaterPlant_Click(object sender, RoutedEventArgs e)
    {
        if (_DropletBalance  <= 0)
        {
            MessageBox.Show("You do not have unused droplets yet. Complete missions first.", "StudentSaver");
            return;
        }

        try
        {
            await using var con = DatabaseHelper.GetConnection();
            await con.OpenAsync();
            await using var transaction = await con.BeginTransactionAsync();

            int newProgress = _currentProgress + _DropletBalance;
            int newLevel = GetLevelFromProgress(newProgress);

            var cmd = new MySqlCommand(@"
    UPDATE Clover
    SET CurrentProgress=@progress,
        GrowthLevel=@level,
        DropletBalance=0
    WHERE UserID=@u;", con, transaction);
            cmd.Parameters.AddWithValue("@progress", newProgress);
            cmd.Parameters.AddWithValue("@level", newLevel);
            cmd.Parameters.AddWithValue("@u", UserSession.UserID);
            await cmd.ExecuteNonQueryAsync();

            await transaction.CommitAsync();

            _currentProgress = newProgress;
            _GrowthLevel = newLevel;
            _DropletBalance = 0;
            UpdateUi();

            MessageBox.Show("All unused droplets were added to your clover.", "StudentSaver");
        }
        catch (Exception ex)
        {
            MessageBox.Show("Could not water plant: " + ex.Message, "StudentSaver", MessageBoxButton.OK, MessageBoxImage.Error);
        }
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

    private void Missions_Click(object sender, RoutedEventArgs e)
    {
        new MissionsWindow().Show();
        Close();
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e)
    {
        await LoadPageAsync();
    }

    private void Notifications_Click(object sender, RoutedEventArgs e)
    {
        new NotificationsWindow().ShowDialog();
    }

    private void Profile_Click(object sender, RoutedEventArgs e)
    {
        ProfilePanel.Visibility = ProfilePanel.Visibility == Visibility.Visible
            ? Visibility.Collapsed
            : Visibility.Visible;
    }

    private void Account_Click(object sender, RoutedEventArgs e)
    {
        new MeetTheTeamWindow().ShowDialog();
    }

    private void SignOut_Click(object sender, RoutedEventArgs e)
    {
        var result = MessageBox.Show("Are you sure you want to sign out?", "Confirm Sign Out", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (result == MessageBoxResult.Yes)
        {
            new LoginWindow().Show();
            Close();
        }
    }

    private record CloverLevel(int GrowthLevel , string LevelName, int RequiredDroplets, string ImagePath);
}

using MySqlConnector;
using StudentSaver.Windows;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace StudentSavers.Windows
{
    public partial class AdminMissionWindow : Window
    {
        private readonly string connectionString =
            "server=localhost;user=root;password=PenaFranco122007;database=STUDENTSAVERDB;";

        private readonly List<StreakRecord> _allStreaks = new List<StreakRecord>();

        public AdminMissionWindow()
        {
            InitializeComponent();
            LoadStreaks();
            LoadMissions();
        }

        public class StreakRecord
        {
            public int UserID { get; set; }
            public string Initials { get; set; }
            public string Name { get; set; }
            public int GrowthLevel { get; set; }
            public string LevelName { get; set; }
            public string LevelDisplay { get; set; }
            public int Droplets { get; set; }
            public int CurrentProgress { get; set; }
            public int RequiredDroplets { get; set; }
            public string ProgressDisplay { get; set; }
            public DateTime UpdatedAt { get; set; }
            public string UpdatedDisplay { get; set; }
        }

        public class MissionRecord
        {
            public int MissionID { get; set; }
            public string Title { get; set; }
            public string Description { get; set; }
            public int DropletsReward { get; set; }
            public bool IsActive { get; set; }
            public string Status { get; set; }
        }

        private void LoadStreaks()
        {
            _allStreaks.Clear();

            try
            {
                using MySqlConnection conn = new MySqlConnection(connectionString);
                conn.Open();

                string query = @"
                    SELECT 
                        u.UserID,
                        u.FullName,
                        COALESCE(c.GrowthLevel, 1) AS GrowthLevel,
                        COALESCE(c.DropletBalance, 0) AS DropletBalance,
                        COALESCE(c.CurrentProgress, 0) AS CurrentProgress,
                        COALESCE(cl.LevelName, 'Seed') AS LevelName,
                        COALESCE(cl.RequiredDroplets, 0) AS RequiredDroplets,
                        COALESCE(c.UpdatedAt, u.UpdatedAt) AS UpdatedAt
                    FROM Users u
                    LEFT JOIN Clover c ON u.UserID = c.UserID
                    LEFT JOIN CloverLevels cl ON c.GrowthLevel = cl.LevelID
                    WHERE u.Role = 'Student'
                    ORDER BY u.FullName;";

                using MySqlCommand cmd = new MySqlCommand(query, conn);
                using MySqlDataReader reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    string name = reader.GetString("FullName");
                    int growthLevel = reader.GetInt32("GrowthLevel");
                    string levelName = reader.GetString("LevelName");
                    int currentProgress = reader.GetInt32("CurrentProgress");
                    int requiredDroplets = reader.GetInt32("RequiredDroplets");
                    DateTime updatedAt = reader.GetDateTime("UpdatedAt");

                    _allStreaks.Add(new StreakRecord
                    {
                        UserID = reader.GetInt32("UserID"),
                        Initials = GetInitials(name),
                        Name = name,
                        GrowthLevel = growthLevel,
                        LevelName = levelName,
                        LevelDisplay = $"Level {growthLevel} - {levelName}",
                        Droplets = reader.GetInt32("DropletBalance"),
                        CurrentProgress = currentProgress,
                        RequiredDroplets = requiredDroplets,
                        ProgressDisplay = requiredDroplets <= 0
                            ? $"{currentProgress} droplets"
                            : $"{currentProgress} / {requiredDroplets}",
                        UpdatedAt = updatedAt,
                        UpdatedDisplay = updatedAt.ToString("MMM dd, yyyy")
                    });
                }

                ApplyStreakSearch();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading streaks:\n" + ex.Message);
            }
        }

        private void ApplyStreakSearch()
        {
            string search = "";

            if (IsLoaded && SearchStudentBox != null && SearchStudentBox.Text != null)
            {
                search = SearchStudentBox.Text.Trim();

                if (search == "Search student...")
                    search = "";
            }

            IEnumerable<StreakRecord> result = _allStreaks;

            if (!string.IsNullOrWhiteSpace(search))
            {
                result = result.Where(s =>
                    s.Name.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    s.LevelName.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0);
            }

            StreakGrid.ItemsSource = result.ToList();
        }

        private void LoadMissions()
        {
            List<MissionRecord> missions = new List<MissionRecord>();

            try
            {
                using MySqlConnection conn = new MySqlConnection(connectionString);
                conn.Open();

                string query = @"
                    SELECT 
                        MissionID,
                        Title,
                        COALESCE(Description, '') AS Description,
                        DropletsReward,
                        IsActive
                    FROM Missions
                    ORDER BY IsActive DESC, MissionID DESC;";

                using MySqlCommand cmd = new MySqlCommand(query, conn);
                using MySqlDataReader reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    bool isActive = reader.GetBoolean("IsActive");

                    missions.Add(new MissionRecord
                    {
                        MissionID = reader.GetInt32("MissionID"),
                        Title = reader.GetString("Title"),
                        Description = reader.GetString("Description"),
                        DropletsReward = reader.GetInt32("DropletsReward"),
                        IsActive = isActive,
                        Status = isActive ? "Active" : "Inactive"
                    });
                }

                MissionGrid.ItemsSource = missions;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading missions:\n" + ex.Message);
            }
        }

        private string GetInitials(string fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName))
                return "?";

            string[] parts = fullName.Trim().Split(' ');

            if (parts.Length >= 2)
                return $"{parts[0][0]}{parts[1][0]}".ToUpper();

            return fullName.Length >= 2
                ? fullName.Substring(0, 2).ToUpper()
                : fullName.ToUpper();
        }

        private void OpenAddMissionPopup_Click(object sender, RoutedEventArgs e)
        {
            MissionTitleBox.Text = "";
            MissionDescriptionBox.Text = "";
            DropletsRewardBox.Text = "10";
            MissionActiveCheck.IsChecked = true;
            PopupOverlay.Visibility = Visibility.Visible;
        }

        private void ClosePopup_Click(object sender, RoutedEventArgs e)
        {
            PopupOverlay.Visibility = Visibility.Collapsed;
        }

        private void SaveMission_Click(object sender, RoutedEventArgs e)
        {
            string title = MissionTitleBox.Text.Trim();
            string description = MissionDescriptionBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(title))
            {
                MessageBox.Show("Please enter a mission title.");
                return;
            }

            if (!int.TryParse(DropletsRewardBox.Text.Trim(), out int reward) || reward <= 0)
            {
                MessageBox.Show("Droplets reward must be a positive number.");
                return;
            }

            try
            {
                using MySqlConnection conn = new MySqlConnection(connectionString);
                conn.Open();

                string query = @"
                    INSERT INTO Missions
                    (
                        Title,
                        Description,
                        DropletsReward,
                        IsActive
                    )
                    VALUES
                    (
                        @Title,
                        @Description,
                        @DropletsReward,
                        @IsActive
                    );";

                using MySqlCommand cmd = new MySqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@Title", title);
                cmd.Parameters.AddWithValue("@Description", description);
                cmd.Parameters.AddWithValue("@DropletsReward", reward);
                cmd.Parameters.AddWithValue("@IsActive", MissionActiveCheck.IsChecked == true);

                cmd.ExecuteNonQuery();

                MessageBox.Show("Mission added successfully.");
                PopupOverlay.Visibility = Visibility.Collapsed;
                LoadMissions();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Save mission error:\n" + ex.Message);
            }
        }

        private void ToggleMission_Click(object sender, RoutedEventArgs e)
        {
            if (!(sender is Button button) || !(button.DataContext is MissionRecord mission))
                return;

            try
            {
                using MySqlConnection conn = new MySqlConnection(connectionString);
                conn.Open();

                string query = @"
                    UPDATE Missions
                    SET IsActive = @IsActive
                    WHERE MissionID = @MissionID;";

                using MySqlCommand cmd = new MySqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@IsActive", !mission.IsActive);
                cmd.Parameters.AddWithValue("@MissionID", mission.MissionID);

                cmd.ExecuteNonQuery();

                LoadMissions();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Toggle mission error:\n" + ex.Message);
            }
        }

        private void DeleteMission_Click(object sender, RoutedEventArgs e)
        {
            if (!(sender is Button button) || !(button.DataContext is MissionRecord mission))
                return;

            MessageBoxResult result = MessageBox.Show(
                "Delete this mission?",
                "Confirm Delete",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                using MySqlConnection conn = new MySqlConnection(connectionString);
                conn.Open();

                string query = "DELETE FROM Missions WHERE MissionID = @MissionID;";

                using MySqlCommand cmd = new MySqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@MissionID", mission.MissionID);

                cmd.ExecuteNonQuery();

                LoadMissions();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Delete mission error:\n" + ex.Message);
            }
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            LoadStreaks();
            LoadMissions();
        }

        private void SearchStudentBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!IsLoaded)
                return;

            ApplyStreakSearch();
        }

        private void SearchStudentBox_GotFocus(object sender, RoutedEventArgs e)
        {
            if (SearchStudentBox.Text == "Search student...")
                SearchStudentBox.Text = "";
        }

        private void SearchStudentBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(SearchStudentBox.Text))
                SearchStudentBox.Text = "Search student...";
        }

        private void Notification_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("No new notifications.", "Notifications");
        }

        private void Profile_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Admin Profile", "Profile");
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            MessageBoxResult result = MessageBox.Show(
                "Are you sure you want to close?",
                "Exit",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
                Close();
        }

        private void Dashboard_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Open Dashboard window here.");
        }

        private void Students_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Open Students window here.");
        }

        private void Transactions_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Open Transactions window here.");
        }

        private void Missions_Click(object sender, RoutedEventArgs e)
        {
            LoadStreaks();
            LoadMissions();
        }

        private void SignOut_Click(object sender, RoutedEventArgs e)
        {
            LoginWindow login = new LoginWindow();
            login.Show();

            MessageBoxResult result = MessageBox.Show(
                "Are you sure you want to sign out?",
                "Sign Out",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);


            if (result == MessageBoxResult.Yes)
            {

                login.Show();
                this.Close();

            }
        }
    }
}
    


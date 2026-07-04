using MySqlConnector;
using StudentSaver.Windows;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace StudentSaver.Windows
{
    public partial class StudentWindow : Window
    {
        private readonly string connectionString =
            "server=localhost;user=root;password=PenaFranco122007;database=STUDENTSAVERDB;";

        private StudentRecord _selectedStudent;

        public StudentWindow()
        {
            InitializeComponent();
            LoadStudents();
        }

        public class StudentRecord
        {
            public int UserID { get; set; }
            public string Initials { get; set; }
            public string Name { get; set; }
            public string Allowance { get; set; }
            public string Interval { get; set; }
            public string Status { get; set; }
        }

        private void LoadStudents()
        {
            List<StudentRecord> students = new List<StudentRecord>();

            try
            {
                using MySqlConnection conn = new MySqlConnection(connectionString);
                conn.Open();

                string search = "";

                if (IsLoaded && SearchBox != null && SearchBox.Text != null)
                {
                    search = SearchBox.Text.Trim();

                    if (search == "Search Student...")
                        search = "";
                }

                if (search == "Search Student...")
                    search = "";

                string query = @"
            SELECT 
                u.UserID,
                u.FullName,
                COALESCE(a.BudgetLimit, 0) AS Allowance,
                COALESCE(a.Frequency, 'None') AS IntervalType,
                CASE 
                    WHEN u.UpdatedAt >= DATE_SUB(NOW(), INTERVAL 7 DAY) THEN 'Active'
                    ELSE 'Inactive'
                END AS Status
            FROM Users u
            LEFT JOIN Allowances a ON u.UserID = a.UserID
            WHERE u.Role = 'Student'
            AND (@Search = '' OR u.FullName LIKE CONCAT('%', @Search, '%'))
            AND (
                @Filter = 'All'
                OR (@Filter = 'Active' AND u.UpdatedAt >= DATE_SUB(NOW(), INTERVAL 7 DAY))
                OR (@Filter = 'Inactive' AND u.UpdatedAt < DATE_SUB(NOW(), INTERVAL 7 DAY))
                OR (@Filter = 'Weekly' AND a.Frequency = 'Weekly')
                OR (@Filter = 'Monthly' AND a.Frequency = 'Monthly')
            )
            ORDER BY u.FullName;";

                using MySqlCommand cmd = new MySqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@Search", search);
                cmd.Parameters.AddWithValue("@Filter", _currentFilter);

                using MySqlDataReader reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    string fullName = reader.GetString("FullName");

                    students.Add(new StudentRecord
                    {
                        UserID = reader.GetInt32("UserID"),
                        Initials = GetInitials(fullName),
                        Name = fullName,
                        Allowance = "₱ " + reader.GetDecimal("Allowance").ToString("N2"),
                        Interval = reader.GetString("IntervalType"),
                        Status = reader.GetString("Status")
                    });
                }

                StudentGrid.ItemsSource = students;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading students:\n" + ex.Message);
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

        private void ViewUser_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.DataContext is StudentRecord student)
            {
                _selectedStudent = student;
                LoadUserPanel(student.UserID);
                ViewUserPanel.Visibility = Visibility.Visible;
            }
        }

        private void CloseUserPanel_Click(object sender, RoutedEventArgs e)
        {
            ViewUserPanel.Visibility = Visibility.Collapsed;
        }

        private void MoreOptions_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button)
            {
                _selectedStudent = button.DataContext as StudentRecord;

                if (button.ContextMenu != null)
                {
                    button.ContextMenu.PlacementTarget = button;
                    button.ContextMenu.IsOpen = true;
                }
            }
        }

        private void MenuViewUser_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedStudent == null) return;

            LoadUserPanel(_selectedStudent.UserID);
            ViewUserPanel.Visibility = Visibility.Visible;
        }

        private void MenuEditUser_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedStudent == null) return;

            ShowEditUserPopup(_selectedStudent.UserID);
        }

        private void MenuResetPassword_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedStudent == null) return;

            ShowResetPasswordPopup(_selectedStudent.UserID);
        }

        private void MenuDeactivateUser_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedStudent == null) return;

            MessageBoxResult result = MessageBox.Show(
                "Deactivate this user?",
                "Confirm",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes) return;

            try
            {
                using MySqlConnection conn = new MySqlConnection(connectionString);
                conn.Open();

                string query = @"
                    UPDATE Users
                    SET UpdatedAt = DATE_SUB(NOW(), INTERVAL 8 DAY)
                    WHERE UserID = @UserID;";

                using MySqlCommand cmd = new MySqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@UserID", _selectedStudent.UserID);
                cmd.ExecuteNonQuery();

                MessageBox.Show("User deactivated.");
                LoadStudents();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Deactivate error:\n" + ex.Message);
            }
        }

        private void LoadUserPanel(int userId)
        {
            try
            {
                using MySqlConnection conn = new MySqlConnection(connectionString);
                conn.Open();

                string query = @"
                    SELECT 
                        u.FullName,
                        u.Email,
                        u.Occupation,
                        u.Role,
                        CASE 
                            WHEN u.UpdatedAt >= DATE_SUB(NOW(), INTERVAL 7 DAY) THEN 'Active'
                            ELSE 'Inactive'
                        END AS Status,
                        COALESCE(a.BudgetLimit, 0) AS Allowance,
                        COALESCE(a.Frequency, 'None') AS Frequency,
                        COALESCE(s.Balance, 0) AS Savings,
                        COALESCE((SELECT SUM(e.Amount) FROM Expense e WHERE e.UserID = u.UserID), 0) AS TotalExpenses,
                        COALESCE(c.GrowthLevel, 1) AS GrowthLevel,
                        COALESCE(c.DropletBalance, 0) AS Droplets
                    FROM Users u
                    LEFT JOIN Allowances a ON u.UserID = a.UserID
                    LEFT JOIN Savings s ON u.UserID = s.UserID
                    LEFT JOIN Clover c ON u.UserID = c.UserID
                    WHERE u.UserID = @UserID
                    LIMIT 1;";

                using MySqlCommand cmd = new MySqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@UserID", userId);

                using MySqlDataReader reader = cmd.ExecuteReader();

                if (reader.Read())
                {
                    string fullName = reader.GetString("FullName");
                    decimal allowance = reader.GetDecimal("Allowance");
                    decimal savings = reader.GetDecimal("Savings");
                    decimal expenses = reader.GetDecimal("TotalExpenses");
                    decimal remaining = allowance - expenses;

                    PanelInitialsText.Text = GetInitials(fullName);
                    PanelNameText.Text = fullName;
                    PanelOccupationText.Text = reader.GetString("Occupation");
                    PanelEmailText.Text = reader.GetString("Email");
                    PanelRoleText.Text = reader.GetString("Role");
                    PanelStatusText.Text = reader.GetString("Status");
                    PanelAllowanceText.Text = "₱ " + allowance.ToString("N2");
                    PanelFrequencyText.Text = reader.GetString("Frequency");
                    PanelSavingsText.Text = "₱ " + savings.ToString("N2");
                    PanelExpenseText.Text = "₱ " + expenses.ToString("N2");
                    PanelRemainingText.Text = "₱ " + remaining.ToString("N2");
                    PanelCloverLevelText.Text = "Level " + reader.GetInt32("GrowthLevel");
                    PanelDropletsText.Text = reader.GetInt32("Droplets") + " droplets";
                }

                reader.Close();
                LoadUserMissions(conn, userId);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading user details:\n" + ex.Message);
            }
        }

        private void LoadUserMissions(MySqlConnection conn, int userId)
        {
            PanelMissionsList.Items.Clear();

            string query = @"
                SELECT m.Title
                FROM MissionCompletions mc
                JOIN Missions m ON mc.MissionID = m.MissionID
                WHERE mc.UserID = @UserID
                ORDER BY mc.CompletionDateTime DESC
                LIMIT 5;";

            using MySqlCommand cmd = new MySqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@UserID", userId);

            using MySqlDataReader reader = cmd.ExecuteReader();

            bool hasMission = false;

            while (reader.Read())
            {
                hasMission = true;

                PanelMissionsList.Items.Add(new TextBlock
                {
                    Text = "✔ " + reader.GetString("Title"),
                    FontSize = 16,
                    Foreground = new SolidColorBrush(Color.FromRgb(46, 113, 61)),
                    Margin = new Thickness(0, 3, 0, 3)
                });
            }

            if (!hasMission)
            {
                PanelMissionsList.Items.Add(new TextBlock
                {
                    Text = "No completed missions yet.",
                    FontSize = 16,
                    Foreground = new SolidColorBrush(Color.FromRgb(111, 143, 106)),
                    Margin = new Thickness(0, 3, 0, 3)
                });
            }
        }

        private void ShowEditUserPopup(int userId)
        {
            Window popup = new Window
            {
                Title = "Edit User",
                Width = 420,
                Height = 360,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                ResizeMode = ResizeMode.NoResize,
                Background = Brushes.White
            };

            StackPanel panel = new StackPanel { Margin = new Thickness(25) };

            TextBox nameBox = new TextBox { Height = 35, FontSize = 16, Margin = new Thickness(0, 5, 0, 12) };
            TextBox emailBox = new TextBox { Height = 35, FontSize = 16, Margin = new Thickness(0, 5, 0, 12) };
            ComboBox occupationBox = new ComboBox { Height = 35, FontSize = 16, Margin = new Thickness(0, 5, 0, 18) };

            occupationBox.Items.Add("Student");
            occupationBox.Items.Add("Student Assistant");
            occupationBox.Items.Add("Working Student");

            try
            {
                using MySqlConnection conn = new MySqlConnection(connectionString);
                conn.Open();

                string loadQuery = "SELECT FullName, Email, Occupation FROM Users WHERE UserID=@UserID;";
                using MySqlCommand loadCmd = new MySqlCommand(loadQuery, conn);
                loadCmd.Parameters.AddWithValue("@UserID", userId);

                using MySqlDataReader reader = loadCmd.ExecuteReader();

                if (reader.Read())
                {
                    nameBox.Text = reader.GetString("FullName");
                    emailBox.Text = reader.GetString("Email");
                    occupationBox.SelectedItem = reader.GetString("Occupation");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Load edit error:\n" + ex.Message);
            }

            Button saveButton = new Button
            {
                Content = "Save Changes",
                Height = 40,
                Background = new SolidColorBrush(Color.FromRgb(63, 139, 80)),
                Foreground = Brushes.White,
                BorderThickness = new Thickness(0),
                FontSize = 16
            };

            saveButton.Click += (s, e) =>
            {
                try
                {
                    using MySqlConnection conn = new MySqlConnection(connectionString);
                    conn.Open();

                    string updateQuery = @"
                        UPDATE Users
                        SET FullName=@FullName,
                            Email=@Email,
                            Occupation=@Occupation
                        WHERE UserID=@UserID;";

                    using MySqlCommand cmd = new MySqlCommand(updateQuery, conn);
                    cmd.Parameters.AddWithValue("@FullName", nameBox.Text.Trim());
                    cmd.Parameters.AddWithValue("@Email", emailBox.Text.Trim());
                    cmd.Parameters.AddWithValue("@Occupation", occupationBox.SelectedItem?.ToString() ?? "Student");
                    cmd.Parameters.AddWithValue("@UserID", userId);
                    cmd.ExecuteNonQuery();

                    MessageBox.Show("User updated successfully.");
                    popup.Close();
                    LoadStudents();
                    LoadUserPanel(userId);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Update error:\n" + ex.Message);
                }
            };

            panel.Children.Add(new TextBlock { Text = "Full Name" });
            panel.Children.Add(nameBox);
            panel.Children.Add(new TextBlock { Text = "Email" });
            panel.Children.Add(emailBox);
            panel.Children.Add(new TextBlock { Text = "Occupation" });
            panel.Children.Add(occupationBox);
            panel.Children.Add(saveButton);

            popup.Content = panel;
            popup.ShowDialog();
        }

        private void ShowResetPasswordPopup(int userId)
        {
            Window popup = new Window
            {
                Title = "Reset Password",
                Width = 380,
                Height = 230,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                ResizeMode = ResizeMode.NoResize,
                Background = Brushes.White
            };

            StackPanel panel = new StackPanel { Margin = new Thickness(25) };

            PasswordBox newPasswordBox = new PasswordBox
            {
                Height = 35,
                FontSize = 16,
                Margin = new Thickness(0, 5, 0, 18)
            };

            Button resetButton = new Button
            {
                Content = "Reset Password",
                Height = 40,
                Background = new SolidColorBrush(Color.FromRgb(63, 139, 80)),
                Foreground = Brushes.White,
                BorderThickness = new Thickness(0),
                FontSize = 16
            };

            resetButton.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(newPasswordBox.Password))
                {
                    MessageBox.Show("Please enter a new password.");
                    return;
                }

                try
                {
                    using MySqlConnection conn = new MySqlConnection(connectionString);
                    conn.Open();

                    string query = @"
                        UPDATE Users
                        SET PasswordHash=@PasswordHash
                        WHERE UserID=@UserID;";

                    using MySqlCommand cmd = new MySqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@PasswordHash", newPasswordBox.Password);
                    cmd.Parameters.AddWithValue("@UserID", userId);
                    cmd.ExecuteNonQuery();

                    MessageBox.Show("Password reset successfully.");
                    popup.Close();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Reset password error:\n" + ex.Message);
                }
            };

            panel.Children.Add(new TextBlock { Text = "New Password" });
            panel.Children.Add(newPasswordBox);
            panel.Children.Add(resetButton);

            popup.Content = panel;
            popup.ShowDialog();
        }

        private void Dashboard_Click(object sender, RoutedEventArgs e)
        {
           AdminDashboardWindow admin = new AdminDashboardWindow();
            admin.Show();
            this.Close();
        }

        private void Students_Click(object sender, RoutedEventArgs e)
        {
            LoadStudents();
        }

        private void Transactions_Click(object sender, RoutedEventArgs e)
        {
            TransactionWindow transactionWindow = new TransactionWindow();
            transactionWindow.Show();
            this.Close();
        }

        private void Missions_Click(object sender, RoutedEventArgs e)
        {
            MissionAdminWindow missionsWindow = new MissionAdminWindow();
            missionsWindow.Show();
            this.Close();
        }

        private void SignOut_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }
        private string _currentFilter = "All";

        private void AllFilter_Click(object sender, RoutedEventArgs e)
        {
            _currentFilter = "All";
            LoadStudents();
        }

        private void ActiveFilter_Click(object sender, RoutedEventArgs e)
        {
            _currentFilter = "Active";
            LoadStudents();
        }

        private void InactiveFilter_Click(object sender, RoutedEventArgs e)
        {
            _currentFilter = "Inactive";
            LoadStudents();
        }

        private void WeeklyFilter_Click(object sender, RoutedEventArgs e)
        {
            _currentFilter = "Weekly";
            LoadStudents();
        }

        private void MonthlyFilter_Click(object sender, RoutedEventArgs e)
        {
            _currentFilter = "Monthly";
            LoadStudents();
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!IsLoaded)
                return;

            LoadStudents();
        }


    }

}
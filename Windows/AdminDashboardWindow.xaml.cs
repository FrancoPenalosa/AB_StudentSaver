using MySqlConnector;
using StudentSaver.Windows;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace StudentSaver.Windows
{
    public partial class AdminDashboardWindow : Window
    {
        private readonly string connectionString =
            "server=localhost;user=root;password=PenaFranco122007;database=STUDENTSAVERDB;";

        public AdminDashboardWindow()
        {
            InitializeComponent();
            LoadDashboardData();
        }

        private void LoadDashboardData()
        {
            LoadUserStats();
            LoadSpendingFrequency();
            LoadCategorySpending();
            LoadReports();
        }

        private void LoadUserStats()
        {
            try
            {
                using MySqlConnection conn = new MySqlConnection(connectionString);
                conn.Open();

                string query = @"
                    SELECT 
                        COUNT(*) AS TotalUsers,
                        SUM(CASE WHEN UpdatedAt >= DATE_SUB(NOW(), INTERVAL 7 DAY) THEN 1 ELSE 0 END) AS ActiveUsers,
                        SUM(CASE WHEN UpdatedAt < DATE_SUB(NOW(), INTERVAL 7 DAY) THEN 1 ELSE 0 END) AS InactiveUsers
                    FROM Users
                    WHERE Role = 'Student';";

                using MySqlCommand cmd = new MySqlCommand(query, conn);
                using MySqlDataReader reader = cmd.ExecuteReader();

                if (reader.Read())
                {
                    TotalUsersText.Text = reader.GetInt32("TotalUsers") + " Users";
                    ActiveUsersText.Text = reader.GetInt32("ActiveUsers") + " Users";
                    InactiveUsersText.Text = reader.GetInt32("InactiveUsers") + " Users";
                }
            }
            catch
            {
                TotalUsersText.Text = "0 Users";
                ActiveUsersText.Text = "0 Users";
                InactiveUsersText.Text = "0 Users";
            }
        }

        private void LoadSpendingFrequency()
        {
            FrequencyCanvas.Children.Clear();

            Dictionary<string, decimal> income = new Dictionary<string, decimal>();
            Dictionary<string, decimal> expense = new Dictionary<string, decimal>();

            try
            {
                string selected = "Weekly";

                if (IntervalBox.SelectedItem is ComboBoxItem item)
                    selected = item.Content.ToString();

                string incomeQuery;
                string expenseQuery;

                if (selected == "Daily")
                {
                    incomeQuery = @"
                        SELECT DATE_FORMAT(IncomeDateTime, '%h %p') AS Label, SUM(Amount) AS Total
                        FROM Income
                        WHERE DATE(IncomeDateTime) = CURDATE()
                        GROUP BY HOUR(IncomeDateTime), Label
                        ORDER BY HOUR(IncomeDateTime);";

                    expenseQuery = @"
                        SELECT DATE_FORMAT(ExpenseDateTime, '%h %p') AS Label, SUM(Amount) AS Total
                        FROM Expense
                        WHERE DATE(ExpenseDateTime) = CURDATE()
                        GROUP BY HOUR(ExpenseDateTime), Label
                        ORDER BY HOUR(ExpenseDateTime);";
                }
                else if (selected == "Monthly")
                {
                    incomeQuery = @"
                        SELECT CONCAT('Week ', WEEK(IncomeDateTime, 1) - WEEK(DATE_SUB(IncomeDateTime, INTERVAL DAYOFMONTH(IncomeDateTime)-1 DAY), 1) + 1) AS Label,
                               SUM(Amount) AS Total
                        FROM Income
                        WHERE MONTH(IncomeDateTime) = MONTH(CURDATE())
                        AND YEAR(IncomeDateTime) = YEAR(CURDATE())
                        GROUP BY Label
                        ORDER BY Label;";

                    expenseQuery = @"
                        SELECT CONCAT('Week ', WEEK(ExpenseDateTime, 1) - WEEK(DATE_SUB(ExpenseDateTime, INTERVAL DAYOFMONTH(ExpenseDateTime)-1 DAY), 1) + 1) AS Label,
                               SUM(Amount) AS Total
                        FROM Expense
                        WHERE MONTH(ExpenseDateTime) = MONTH(CURDATE())
                        AND YEAR(ExpenseDateTime) = YEAR(CURDATE())
                        GROUP BY Label
                        ORDER BY Label;";
                }
                else
                {
                    incomeQuery = @"
                        SELECT DATE_FORMAT(IncomeDateTime, '%a') AS Label, SUM(Amount) AS Total
                        FROM Income
                        WHERE YEARWEEK(IncomeDateTime, 1) = YEARWEEK(CURDATE(), 1)
                        GROUP BY DAYOFWEEK(IncomeDateTime), Label
                        ORDER BY DAYOFWEEK(IncomeDateTime);";

                    expenseQuery = @"
                        SELECT DATE_FORMAT(ExpenseDateTime, '%a') AS Label, SUM(Amount) AS Total
                        FROM Expense
                        WHERE YEARWEEK(ExpenseDateTime, 1) = YEARWEEK(CURDATE(), 1)
                        GROUP BY DAYOFWEEK(ExpenseDateTime), Label
                        ORDER BY DAYOFWEEK(ExpenseDateTime);";
                }

                using MySqlConnection conn = new MySqlConnection(connectionString);
                conn.Open();

                using (MySqlCommand cmd = new MySqlCommand(incomeQuery, conn))
                using (MySqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                        income[reader.GetString("Label")] = reader.GetDecimal("Total");
                }

                using (MySqlCommand cmd = new MySqlCommand(expenseQuery, conn))
                using (MySqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                        expense[reader.GetString("Label")] = reader.GetDecimal("Total");
                }

                if (income.Count > 0 || expense.Count > 0)
                    DrawLineChart(income, expense);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Spending Frequency Error:\n" + ex.Message);
            }
        }

        private void LoadCategorySpending()
        {
            CategoryCanvas.Children.Clear();

            Dictionary<string, decimal> data = new Dictionary<string, decimal>();

            try
            {
                using MySqlConnection conn = new MySqlConnection(connectionString);
                conn.Open();

                string query = @"
                    SELECT Category, SUM(Amount) AS Total
                    FROM Expense
                    GROUP BY Category
                    ORDER BY Total DESC
                    LIMIT 4;";

                using MySqlCommand cmd = new MySqlCommand(query, conn);
                using MySqlDataReader reader = cmd.ExecuteReader();

                while (reader.Read())
                    data[reader.GetString("Category")] = reader.GetDecimal("Total");

                if (data.Count > 0)
                    DrawBarChart(data);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Category Chart Error:\n" + ex.Message);
            }
        }

        private void LoadReports()
        {
            ReportRow1.Visibility = Visibility.Collapsed;
            ReportRow2.Visibility = Visibility.Collapsed;
            ReportRow3.Visibility = Visibility.Collapsed;

            Report1Text.Text = "";
            Report2Text.Text = "";
            Report3Text.Text = "";

            try
            {
                using MySqlConnection conn = new MySqlConnection(connectionString);
                conn.Open();

                string budgetQuery = @"
                    SELECT COUNT(*) 
                    FROM (
                        SELECT a.UserID, SUM(e.Amount) AS TotalSpent, MAX(a.BudgetLimit) AS BudgetLimit
                        FROM Allowances a
                        JOIN Expense e ON a.UserID = e.UserID
                        GROUP BY a.UserID
                        HAVING TotalSpent >= (BudgetLimit * 0.9)
                    ) AS nearing;";

                using MySqlCommand budgetCmd = new MySqlCommand(budgetQuery, conn);
                int nearingBudget = Convert.ToInt32(budgetCmd.ExecuteScalar());

                if (nearingBudget > 0)
                {
                    ReportRow1.Visibility = Visibility.Visible;
                    Report1Text.Text = $"{nearingBudget} users nearing allowance limit.";
                }

                string streakQuery = @"
                    SELECT COUNT(*)
                    FROM Clover
                    WHERE GrowthLevel = 0 AND DropletBalance = 0;";

                using MySqlCommand streakCmd = new MySqlCommand(streakQuery, conn);
                int brokenStreak = Convert.ToInt32(streakCmd.ExecuteScalar());

                if (brokenStreak > 0)
                {
                    ReportRow2.Visibility = Visibility.Visible;
                    Report2Text.Text = $"{brokenStreak} users broke their streak.";
                }

                string inactiveQuery = @"
                    SELECT COUNT(*)
                    FROM Users
                    WHERE Role='Student'
                    AND UpdatedAt < DATE_SUB(NOW(), INTERVAL 7 DAY);";

                using MySqlCommand inactiveCmd = new MySqlCommand(inactiveQuery, conn);
                int inactive = Convert.ToInt32(inactiveCmd.ExecuteScalar());

                if (inactive > 0)
                {
                    ReportRow3.Visibility = Visibility.Visible;
                    Report3Text.Text = $"{inactive} inactive users detected.";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Report Error:\n" + ex.Message);
            }
        }

        private void DrawLineChart(Dictionary<string, decimal> income, Dictionary<string, decimal> expense)
        {
            FrequencyCanvas.Children.Clear();

            double left = 50;
            double top = 15;
            double width = 500;
            double height = 190;

            for (int i = 0; i <= 4; i++)
            {
                Line gridLine = new Line
                {
                    X1 = left,
                    Y1 = top + i * 47,
                    X2 = left + width,
                    Y2 = top + i * 47,
                    Stroke = Brushes.White,
                    Opacity = 0.35
                };

                FrequencyCanvas.Children.Add(gridLine);
            }

            List<string> labels = income.Keys.Union(expense.Keys).ToList();

            decimal maxIncome = income.Count > 0 ? income.Values.Max() : 0;
            decimal maxExpense = expense.Count > 0 ? expense.Values.Max() : 0;
            decimal max = Math.Max(maxIncome, maxExpense);

            if (max <= 0 || labels.Count == 0)
                return;

            DrawLine(labels, income, max, Brushes.GreenYellow, left, top, width, height);
            DrawLine(labels, expense, max, Brushes.OrangeRed, left, top, width, height);
        }

        private void DrawLine(List<string> labels, Dictionary<string, decimal> data, decimal max,
            Brush brush, double left, double top, double width, double height)
        {
            Polyline polyline = new Polyline
            {
                Stroke = brush,
                StrokeThickness = 4
            };

            for (int i = 0; i < labels.Count; i++)
            {
                decimal value = data.ContainsKey(labels[i]) ? data[labels[i]] : 0;

                double x = labels.Count == 1
                    ? left + width / 2
                    : left + (width / (labels.Count - 1)) * i;

                double y = top + height - ((double)value / (double)max * height);

                polyline.Points.Add(new Point(x, y));

                Ellipse dot = new Ellipse
                {
                    Width = 12,
                    Height = 12,
                    Fill = brush
                };

                Canvas.SetLeft(dot, x - 6);
                Canvas.SetTop(dot, y - 6);
                FrequencyCanvas.Children.Add(dot);

                TextBlock label = new TextBlock
                {
                    Text = labels[i],
                    Foreground = Brushes.White,
                    FontSize = 13
                };

                Canvas.SetLeft(label, x - 12);
                Canvas.SetTop(label, top + height + 10);
                FrequencyCanvas.Children.Add(label);
            }

            FrequencyCanvas.Children.Add(polyline);
        }

        private void DrawBarChart(Dictionary<string, decimal> data)
        {
            CategoryCanvas.Children.Clear();

            decimal max = data.Values.Max();
            int index = 0;

            Brush[] brushes =
            {
                Brushes.Gold,
                Brushes.GreenYellow,
                Brushes.RoyalBlue,
                Brushes.MediumPurple
            };

            foreach (var item in data)
            {
                TextBlock label = new TextBlock
                {
                    Text = item.Key,
                    Foreground = Brushes.White,
                    FontSize = 14
                };

                Canvas.SetLeft(label, 0);
                Canvas.SetTop(label, 18 + index * 55);
                CategoryCanvas.Children.Add(label);

                Rectangle bar = new Rectangle
                {
                    Width = (double)item.Value / (double)max * 430,
                    Height = 38,
                    RadiusX = 5,
                    RadiusY = 5,
                    Fill = brushes[index % brushes.Length]
                };

                Canvas.SetLeft(bar, 95);
                Canvas.SetTop(bar, 12 + index * 55);
                CategoryCanvas.Children.Add(bar);

                index++;
            }
        }

        private void IntervalBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (IsLoaded)
                LoadSpendingFrequency();
        }

        private void Dashboard_Click(object sender, RoutedEventArgs e)
        {
        }

        private void Students_Click(object sender, RoutedEventArgs e)
        {
            StudentWindow student = new StudentWindow();
            student.Show();
            this.Close();
        }

        private void Transactions_Click(object sender, RoutedEventArgs e)
        {
            TransactionWindow transaction = new TransactionWindow();
            transaction.Show();
            this.Close();
        }

        private void Missions_Click(object sender, RoutedEventArgs e)
        {
            MissionAdminWindow mission = new MissionAdminWindow();
            mission.Show();
            this.Close();
        }

        private void SignOut_Click(object sender, RoutedEventArgs e)
        {
            MessageBoxResult result = MessageBox.Show(
                "Are you sure you want to sign out?",
                "Sign Out",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                LoginWindow login = new LoginWindow();
                login.Show();
                this.Close();
            }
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
                this.Close();
        }
    }
}
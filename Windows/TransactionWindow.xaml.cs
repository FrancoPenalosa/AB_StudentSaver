using MySqlConnector;
using StudentSaver.Windows;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace StudentSaver.Windows
{
    public partial class TransactionWindow : Window
    {
        private readonly string connectionString =
            "server=localhost;user=root;password=PenaFranco122007;database=STUDENTSAVERDB;";

        private readonly List<TransactionRecord> _allTransactions = new List<TransactionRecord>();
        private TransactionRecord _selectedTransaction;

        private string _currentFilter = "All";
        private int _currentPage = 1;
        private const int PageSize = 5;

        public TransactionWindow()
        {
            InitializeComponent();
            LoadTransactions();
        }

        public class TransactionRecord
        {
            public int TransactionID { get; set; }
            public int UserID { get; set; }
            public string Initials { get; set; }
            public string Name { get; set; }
            public decimal Amount { get; set; }
            public string AmountDisplay { get; set; }
            public string Type { get; set; }
            public string TypeDisplay { get; set; }
            public string Category { get; set; }
            public DateTime Date { get; set; }
            public string DateDisplay { get; set; }
            public string Note { get; set; }
        }

        private void LoadTransactions()
        {
            _allTransactions.Clear();

            try
            {
                using MySqlConnection conn = new MySqlConnection(connectionString);
                conn.Open();

                string query = @"
                    SELECT 
                        i.IncomeID AS TransactionID,
                        u.UserID,
                        u.FullName,
                        i.Amount,
                        'Income' AS TransactionType,
                        i.Category,
                        i.IncomeDateTime AS TransactionDate,
                        COALESCE(i.Note, '') AS Note
                    FROM Income i
                    JOIN Users u ON i.UserID = u.UserID

                    UNION ALL

                    SELECT 
                        e.ExpenseID AS TransactionID,
                        u.UserID,
                        u.FullName,
                        e.Amount,
                        'Expense' AS TransactionType,
                        e.Category,
                        e.ExpenseDateTime AS TransactionDate,
                        COALESCE(e.Note, '') AS Note
                    FROM Expense e
                    JOIN Users u ON e.UserID = u.UserID

                    ORDER BY TransactionDate DESC;";

                using MySqlCommand cmd = new MySqlCommand(query, conn);
                using MySqlDataReader reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    string name = reader.GetString("FullName");
                    string type = reader.GetString("TransactionType");
                    decimal amount = reader.GetDecimal("Amount");

                    _allTransactions.Add(new TransactionRecord
                    {
                        TransactionID = reader.GetInt32("TransactionID"),
                        UserID = reader.GetInt32("UserID"),
                        Initials = GetInitials(name),
                        Name = name,
                        Amount = amount,
                        AmountDisplay = type == "Income"
                            ? "+ ₱ " + amount.ToString("N2")
                            : "- ₱ " + amount.ToString("N2"),
                        Type = type,
                        TypeDisplay = type == "Income" ? "+ Income" : "- Expense",
                        Category = reader.GetString("Category"),
                        Date = reader.GetDateTime("TransactionDate"),
                        DateDisplay = reader.GetDateTime("TransactionDate").ToString("MMMM dd, yyyy"),
                        Note = reader.GetString("Note")
                    });
                }

                _currentPage = 1;
                ApplyFilters();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading transactions:\n" + ex.Message);
            }
        }

        private void ApplyFilters()
        {
            string search = "";

            if (IsLoaded && SearchBox != null && SearchBox.Text != null)
            {
                search = SearchBox.Text.Trim();
                if (search == "Search Transaction...")
                    search = "";
            }

            IEnumerable<TransactionRecord> filtered = _allTransactions;

            if (_currentFilter == "Income")
                filtered = filtered.Where(t => t.Type == "Income");
            else if (_currentFilter == "Expense")
                filtered = filtered.Where(t => t.Type == "Expense");
            else if (_currentFilter != "All")
                filtered = filtered.Where(t => t.Category.Equals(_currentFilter, StringComparison.OrdinalIgnoreCase));

            if (!string.IsNullOrWhiteSpace(search))
            {
                filtered = filtered.Where(t =>
                    t.Name.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    t.Category.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    t.Type.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    t.DateDisplay.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0);
            }

            List<TransactionRecord> list = filtered.ToList();

            int totalPages = Math.Max(1, (int)Math.Ceiling(list.Count / (double)PageSize));
            if (_currentPage > totalPages)
                _currentPage = totalPages;

            TransactionGrid.ItemsSource = list
                .Skip((_currentPage - 1) * PageSize)
                .Take(PageSize)
                .ToList();

            FooterText.Text = $"Showing {TransactionGrid.Items.Count} of {list.Count} transactions";

            PageOneButton.Content = "1";
            PageTwoButton.Content = totalPages >= 2 ? "2" : "";
            PageThreeButton.Content = totalPages >= 3 ? "3" : "";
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

        private void SetFilter(string filter)
        {
            _currentFilter = filter;
            _currentPage = 1;
            ApplyFilters();
        }

        private void AllFilter_Click(object sender, RoutedEventArgs e) => SetFilter("All");
        private void IncomeFilter_Click(object sender, RoutedEventArgs e) => SetFilter("Income");
        private void ExpenseFilter_Click(object sender, RoutedEventArgs e) => SetFilter("Expense");
        private void FoodFilter_Click(object sender, RoutedEventArgs e) => SetFilter("Food");
        private void CommutingFilter_Click(object sender, RoutedEventArgs e) => SetFilter("Commuting");
        private void ShoppingFilter_Click(object sender, RoutedEventArgs e) => SetFilter("Shopping");
        private void AllowanceFilter_Click(object sender, RoutedEventArgs e) => SetFilter("Allowance");

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!IsLoaded)
                return;

            _currentPage = 1;
            ApplyFilters();
        }

        private void SearchBox_GotFocus(object sender, RoutedEventArgs e)
        {
            if (SearchBox.Text == "Search Transaction...")
                SearchBox.Text = "";
        }

        private void SearchBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(SearchBox.Text))
                SearchBox.Text = "Search Transaction...";
        }

        private void MoreOptions_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button)
            {
                _selectedTransaction = button.DataContext as TransactionRecord;

                if (button.ContextMenu != null)
                {
                    button.ContextMenu.PlacementTarget = button;
                    button.ContextMenu.IsOpen = true;
                }
            }
        }

        private void MenuViewDetails_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedTransaction == null)
                return;

            MessageBox.Show(
                $"Name: {_selectedTransaction.Name}\n" +
                $"Amount: {_selectedTransaction.AmountDisplay}\n" +
                $"Type: {_selectedTransaction.Type}\n" +
                $"Category: {_selectedTransaction.Category}\n" +
                $"Date: {_selectedTransaction.DateDisplay}\n" +
                $"Note: {_selectedTransaction.Note}",
                "Transaction Details");
        }

        private void MenuDeleteTransaction_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedTransaction == null)
                return;

            MessageBoxResult result = MessageBox.Show(
                "Delete this transaction?",
                "Confirm Delete",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                using MySqlConnection conn = new MySqlConnection(connectionString);
                conn.Open();

                string query = _selectedTransaction.Type == "Income"
                    ? "DELETE FROM Income WHERE IncomeID = @ID;"
                    : "DELETE FROM Expense WHERE ExpenseID = @ID;";

                using MySqlCommand cmd = new MySqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@ID", _selectedTransaction.TransactionID);
                cmd.ExecuteNonQuery();

                MessageBox.Show("Transaction deleted.");
                LoadTransactions();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Delete error:\n" + ex.Message);
            }
        }

        private void PrevPage_Click(object sender, RoutedEventArgs e)
        {
            if (_currentPage > 1)
            {
                _currentPage--;
                ApplyFilters();
            }
        }

        private void NextPage_Click(object sender, RoutedEventArgs e)
        {
            _currentPage++;
            ApplyFilters();
        }

        private void PageOne_Click(object sender, RoutedEventArgs e)
        {
            _currentPage = 1;
            ApplyFilters();
        }

        private void PageTwo_Click(object sender, RoutedEventArgs e)
        {
            _currentPage = 2;
            ApplyFilters();
        }

        private void PageThree_Click(object sender, RoutedEventArgs e)
        {
            _currentPage = 3;
            ApplyFilters();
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

        private void Dashboard_Click(object sender, RoutedEventArgs e)
        {
            AdminDashboardWindow dashboard = new AdminDashboardWindow();
            dashboard.Show();
            this.Close();
        }

        private void Students_Click(object sender, RoutedEventArgs e)
        {
            StudentWindow student = new StudentWindow();
            student.Show();
            this.Close();
        }

        private void Transactions_Click(object sender, RoutedEventArgs e)
        {
            LoadTransactions();
        }

        private void Missions_Click(object sender, RoutedEventArgs e)
        {
            MissionAdminWindow missions = new MissionAdminWindow();
            missions.Show();
            this.Close();
        }

        private void SignOut_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }
    }
}
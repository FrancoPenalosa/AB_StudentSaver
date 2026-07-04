using MySqlConnector;
using StudentSaver.Helpers;
using StudentSaver.Models;
using System;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Collections.Generic;

namespace StudentSaver.Windows;

public partial class DayTransactionWindow : Window
{
    private readonly DateTime selectedDate;
    private TransactionItem? selectedTransaction;

    public DayTransactionWindow(DateTime date)
    {
        InitializeComponent();

        selectedDate = date.Date;
        Loaded += async (_, __) => await LoadData();
    }

    private async Task LoadData()
    {
        SetupHeader();
        await LoadTopCards();
        await LoadIncome();
        await LoadExpenses();
        ClearEditPanel();
    }

    private void SetupHeader()
    {
        string displayName = string.IsNullOrWhiteSpace(UserSession.FullName)
            ? UserSession.Username
            : UserSession.FullName;

        string firstName = displayName?
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .FirstOrDefault() ?? "User";

        WelcomeText.Text = $"Welcome back, {firstName}!";
        ProfileButton.Content = firstName.Length > 0 ? firstName[0].ToString().ToUpper() : "U";

        DateButton.Content = $"▦   {selectedDate:MMMM, yyyy}   ▼";
        SelectedDateText.Text = $"Transactions for {selectedDate:MMMM dd, yyyy}";
    }

    private async Task LoadTopCards()
    {
        try
        {
            await using var con = DatabaseHelper.GetConnection();
            await con.OpenAsync();

            decimal allowance = await GetDecimal(con,
                "SELECT IFNULL(SUM(AllowanceAmount),0) FROM Allowances WHERE UserID=@u AND IsActive=1");

            decimal savings = await GetDecimal(con,
                "SELECT IFNULL(SUM(Balance),0) FROM Savings WHERE UserID=@u");

            decimal spent = await GetDecimal(con,
                @"SELECT IFNULL(SUM(Amount),0)
                  FROM Expenses
                  WHERE UserID=@u
                  AND MONTH(ExpenseDateTime)=@m
                  AND YEAR(ExpenseDateTime)=@y");

            decimal remaining = allowance + savings - spent;

            AllowanceText.Text = $"₱{allowance:N2}";
            SavingsText.Text = $"₱{savings:N2}";
            SpentText.Text = $"₱{spent:N2}";
            RemainingText.Text = $"₱{remaining:N2}";
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Load Summary Error");
        }
    }

    private async Task<decimal> GetDecimal(MySqlConnection con, string query)
    {
        await using var cmd = new MySqlCommand(query, con);

        cmd.Parameters.AddWithValue("@u", UserSession.UserID);
        cmd.Parameters.AddWithValue("@m", selectedDate.Month);
        cmd.Parameters.AddWithValue("@y", selectedDate.Year);

        object? result = await cmd.ExecuteScalarAsync();

        if (result == null || result == DBNull.Value)
            return 0;

        return Convert.ToDecimal(result);
    }

    private async Task LoadIncome()
    {
        try
        {
            await using var con = DatabaseHelper.GetConnection();
            await con.OpenAsync();

            var da = new MySqlDataAdapter(
                @"SELECT 
                    IncomeID AS ID,
                    'Income' AS Type,
                    IncomeName AS Name,
                    Category,
                    Amount,
                    IncomeDateTime AS TransactionDate,
                    DATE_FORMAT(IncomeDateTime, '%h:%i %p') AS Time,
                    IFNULL(Note, '') AS Note
                  FROM Income
                  WHERE UserID=@u AND DATE(IncomeDateTime)=@d
                  ORDER BY IncomeDateTime ASC", con);

            da.SelectCommand.Parameters.AddWithValue("@u", UserSession.UserID);
            da.SelectCommand.Parameters.AddWithValue("@d", selectedDate);

            var dt = new DataTable();
            da.Fill(dt);

            IncomeList.ItemsSource = ToTransactionList(dt);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Income Load Error");
        }
    }

    private async Task LoadExpenses()
    {
        try
        {
            await using var con = DatabaseHelper.GetConnection();
            await con.OpenAsync();

            var da = new MySqlDataAdapter(
                @"SELECT 
                    ExpenseID AS ID,
                    'Expense' AS Type,
                    ExpenseName AS Name,
                    Category,
                    Amount,
                    ExpenseDateTime AS TransactionDate,
                    DATE_FORMAT(ExpenseDateTime, '%h:%i %p') AS Time,
                    SourceType,
                    SourceID,
                    IFNULL(Note, '') AS Note
                  FROM Expenses
                  WHERE UserID=@u AND DATE(ExpenseDateTime)=@d
                  ORDER BY ExpenseDateTime ASC", con);

            da.SelectCommand.Parameters.AddWithValue("@u", UserSession.UserID);
            da.SelectCommand.Parameters.AddWithValue("@d", selectedDate);

            var dt = new DataTable();
            da.Fill(dt);

            ExpenseList.ItemsSource = ToTransactionList(dt);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Expense Load Error");
        }
    }

    private static List<TransactionItem> ToTransactionList(DataTable dt)
    {
        var list = new List<TransactionItem>();

        foreach (DataRow row in dt.Rows)
        {
            list.Add(new TransactionItem
            {
                ID = Convert.ToInt32(row["ID"]),
                Type = row["Type"]?.ToString() ?? "",
                Name = row["Name"]?.ToString() ?? "",
                Category = row["Category"]?.ToString() ?? "",
                Amount = Convert.ToDecimal(row["Amount"]),
                Time = row["Time"]?.ToString() ?? "",
                Note = row["Note"]?.ToString() ?? ""
            });
        }

        return list;
    }

    private void EditTransaction_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not TransactionItem item)
            return;

        selectedTransaction = item;

        EditTypeBox.SelectedIndex = item.Type == "Income" ? 0 : 1;
        EditNameBox.Text = item.Name;
        EditCategoryBox.Text = item.Category;
        EditAmountBox.Text = item.Amount.ToString("0.00");
        EditNoteBox.Text = item.Note;
    }

    private async void ConfirmEdit_Click(object sender, RoutedEventArgs e)
    {
        if (selectedTransaction == null)
        {
            MessageBox.Show("Please select a transaction first.");
            return;
        }

        if (!decimal.TryParse(EditAmountBox.Text, out decimal amount))
        {
            MessageBox.Show("Amount must be numeric.");
            return;
        }

        string name = EditNameBox.Text.Trim();
        string category = EditCategoryBox.Text.Trim();
        string note = EditNoteBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(category))
        {
            MessageBox.Show("Name and category are required.");
            return;
        }

        try
        {
            await using var con = DatabaseHelper.GetConnection();
            await con.OpenAsync();

            if (selectedTransaction.Type == "Income")
            {
                var cmd = new MySqlCommand(
                    @"UPDATE Income
                      SET IncomeName=@n,
                          Category=@c,
                          Amount=@a,
                          Note=@note
                      WHERE IncomeID=@id AND UserID=@u", con);

                cmd.Parameters.AddWithValue("@n", name);
                cmd.Parameters.AddWithValue("@c", category);
                cmd.Parameters.AddWithValue("@a", amount);
                cmd.Parameters.AddWithValue("@note", note);
                cmd.Parameters.AddWithValue("@id", selectedTransaction.ID);
                cmd.Parameters.AddWithValue("@u", UserSession.UserID);

                await cmd.ExecuteNonQueryAsync();
            }
            else
            {
                var cmd = new MySqlCommand(
                    @"UPDATE Expenses
                      SET ExpenseName=@n,
                          Category=@c,
                          Amount=@a,
                          Note=@note
                      WHERE ExpenseID=@id AND UserID=@u", con);

                cmd.Parameters.AddWithValue("@n", name);
                cmd.Parameters.AddWithValue("@c", category);
                cmd.Parameters.AddWithValue("@a", amount);
                cmd.Parameters.AddWithValue("@note", note);
                cmd.Parameters.AddWithValue("@id", selectedTransaction.ID);
                cmd.Parameters.AddWithValue("@u", UserSession.UserID);

                await cmd.ExecuteNonQueryAsync();
            }

            MessageBox.Show("Transaction updated.");
            await LoadData();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Edit Error");
        }
    }

    private async void DeleteTransaction_Click(object sender, RoutedEventArgs e)
    {
        if (selectedTransaction == null)
        {
            MessageBox.Show("Please select a transaction first.");
            return;
        }

        var confirm = MessageBox.Show(
            "Are you sure you want to delete this transaction?",
            "Delete Transaction",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirm != MessageBoxResult.Yes)
            return;

        try
        {
            await using var con = DatabaseHelper.GetConnection();
            await con.OpenAsync();

            string query = selectedTransaction.Type == "Income"
                ? "DELETE FROM Income WHERE IncomeID=@id AND UserID=@u"
                : "DELETE FROM Expenses WHERE ExpenseID=@id AND UserID=@u";

            var cmd = new MySqlCommand(query, con);
            cmd.Parameters.AddWithValue("@id", selectedTransaction.ID);
            cmd.Parameters.AddWithValue("@u", UserSession.UserID);

            await cmd.ExecuteNonQueryAsync();

            MessageBox.Show("Transaction deleted.");
            await LoadData();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Delete Error");
        }
    }

    private void ClearEdit_Click(object sender, RoutedEventArgs e)
    {
        ClearEditPanel();
    }

    private void ClearEditPanel()
    {
        selectedTransaction = null;
        EditTypeBox.SelectedIndex = -1;
        EditNameBox.Clear();
        EditCategoryBox.Clear();
        EditAmountBox.Clear();
        EditNoteBox.Clear();
    }

    private void AddTransaction_Click(object sender, RoutedEventArgs e)
    {
        var addWin = new AddTransactionWindow
        {
            Owner = this
        };

        bool? result = addWin.ShowDialog();
        if (result == true)
        {
            LoadData();
        }
    }

    private void Back_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }
    private void Transactions_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }

    private void Analytics_Click(object sender, RoutedEventArgs e)
    {
        Hide();

        var analytics = new AnalyticsWindow();
        analytics.Owner = this;

        analytics.ShowDialog();

        Show();
    }

    private void Mission_Click(object sender, RoutedEventArgs e)
    {
        new MissionsWindow().ShowDialog();
    }

    private void Streaks_Click(object sender, RoutedEventArgs e)
    {
        new StreakMissionWindow().ShowDialog();
    }

    public class TransactionItem
    {
        public int ID { get; set; }
        public string Type { get; set; } = "";
        public string Name { get; set; } = "";
        public string Category { get; set; } = "";
        public decimal Amount { get; set; }
        public string Time { get; set; } = "";
        public string Note { get; set; } = "";
    }
}
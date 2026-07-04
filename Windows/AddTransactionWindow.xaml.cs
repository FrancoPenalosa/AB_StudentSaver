using MySqlConnector;
using StudentSaver.Helpers;
using StudentSaver.Models;
using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace StudentSaver.Windows;

public partial class AddTransactionWindow : Window
{
    public AddTransactionWindow()
    {
        InitializeComponent();
        TransactionDatePicker.SelectedDate = DateTime.Today;
        Loaded += AddTransactionWindow_Loaded;
    }

    private async void AddTransactionWindow_Loaded(object sender, RoutedEventArgs e)
    {
        await LoadAllowances();
    }

    private async Task LoadAllowances()
    {
        AllowanceBox.Items.Clear();

        AllowanceBox.Items.Add(new AllowanceItem
        {
            AllowanceID = 0,
            AllowanceName = "💰 Savings"
        });

        await using var con = DatabaseHelper.GetConnection();
        await con.OpenAsync();

        string sql = @"
            SELECT AllowanceID, AllowanceName
            FROM Allowances
            WHERE UserID = @uid
            ORDER BY AllowanceName;";

        await using var cmd = new MySqlCommand(sql, con);
        cmd.Parameters.AddWithValue("@uid", UserSession.UserID);

        await using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            AllowanceBox.Items.Add(new AllowanceItem
            {
                AllowanceID = reader.GetInt32("AllowanceID"),
                AllowanceName = reader.GetString("AllowanceName")
            });
        }

        AllowanceBox.SelectedIndex = 0;
    }

    public class AllowanceItem
    {
        public int AllowanceID { get; set; }
        public string AllowanceName { get; set; } = "";

        public override string ToString()
        {
            return AllowanceName;
        }
    }

    private void TransactionType_Checked(object sender, RoutedEventArgs e)
    {
        if (IncomeRadio.IsChecked == true)
        {
            NameLabel.Text = "Income Name:";
            ExpensePanel.Visibility = Visibility.Collapsed;
        }
        else if (ExpenseRadio.IsChecked == true)
        {
            NameLabel.Text = "Expense Name:";
            ExpensePanel.Visibility = Visibility.Visible;
        }
    }

    // Helper to set status messages. Tries to find a control named "Msg" (TextBlock or TextBox).
    // If not present, non-empty messages fall back to a MessageBox so the user still sees feedback.
    private void SetMsg(string message)
    {
        // Try to find a named control in the XAML called "Msg" (common patterns: TextBlock or TextBox)
        var tb = FindName("Msg") as TextBlock;
        if (tb != null)
        {
            tb.Text = message;
            return;
        }

        var tbox = FindName("Msg") as TextBox;
        if (tbox != null)
        {
            tbox.Text = message;
            return;
        }

        // Fallback: don't show popup for empty/clearing messages
        if (!string.IsNullOrEmpty(message))
        {
            // Use an informational MessageBox for visible feedback when no inline control exists.
            MessageBox.Show(message, "StudentSaver", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async void Confirm_Click(object sender, RoutedEventArgs e)
    {
        SetMsg(string.Empty);

        if (IncomeRadio.IsChecked != true && ExpenseRadio.IsChecked != true)
        {
            SetMsg("Please choose Income or Expense first.");
            return;
        }

        if (string.IsNullOrWhiteSpace(NameBox.Text))
        {
            SetMsg(IncomeRadio.IsChecked == true ? "Enter income name." : "Enter expense name.");
            return;
        }

        if (!decimal.TryParse(AmountBox.Text, out decimal amount) || amount <= 0)
        {
            SetMsg("Enter a valid amount.");
            return;
        }

        DateTime transactionDate = TransactionDatePicker.SelectedDate ?? DateTime.Today;

        try
        {
            await using var con = DatabaseHelper.GetConnection();
            await con.OpenAsync();

            if (IncomeRadio.IsChecked == true)
            {
                await AddIncome(con, NameBox.Text.Trim(), amount, transactionDate);
            }
            else
            {
                if (AllowanceBox.SelectedItem is not AllowanceItem source)
                {
                    SetMsg("Please choose where to deduct from.");
                    return;
                }

                string category = ((ComboBoxItem?)ExpenseCategoryBox.SelectedItem)?.Content?.ToString() ?? "Other";

                await AddExpense(
                    con,
                    NameBox.Text.Trim(),
                    category,
                    amount,
                    source.AllowanceID,
                    transactionDate);
            }

            MessageBox.Show("Transaction successful!", "StudentSaver", MessageBoxButton.OK, MessageBoxImage.Information);
            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            SetMsg(ex.Message);
        }
    }

    private static async Task AddIncome(MySqlConnection con, string incomeName, decimal amount, DateTime date)
    {
        await using var transaction = await con.BeginTransactionAsync();

        try
        {
            await using var incomeCmd = new MySqlCommand(
                @"INSERT INTO Income(UserID, IncomeName, Category, Amount, IncomeDateTime)
                  VALUES(@u, @n, 'Savings', @a, @d);", con, transaction);

            incomeCmd.Parameters.AddWithValue("@u", UserSession.UserID);
            incomeCmd.Parameters.AddWithValue("@n", incomeName);
            incomeCmd.Parameters.AddWithValue("@a", amount);
            incomeCmd.Parameters.AddWithValue("@d", date);
            await incomeCmd.ExecuteNonQueryAsync();

            await using var savingsCmd = new MySqlCommand(
                @"INSERT INTO Savings(UserID, Balance)
                  VALUES(@u, @a)
                  ON DUPLICATE KEY UPDATE Balance = Balance + @a;", con, transaction);

            savingsCmd.Parameters.AddWithValue("@u", UserSession.UserID);
            savingsCmd.Parameters.AddWithValue("@a", amount);
            await savingsCmd.ExecuteNonQueryAsync();

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private static async Task AddExpense(
        MySqlConnection con,
        string expenseName,
        string category,
        decimal amount,
        int sourceId,
        DateTime date)
    {
        string sourceType = sourceId == 0 ? "Savings" : "Allowance";

        await using var cmd = new MySqlCommand(
            @"INSERT INTO Expenses(UserID, ExpenseName, Category, Amount, ExpenseDateTime, SourceType, SourceID)
              VALUES(@u, @n, @c, @a, @d, @st, @sid);", con);

        cmd.Parameters.AddWithValue("@u", UserSession.UserID);
        cmd.Parameters.AddWithValue("@n", expenseName);
        cmd.Parameters.AddWithValue("@c", category);
        cmd.Parameters.AddWithValue("@a", amount);
        cmd.Parameters.AddWithValue("@d", date);
        cmd.Parameters.AddWithValue("@st", sourceType);

        if (sourceId == 0)
            cmd.Parameters.AddWithValue("@sid", DBNull.Value);
        else
            cmd.Parameters.AddWithValue("@sid", sourceId);

        await cmd.ExecuteNonQueryAsync();
    }

    private void Clear_Click(object sender, RoutedEventArgs e)
    {
        IncomeRadio.IsChecked = false;
        ExpenseRadio.IsChecked = false;
        NameBox.Clear();
        AmountBox.Clear();
        TransactionDatePicker.SelectedDate = DateTime.Today;
        ExpenseCategoryBox.SelectedIndex = 0;

        if (AllowanceBox.Items.Count > 0)
            AllowanceBox.SelectedIndex = 0;

        ExpensePanel.Visibility = Visibility.Collapsed;
        NameLabel.Text = "Name:";
        SetMsg(string.Empty);
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
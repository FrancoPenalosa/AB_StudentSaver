using MySqlConnector;
using StudentSaver.Helpers;
using StudentSaver.Models;
using StudentSaver.Services;
using System;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace StudentSaver.Windows;

public partial class HomeWindow : Window
{
    private int selectedMonth = DateTime.Now.Month;
    private int selectedYear = DateTime.Now.Year;

    public HomeWindow()
    {
        InitializeComponent();

        selectedMonth = DateTime.Now.Month;
        selectedYear = DateTime.Now.Year;

        MonthButton.Content = $"▦   {new DateTime(selectedYear, selectedMonth, 1):MMMM, yyyy}   ▼";

        SetupUserHeader();
        Loaded += async (_, __) => await LoadData();
    }

    void SetupUserHeader()
    {
        string displayName = string.IsNullOrWhiteSpace(UserSession.FullName)
            ? UserSession.Username
            : UserSession.FullName;

        string firstName = displayName?
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .FirstOrDefault() ?? "User";

        string initial = firstName.Length > 0
            ? firstName[0].ToString().ToUpper()
            : "U";

        WelcomeText.Text = $"Welcome back, {firstName}!";
        ProfileCircleButton.Content = initial;
        ProfileInitialText.Text = initial;
        ProfileFirstNameText.Text = firstName;
        ProfileFullNameText.Text = string.IsNullOrWhiteSpace(displayName) ? "StudentSaver User" : displayName;
        ProfileOccupationText.Text = string.IsNullOrWhiteSpace(UserSession.Occupation) ? "Student" : UserSession.Occupation;
    }

    private void SignOut_Click(object sender, RoutedEventArgs e)
    {
        var result = MessageBox.Show(
            "Are you sure you want to sign out?",
            "Confirm Sign Out",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result == MessageBoxResult.Yes)
        {
            new LoginWindow().Show();
            Close();
        }
    }

    async Task LoadData()
    {
        try
        {
            await using var con = DatabaseHelper.GetConnection();
            await con.OpenAsync();

            decimal allowance = await GetDecimal(con,
     "SELECT IFNULL(SUM(BudgetLimit),0) FROM Allowances WHERE UserID=@u");

            decimal savings = await GetDecimal(con,
                "SELECT IFNULL(SUM(Balance),0) FROM Savings WHERE UserID=@u");

            decimal spent = await GetMonthlySpent(con);

            decimal remaining = allowance + savings - spent;

            AllowanceText.Text = $"₱{allowance:N2}";
            SavingsText.Text = $"₱{savings:N2}";
            SpentText.Text = $"₱{spent:N2}";
            RemainingText.Text = $"₱{remaining:N2}";

            MonthTitle.Text = $"Monthly Transaction: {new DateTime(selectedYear, selectedMonth, 1):MMMM yyyy}";

            var da = new MySqlDataAdapter(
                @"SELECT 'Income' AS Type, IncomeName AS Name, Category, Amount, IncomeDateTime AS Date
                  FROM Income
                  WHERE UserID=@u
                  AND MONTH(IncomeDateTime)=@m
                  AND YEAR(IncomeDateTime)=@y

                  UNION ALL

                  SELECT 'Expense' AS Type, ExpenseName AS Name, Category, Amount, ExpenseDateTime AS Date
                  FROM Expenses
                  WHERE UserID=@u
                  AND MONTH(ExpenseDateTime)=@m
                  AND YEAR(ExpenseDateTime)=@y

                  ORDER BY Date DESC", con);

            da.SelectCommand.Parameters.AddWithValue("@u", UserSession.UserID);
            da.SelectCommand.Parameters.AddWithValue("@m", selectedMonth);
            da.SelectCommand.Parameters.AddWithValue("@y", selectedYear);

            var dt = new DataTable();
            da.Fill(dt);

            RecentList.ItemsSource = dt.DefaultView;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "StudentSaver", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    async Task<decimal> GetMonthlySpent(MySqlConnection con)
    {
        await using var cmd = new MySqlCommand(
            @"SELECT IFNULL(SUM(Amount),0)
              FROM Expenses
              WHERE UserID=@u
              AND MONTH(ExpenseDateTime)=@m
              AND YEAR(ExpenseDateTime)=@y", con);

        cmd.Parameters.AddWithValue("@u", UserSession.UserID);
        cmd.Parameters.AddWithValue("@m", selectedMonth);
        cmd.Parameters.AddWithValue("@y", selectedYear);

        object? result = await cmd.ExecuteScalarAsync();

        if (result == null || result == DBNull.Value)
            return 0;

        return Convert.ToDecimal(result);
    }

    async Task<decimal> GetDecimal(MySqlConnection con, string query)
    {
        await using var cmd = new MySqlCommand(query, con);
        cmd.Parameters.AddWithValue("@u", UserSession.UserID);

        object? result = await cmd.ExecuteScalarAsync();

        if (result == null || result == DBNull.Value)
            return 0;

        return Convert.ToDecimal(result);
    }

    private async Task LoadAllowancesForDelete()
    {
        await using var con = DatabaseHelper.GetConnection();
        await con.OpenAsync();

        var da = new MySqlDataAdapter(
            @"SELECT AllowanceID, AllowanceName
FROM Allowances
WHERE UserID=@u
ORDER BY AllowanceName", con);

        da.SelectCommand.Parameters.AddWithValue("@u", UserSession.UserID);

        var dt = new DataTable();
        da.Fill(dt);

        DeleteAllowanceBox.ItemsSource = dt.DefaultView;
    }

    private async void AddTransaction_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            AddTransactionWindow window = new AddTransactionWindow();
            window.Owner = this;

            bool? result = window.ShowDialog();

            if (result == true)
            {
                await LoadData();
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "StudentSaver",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    async void Allowance_Click(object sender, RoutedEventArgs e)
    {
        if (AllowancePopup.Visibility == Visibility.Visible)
        {
            AllowancePopup.Visibility = Visibility.Collapsed;
            return;
        }

        MonthYearPopup.Visibility = Visibility.Collapsed;
        ProfilePanel.Visibility = Visibility.Collapsed;

        await LoadAllowancesForDelete();
        AllowancePopup.Visibility = Visibility.Visible;
    }

    private async void SaveAllowance_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(AllowanceNameBox.Text))
        {
            MessageBox.Show("Enter allowance name.");
            return;
        }

        if (!decimal.TryParse(AllowanceAmountBox.Text, out decimal amount))
        {
            MessageBox.Show("Allowance amount must be numeric.");
            return;
        }

        if (!decimal.TryParse(AllowanceBudgetBox.Text, out decimal budget))
        {
            MessageBox.Show("Budget limit must be numeric.");
            return;
        }

        if (budget > amount)
        {
            MessageBox.Show("Budget limit cannot be greater than allowance amount.");
            return;
        }

        try
        {
            await using var con = DatabaseHelper.GetConnection();
            await con.OpenAsync();

            var cmd = new MySqlCommand(
                @"INSERT INTO Allowances
(
    UserID,
    AllowanceName,
    Frequency,
    BudgetLimit
)
VALUES
(
    @u,
    @n,
    @f,
    @b
)", con);

            cmd.Parameters.AddWithValue("@u", UserSession.UserID);
            cmd.Parameters.AddWithValue("@n", AllowanceNameBox.Text.Trim());
            cmd.Parameters.AddWithValue("@f", ((ComboBoxItem)AllowanceFrequencyBox.SelectedItem).Content?.ToString() ?? "Daily");
            
            cmd.Parameters.AddWithValue("@b", budget);
            

            await cmd.ExecuteNonQueryAsync();

            AllowanceNameBox.Clear();
            AllowanceAmountBox.Clear();
            AllowanceBudgetBox.Clear();
            AllowanceFrequencyBox.SelectedIndex = 0;

            await LoadAllowancesForDelete();
            await LoadData();

            MessageBox.Show("Allowance saved.");
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Allowance Error");
        }
    }

    private async void DeleteAllowance_Click(object sender, RoutedEventArgs e)
    {
        if (DeleteAllowanceBox.SelectedValue == null)
        {
            MessageBox.Show("Please select an allowance to delete.");
            return;
        }

        var confirm = MessageBox.Show(
            "Are you sure you want to delete this allowance?",
            "Delete Allowance",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirm != MessageBoxResult.Yes)
            return;

        try
        {
            await using var con = DatabaseHelper.GetConnection();
            await con.OpenAsync();

            var cmd = new MySqlCommand(
                @"DELETE FROM Allowances
WHERE AllowanceID = @id
AND UserID = @u", con);

            cmd.Parameters.AddWithValue("@id", DeleteAllowanceBox.SelectedValue);
            cmd.Parameters.AddWithValue("@u", UserSession.UserID);

            await cmd.ExecuteNonQueryAsync();

            await LoadAllowancesForDelete();
            await LoadData();

            MessageBox.Show("Allowance deleted.");
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Delete Error");
        }
    }

    private void CloseAllowance_Click(object sender, RoutedEventArgs e)
    {
        AllowancePopup.Visibility = Visibility.Collapsed;
    }

    void Month_Click(object sender, RoutedEventArgs e)
    {
        MonthSelectBox.SelectedIndex = selectedMonth - 1;
        YearSelectBox.Text = selectedYear.ToString();

        AllowancePopup.Visibility = Visibility.Collapsed;
        ProfilePanel.Visibility = Visibility.Collapsed;

        MonthYearPopup.Visibility =
            MonthYearPopup.Visibility == Visibility.Visible
                ? Visibility.Collapsed
                : Visibility.Visible;
    }

    private async void ApplyMonthYear_Click(object sender, RoutedEventArgs e)
    {
        if (MonthSelectBox.SelectedIndex < 0)
        {
            MessageBox.Show("Please select a month.");
            return;
        }

        if (!int.TryParse(YearSelectBox.Text, out int year))
        {
            MessageBox.Show("Please enter a valid year.");
            return;
        }

        int month = MonthSelectBox.SelectedIndex + 1;
        int currentYear = DateTime.Now.Year;
        int currentMonth = DateTime.Now.Month;

        if (year < 2020 || year > currentYear)
        {
            MessageBox.Show($"Year must be from 2020 to {currentYear}.");
            return;
        }

        if (year == currentYear && month > currentMonth)
        {
            MessageBox.Show("You cannot select a future month.");
            return;
        }

        selectedMonth = month;
        selectedYear = year;

        MonthButton.Content = $"▦   {new DateTime(selectedYear, selectedMonth, 1):MMMM, yyyy}   ▼";

        MonthYearPopup.Visibility = Visibility.Collapsed;

        await LoadData();
    }

    private void CloseMonthYear_Click(object sender, RoutedEventArgs e)
    {
        MonthYearPopup.Visibility = Visibility.Collapsed;
    }

    async void CalendarDay_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag == null)
            return;

        if (!int.TryParse(btn.Tag.ToString(), out int day))
            return;

        try
        {
            DateTime selectedDate = new DateTime(selectedYear, selectedMonth, day);

            Hide();

            var w = new DayTransactionWindow(selectedDate);
            w.Owner = this;

            bool? result = w.ShowDialog();

            Show();

            if (result == true)
                await LoadData();
        }
        catch (Exception ex)
        {
            Show();
            MessageBox.Show(ex.Message, "Calendar Error");
        }
    }

    private void Analytics_Click(object sender, RoutedEventArgs e)
    {
        Hide();

        AnalyticsWindow analytics = new AnalyticsWindow();
        analytics.Owner = this;

        analytics.ShowDialog();

        Show();

        _ = LoadData();
    }

    void Missions_Click(object sender, RoutedEventArgs e)
    {
        new MissionsWindow().ShowDialog();
    }

    void Streak_Click(object sender, RoutedEventArgs e)
    {
        new StreakMissionWindow().ShowDialog();
    }

    void Notifications_Click(object sender, RoutedEventArgs e)
    {
        new NotificationsWindow().ShowDialog();
    }

    void Profile_Click(object sender, RoutedEventArgs e)
    {
        MonthYearPopup.Visibility = Visibility.Collapsed;
        AllowancePopup.Visibility = Visibility.Collapsed;

        ProfilePanel.Visibility =
            ProfilePanel.Visibility == Visibility.Visible
                ? Visibility.Collapsed
                : Visibility.Visible;
    }

    void Account_Click(object sender, RoutedEventArgs e)
    {
        new MeetTheTeamWindow().ShowDialog();
    }

    void Refresh_Click(object sender, RoutedEventArgs e)
    {
        _ = LoadData();
    }
}
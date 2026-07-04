using MySqlConnector;
using StudentSaver.Helpers;
using StudentSaver.Models;
using StudentSaver.Services;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace StudentSaver.Windows;

public partial class AnalyticsWindow : Window
{
    private int selectedMonth = DateTime.Now.Month;
    private int selectedYear = DateTime.Now.Year;
    private bool showPie = true;
    private bool showPercent = false;
    private List<AnalyticsItem> chartItems = new();

    public AnalyticsWindow()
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

    async Task LoadData()
    {
        try
        {
            await using var con = DatabaseHelper.GetConnection();
            await con.OpenAsync();

            decimal allowance = await GetDecimal(con,
          "SELECT IFNULL(SUM(BudgetLimit),0) FROM Allowances WHERE UserID=@u");
            decimal savings = await GetDecimal(con, "SELECT IFNULL(SUM(Balance),0) FROM Savings WHERE UserID=@u");
            decimal spent = await GetMonthlySpent(con);
            decimal remaining = allowance + savings - spent;

            AllowanceText.Text = $"₱{allowance:N2}";
            SavingsText.Text = $"₱{savings:N2}";
            SpentText.Text = $"₱{spent:N2}";
            RemainingText.Text = $"₱{remaining:N2}";

            await LoadAnalytics(con);
            DrawChart();
            UpdateCategoryList();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Analytics Error", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    async Task LoadAnalytics(MySqlConnection con)
    {
        chartItems.Clear();
        await using var cmd = new MySqlCommand(
            @"SELECT Category, IFNULL(SUM(Amount),0) AS Total
              FROM Expenses
              WHERE UserID=@u AND MONTH(ExpenseDateTime)=@m AND YEAR(ExpenseDateTime)=@y
              GROUP BY Category
              ORDER BY Total DESC", con);

        cmd.Parameters.AddWithValue("@u", UserSession.UserID);
        cmd.Parameters.AddWithValue("@m", selectedMonth);
        cmd.Parameters.AddWithValue("@y", selectedYear);

        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            chartItems.Add(new AnalyticsItem
            {
                Category = r["Category"]?.ToString() ?? "Other",
                Amount = Convert.ToDecimal(r["Total"])
            });
        }
    }

    async Task<decimal> GetMonthlySpent(MySqlConnection con)
    {
        await using var cmd = new MySqlCommand(
            @"SELECT IFNULL(SUM(Amount),0) FROM Expenses
              WHERE UserID=@u AND MONTH(ExpenseDateTime)=@m AND YEAR(ExpenseDateTime)=@y", con);
        cmd.Parameters.AddWithValue("@u", UserSession.UserID);
        cmd.Parameters.AddWithValue("@m", selectedMonth);
        cmd.Parameters.AddWithValue("@y", selectedYear);
        object? result = await cmd.ExecuteScalarAsync();
        return result == null || result == DBNull.Value ? 0 : Convert.ToDecimal(result);
    }

    async Task<decimal> GetDecimal(MySqlConnection con, string query)
    {
        await using var cmd = new MySqlCommand(query, con);
        cmd.Parameters.AddWithValue("@u", UserSession.UserID);
        object? result = await cmd.ExecuteScalarAsync();
        return result == null || result == DBNull.Value ? 0 : Convert.ToDecimal(result);
    }

    void DrawChart()
    {
        ChartCanvas.Children.Clear();
        ChartTitle.Text = $"Monthly Expense Breakdown - {new DateTime(selectedYear, selectedMonth, 1):MMMM yyyy}";
        if (chartItems.Count == 0 || chartItems.Sum(x => x.Amount) <= 0)
        {
            var empty = new TextBlock { Text = "No expenses for this month yet.", Foreground = Brushes.SeaGreen, FontSize = 22, FontWeight = FontWeights.Bold };
            Canvas.SetLeft(empty, 240); Canvas.SetTop(empty, 220); ChartCanvas.Children.Add(empty);
            return;
        }
        if (showPie) DrawPieChart(); else DrawBarChart();
        PieButton.Background = showPie ? BrushFrom("#5F9D68") : Brushes.White;
        PieButton.Foreground = showPie ? Brushes.White : BrushFrom("#4F8E5C");
        BarButton.Background = !showPie ? BrushFrom("#5F9D68") : Brushes.White;
        BarButton.Foreground = !showPie ? Brushes.White : BrushFrom("#4F8E5C");
    }

    void DrawPieChart()
    {
        double total = (double)chartItems.Sum(x => x.Amount);
        double cx = 370, cy = 240, radius = 155, startAngle = -90;
        var colors = ChartColors();
        for (int i = 0; i < chartItems.Count; i++)
        {
            double sweep = ((double)chartItems[i].Amount / total) * 360.0;
            var path = CreatePieSlice(cx, cy, radius, startAngle, sweep, colors[i % colors.Length]);
            ChartCanvas.Children.Add(path);
            double mid = startAngle + sweep / 2;
            double lx = cx + Math.Cos(mid * Math.PI / 180) * (radius + 35);
            double ly = cy + Math.Sin(mid * Math.PI / 180) * (radius + 20);
            var label = new TextBlock { Text = $"{chartItems[i].Percent(total):0.0}%", Foreground = BrushFrom("#4F8E5C"), FontSize = 14 };
            Canvas.SetLeft(label, lx); Canvas.SetTop(label, ly); ChartCanvas.Children.Add(label);
            startAngle += sweep;
        }
    }

    Path CreatePieSlice(double cx, double cy, double r, double startAngle, double sweepAngle, Brush fill)
    {
        double startRad = startAngle * Math.PI / 180;
        double endRad = (startAngle + sweepAngle) * Math.PI / 180;
        Point start = new(cx + r * Math.Cos(startRad), cy + r * Math.Sin(startRad));
        Point end = new(cx + r * Math.Cos(endRad), cy + r * Math.Sin(endRad));
        bool largeArc = sweepAngle > 180;
        var figure = new PathFigure { StartPoint = new Point(cx, cy) };
        figure.Segments.Add(new LineSegment(start, true));
        figure.Segments.Add(new ArcSegment(end, new Size(r, r), 0, largeArc, SweepDirection.Clockwise, true));
        figure.Segments.Add(new LineSegment(new Point(cx, cy), true));
        return new Path { Fill = fill, Stroke = Brushes.Transparent, Data = new PathGeometry(new[] { figure }) };
    }

    void DrawBarChart()
    {
        double max = (double)chartItems.Max(x => x.Amount);
        double left = 80, bottom = 430, chartHeight = 310, barWidth = 95, gap = 45;
        var colors = ChartColors();
        for (int i = 0; i < chartItems.Count; i++)
        {
            double h = max == 0 ? 0 : ((double)chartItems[i].Amount / max) * chartHeight;
            var rect = new Rectangle { Width = barWidth, Height = h, Fill = colors[i % colors.Length], RadiusX = 20, RadiusY = 20 };
            Canvas.SetLeft(rect, left + i * (barWidth + gap)); Canvas.SetTop(rect, bottom - h); ChartCanvas.Children.Add(rect);
            var label = new TextBlock { Text = chartItems[i].Category, Foreground = BrushFrom("#4F8E5C"), FontSize = 13, Width = barWidth + 30, TextAlignment = TextAlignment.Center };
            Canvas.SetLeft(label, left + i * (barWidth + gap) - 10); Canvas.SetTop(label, bottom + 8); ChartCanvas.Children.Add(label);
            var value = new TextBlock { Text = showPercent ? $"{chartItems[i].Percent((double)chartItems.Sum(x => x.Amount)):0.0}%" : $"₱{chartItems[i].Amount:N0}", Foreground = BrushFrom("#4F8E5C"), FontSize = 13, FontWeight = FontWeights.Bold, Width = barWidth + 30, TextAlignment = TextAlignment.Center };
            Canvas.SetLeft(value, left + i * (barWidth + gap) - 10); Canvas.SetTop(value, bottom - h - 25); ChartCanvas.Children.Add(value);
        }
    }

    void UpdateCategoryList()
    {
        decimal total = chartItems.Sum(x => x.Amount);
        foreach (var item in chartItems)
            item.DisplayValue = showPercent && total > 0 ? $"{(item.Amount / total) * 100m:0.0}%" : $"₱{item.Amount:N2}";
        CategoryList.ItemsSource = null;
        CategoryList.ItemsSource = chartItems;
        PesoButton.Background = !showPercent ? BrushFrom("#5F9D68") : Brushes.White;
        PesoButton.Foreground = !showPercent ? Brushes.White : BrushFrom("#4F8E5C");
        PercentButton.Background = showPercent ? BrushFrom("#5F9D68") : Brushes.White;
        PercentButton.Foreground = showPercent ? Brushes.White : BrushFrom("#4F8E5C");
    }

    Brush[] ChartColors() => new Brush[] { BrushFrom("#8ADB1C"), BrushFrom("#CFF66E"), BrushFrom("#5F9D68"), BrushFrom("#B895F5"), BrushFrom("#E47558"), BrushFrom("#DFF47E") };
    SolidColorBrush BrushFrom(string hex) => (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;

    void Pie_Click(object sender, RoutedEventArgs e) { showPie = true; DrawChart(); }
    void Bar_Click(object sender, RoutedEventArgs e) { showPie = false; DrawChart(); }
    void Peso_Click(object sender, RoutedEventArgs e) { showPercent = false; UpdateCategoryList(); DrawChart(); }
    void Percent_Click(object sender, RoutedEventArgs e) { showPercent = true; UpdateCategoryList(); DrawChart(); }

    void Month_Click(object sender, RoutedEventArgs e)
    {
        MonthSelectBox.SelectedIndex = selectedMonth - 1;
        YearSelectBox.Text = selectedYear.ToString();
        AllowancePopup.Visibility = Visibility.Collapsed;
        ProfilePanel.Visibility = Visibility.Collapsed;
        MonthYearPopup.Visibility = MonthYearPopup.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
    }

    private async void ApplyMonthYear_Click(object sender, RoutedEventArgs e)
    {
        if (MonthSelectBox.SelectedIndex < 0 || !int.TryParse(YearSelectBox.Text, out int year)) { MessageBox.Show("Select a valid month and year."); return; }
        int month = MonthSelectBox.SelectedIndex + 1;
        int currentYear = DateTime.Now.Year, currentMonth = DateTime.Now.Month;
        if (year < 2020 || year > currentYear) { MessageBox.Show($"Year must be from 2020 to {currentYear}."); return; }
        if (year == currentYear && month > currentMonth) { MessageBox.Show("You cannot select a future month."); return; }
        selectedMonth = month; selectedYear = year;
        MonthButton.Content = $"▦   {new DateTime(selectedYear, selectedMonth, 1):MMMM, yyyy}   ▼";
        MonthYearPopup.Visibility = Visibility.Collapsed;
        await LoadData();
    }
    private void CloseMonthYear_Click(object sender, RoutedEventArgs e) => MonthYearPopup.Visibility = Visibility.Collapsed;

    async void Allowance_Click(object sender, RoutedEventArgs e)
    {
        if (AllowancePopup.Visibility == Visibility.Visible) { AllowancePopup.Visibility = Visibility.Collapsed; return; }
        MonthYearPopup.Visibility = Visibility.Collapsed; ProfilePanel.Visibility = Visibility.Collapsed;
        await LoadAllowancesForDelete(); AllowancePopup.Visibility = Visibility.Visible;
    }

    private async Task LoadAllowancesForDelete()
    {
        await using var con = DatabaseHelper.GetConnection(); await con.OpenAsync();
        var da = new MySqlDataAdapter(@"SELECT AllowanceID, AllowanceName
FROM Allowances
WHERE UserID=@u
ORDER BY AllowanceName", con);
        da.SelectCommand.Parameters.AddWithValue("@u", UserSession.UserID);
        var dt = new DataTable(); da.Fill(dt); DeleteAllowanceBox.ItemsSource = dt.DefaultView;
    }

    private async void SaveAllowance_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(AllowanceNameBox.Text)) { MessageBox.Show("Enter allowance name."); return; }
        if (!decimal.TryParse(AllowanceAmountBox.Text, out decimal amount)) { MessageBox.Show("Allowance amount must be numeric."); return; }
        if (!decimal.TryParse(AllowanceBudgetBox.Text, out decimal budget)) { MessageBox.Show("Budget limit must be numeric."); return; }
        if (budget > amount) { MessageBox.Show("Budget limit cannot be greater than allowance amount."); return; }
        try
        {
            await using var con = DatabaseHelper.GetConnection(); await con.OpenAsync();
            var cmd = new MySqlCommand(@"
INSERT INTO Allowances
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
            cmd.Parameters.AddWithValue("@a", amount); cmd.Parameters.AddWithValue("@b", budget); cmd.Parameters.AddWithValue("@c", amount);
            await cmd.ExecuteNonQueryAsync();
            AllowanceNameBox.Clear(); AllowanceAmountBox.Clear(); AllowanceBudgetBox.Clear(); AllowanceFrequencyBox.SelectedIndex = 0;
            await LoadAllowancesForDelete(); await LoadData(); MessageBox.Show("Allowance saved.");
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Allowance Error"); }
    }

    private async void DeleteAllowance_Click(object sender, RoutedEventArgs e)
    {
        if (DeleteAllowanceBox.SelectedValue == null) { MessageBox.Show("Please select an allowance to delete."); return; }
        if (MessageBox.Show("Are you sure you want to delete this allowance?", "Delete Allowance", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        try
        {
            await using var con = DatabaseHelper.GetConnection(); await con.OpenAsync();
            var cmd = new MySqlCommand(@"DELETE FROM Allowances
WHERE AllowanceID=@id
AND UserID=@u", con);
            cmd.Parameters.AddWithValue("@id", DeleteAllowanceBox.SelectedValue); cmd.Parameters.AddWithValue("@u", UserSession.UserID);
            await cmd.ExecuteNonQueryAsync(); await LoadAllowancesForDelete(); await LoadData(); MessageBox.Show("Allowance deleted.");
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Delete Error"); }
    }
    private void CloseAllowance_Click(object sender, RoutedEventArgs e) => AllowancePopup.Visibility = Visibility.Collapsed;

    async void AddExpense_Click(object sender, RoutedEventArgs e)
    {
        var w = new SimpleEntryWindow("Add Expense", new[] { "Expense Name", "Category", "Amount" });
        if (w.ShowDialog() != true) return;
        if (!decimal.TryParse(w.Values[2], out decimal amount)) { MessageBox.Show("Please enter a valid amount."); return; }
        try
        {
            await using var con = DatabaseHelper.GetConnection(); await con.OpenAsync();
            var cmd = new MySqlCommand(@"INSERT INTO Expenses(UserID, ExpenseName, Category, Amount, ExpenseDateTime, SourceType, SourceID) VALUES(@u,@n,@c,@a,NOW(),'Savings',NULL)", con);
            cmd.Parameters.AddWithValue("@u", UserSession.UserID); cmd.Parameters.AddWithValue("@n", w.Values[0]); cmd.Parameters.AddWithValue("@c", w.Values[1]); cmd.Parameters.AddWithValue("@a", amount);
            await cmd.ExecuteNonQueryAsync(); await LoadData();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "StudentSaver"); }
    }

    void Profile_Click(object sender, RoutedEventArgs e)
    {
        MonthYearPopup.Visibility = Visibility.Collapsed; AllowancePopup.Visibility = Visibility.Collapsed;
        ProfilePanel.Visibility = ProfilePanel.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
    }
    void SignOut_Click(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show("Are you sure you want to sign out?", "Confirm Sign Out", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
        { new LoginWindow().Show(); Close(); }
    }
    void Account_Click(object sender, RoutedEventArgs e) => MessageBox.Show("Account editing will be connected later.");
    void Transactions_Click(object sender, RoutedEventArgs e) { new HomeWindow().Show(); Close(); }
    void Mission_Click(object sender, RoutedEventArgs e) => new MissionsWindow().ShowDialog();
    void Streaks_Click(object sender, RoutedEventArgs e) => new StreakMissionWindow().ShowDialog();
    void Notifications_Click(object sender, RoutedEventArgs e) => new NotificationsWindow().ShowDialog();
    void Refresh_Click(object sender, RoutedEventArgs e) => _ = LoadData();

    public class AnalyticsItem
    {
        public string Category { get; set; } = "Other";
        public decimal Amount { get; set; }
        public string DisplayValue { get; set; } = "";
        public double Percent(double total) => total <= 0 ? 0 : ((double)Amount / total) * 100.0;
    }
}

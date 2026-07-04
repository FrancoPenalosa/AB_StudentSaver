using System;
using System.Data;
using System.Windows;
using MySqlConnector;
using StudentSaver.Helpers;

namespace StudentSaver.Windows
{
    public partial class AdminUsersWindow : Window
    {
        public AdminUsersWindow()
        {
            InitializeComponent();
            LoadUsers();
        }

      

        async void Search_Click(object sender, RoutedEventArgs e)   
        {
            try
            {
                await using var con = DatabaseHelper.GetConnection();
                await con.OpenAsync();

                var cmd = new MySqlCommand(@"
                    SELECT UserID, FullName, Email, Occupation, Role
                    FROM Users
                    WHERE FullName LIKE @search
                    OR Email LIKE @search", con);

                cmd.Parameters.AddWithValue("@search", "%" + SearchText.Text + "%");

                var dt = new DataTable();
                new MySqlDataAdapter(cmd).Fill(dt);

                UsersGrid.ItemsSource = dt.DefaultView;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        void AddUser_Click(object sender, RoutedEventArgs e)
        {
            new RegisterWindow().ShowDialog();
        }

        void Dashboard_Click(object sender, RoutedEventArgs e)
        {
            new AdminDashboardWindow().Show();
            Close();
        }

        void Users_Click(object sender, RoutedEventArgs e)
        {
        }

        void Transactions_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Transactions page not added yet.");
        }

        void Missions_Click(object sender, RoutedEventArgs e)
        {
            new AdminDashboardWindow().Show();
            Close();
        }

        void Logout_Click(object sender, RoutedEventArgs e)
        {
            new LoginWindow().Show();
            Close();
        }
        void UserMenu_Click(object sender, RoutedEventArgs e)
        {
            UserProfilePanel.Visibility = Visibility.Visible;
        }

        void CloseProfile_Click(object sender, RoutedEventArgs e)
        {
            UserProfilePanel.Visibility = Visibility.Collapsed;
        }
        void LoadUsers()
        {
            var dt = new DataTable();
            dt.Columns.Add("Name");
            dt.Columns.Add("Email");

            dt.Rows.Add("James", "james@gmail.com");
            dt.Rows.Add("Franco", "admin@gmail.com");

            UsersGrid.ItemsSource = dt.DefaultView;
        }
    }
}
using System;
using System.Windows;
using System.Windows.Input;
using MySqlConnector;
using StudentSaver.Helpers;
using StudentSaver.Models;
using StudentSaver.Services;

namespace StudentSaver.Windows;

public partial class LoginWindow : Window
{
    private bool passwordVisible = false;

    public LoginWindow()
    {
        InitializeComponent();
    }

    async void Login_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            string login = LoginText.Text.Trim();
            string password = passwordVisible ? PasswordVisibleText.Text : PasswordText.Password;

            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
            {
                Msg.Text = "Please enter your username/email and password.";
                return;
            }

            await using var con = DatabaseHelper.GetConnection();
            await con.OpenAsync();

            var cmd = new MySqlCommand(
                @"SELECT UserID, FullName, Username, Email, Occupation, PasswordHash, Role, IsEmailVerified
                  FROM Users
                  WHERE Username=@x OR Email=@x
                  LIMIT 1", con);

            cmd.Parameters.AddWithValue("@x", login);

            await using var r = await cmd.ExecuteReaderAsync();

            if (!await r.ReadAsync())
            {
                Msg.Text = "Account not found.";
                return;
            }

            int id = r.GetInt32("UserID");
            string fullName = r["FullName"]?.ToString() ?? "";
            string username = r["Username"]?.ToString() ?? "";
            string email = r["Email"]?.ToString() ?? "";
            string occupation = r["Occupation"]?.ToString() ?? "";
            string hash = r["PasswordHash"]?.ToString() ?? "";
            string role = r["Role"]?.ToString() ?? "";
            bool verified = Convert.ToBoolean(r["IsEmailVerified"]);

            if (role == "Admin")
            {
                Msg.Text = "Admin accounts cannot use normal login.";
                return;
            }

            if (!PasswordHasher.Verify(password, hash))
            {
                Msg.Text = "Incorrect password.";
                return;
            }

            if (!verified)
            {
                Msg.Text = "Please verify your account OTP first.";
                return;
            }

            UserSession.UserID = id;
            UserSession.FullName = fullName;
            UserSession.Username = username;
            UserSession.Email = email;
            UserSession.Occupation = occupation;
            UserSession.Role = role;

            new HomeWindow().Show();
            Close();
        }
        catch (Exception ex)
        {
            Msg.Text = "Login failed: " + ex.Message;
        }
    }

    private void TogglePassword_Click(object sender, RoutedEventArgs e)
    {
        if (!passwordVisible)
        {
            PasswordVisibleText.Text = PasswordText.Password;
            PasswordText.Visibility = Visibility.Collapsed;
            PasswordVisibleText.Visibility = Visibility.Visible;
            TogglePasswordButton.Content = "Hide";
        }
        else
        {
            PasswordText.Password = PasswordVisibleText.Text;
            PasswordVisibleText.Visibility = Visibility.Collapsed;
            PasswordText.Visibility = Visibility.Visible;
            TogglePasswordButton.Content = "Show";
        }

        passwordVisible = !passwordVisible;
    }

    void Register_Click(object sender, RoutedEventArgs e)
    {
        new RegisterWindow().Show();
        Close();
    }

    void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.A && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift))
        {
            new AdminLoginWindow().Show();
            Close();
        }
    }
    private void Exit_Click(object sender, RoutedEventArgs e)
    {
        var result = MessageBox.Show(
            "Are you sure you want to exit StudentSaver?",
            "Exit StudentSaver",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result == MessageBoxResult.Yes)
        {
            Application.Current.Shutdown();
        }
    }
}

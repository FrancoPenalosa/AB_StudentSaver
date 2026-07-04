using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using MySqlConnector;
using StudentSaver.Helpers;
using StudentSaver.Services;

namespace StudentSaver.Windows;

public partial class RegisterWindow : Window
{
    bool passwordVisible = false;
    bool confirmVisible = false;

    public RegisterWindow()
    {
        InitializeComponent();
        OccupationBox.SelectedIndex = 0;
    }

    private async void Register_Click(object s, RoutedEventArgs e)
    {
        bool IsAllowedEmail(string email)
        {
            string[] allowedDomains =
            {
                "@sgen.edu.ph",
                "@southville.edu.ph",
                "@gmail.com",
                "@yahoo.com",
                "@outlook.com"
            };

            return allowedDomains.Any(domain =>
                email.EndsWith(domain, StringComparison.OrdinalIgnoreCase));
        }

        string email = EmailText.Text.Trim();
        string password = passwordVisible ? PasswordVisibleText.Text : PasswordText.Password;
        string confirmPassword = confirmVisible ? ConfirmVisibleText.Text : ConfirmText.Password;

        if (!IsAllowedEmail(email))
        {
            Msg.Text = "Only @sgen.edu.ph, @southville.edu.ph, @gmail.com, @yahoo.com, and @outlook.com emails are allowed.";
            return;
        }

        if (!Regex.IsMatch(password, @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z\d]).{8,}$"))
        {
            Msg.Text = "Password must be at least 8 characters and contain uppercase, lowercase, number, and special character.";
            return;
        }

        try
        {
            if (password != confirmPassword)
            {
                Msg.Text = "Passwords do not match.";
                return;
            }

            if (string.IsNullOrWhiteSpace(FullNameText.Text) ||
                string.IsNullOrWhiteSpace(EmailText.Text) ||
                string.IsNullOrWhiteSpace(UsernameText.Text) ||
                string.IsNullOrWhiteSpace(password))
            {
                Msg.Text = "Complete all required fields.";
                return;
            }

            await using var con = DatabaseHelper.GetConnection();
            await con.OpenAsync();

            var cmd = new MySqlCommand(
                "INSERT INTO Users(FullName,Email,Username,Occupation,PasswordHash,Role,IsEmailVerified) VALUES(@f,@e,@un,@o,@p,'Student',0); SELECT LAST_INSERT_ID();",
                con);

            cmd.Parameters.AddWithValue("@f", FullNameText.Text.Trim());
            cmd.Parameters.AddWithValue("@e", EmailText.Text.Trim());
            cmd.Parameters.AddWithValue("@un", UsernameText.Text.Trim());
            cmd.Parameters.AddWithValue("@o", ((System.Windows.Controls.ComboBoxItem)OccupationBox.SelectedItem).Content.ToString());
            cmd.Parameters.AddWithValue("@p", PasswordHasher.Hash(password));

            int id = Convert.ToInt32(await cmd.ExecuteScalarAsync());

            var otp = OtpService.Generate();
            await OtpService.SaveAsync(id, EmailText.Text.Trim(), otp, "REGISTER");
            await EmailService.SendOtpAsync(EmailText.Text.Trim(), otp);

            new OtpWindow(id, EmailText.Text.Trim(), "REGISTER").Show();
            Close();
        }
        catch (Exception ex)
        {
            Msg.Text = "Register failed: " + ex.Message;
        }
    }

    private void TogglePassword_Click(object sender, RoutedEventArgs e)
    {
        passwordVisible = !passwordVisible;

        if (passwordVisible)
        {
            PasswordVisibleText.Text = PasswordText.Password;
            PasswordText.Visibility = Visibility.Collapsed;
            PasswordVisibleText.Visibility = Visibility.Visible;
            PasswordEyeButton.Content = "Hide";
        }
        else
        {
            PasswordText.Password = PasswordVisibleText.Text;
            PasswordVisibleText.Visibility = Visibility.Collapsed;
            PasswordText.Visibility = Visibility.Visible;
            PasswordEyeButton.Content = "Show";
        }
    }

    private void ToggleConfirm_Click(object sender, RoutedEventArgs e)
    {
        confirmVisible = !confirmVisible;

        if (confirmVisible)
        {
            ConfirmVisibleText.Text = ConfirmText.Password;
            ConfirmText.Visibility = Visibility.Collapsed;
            ConfirmVisibleText.Visibility = Visibility.Visible;
            ConfirmEyeButton.Content = "Hide";
        }
        else
        {
            ConfirmText.Password = ConfirmVisibleText.Text;
            ConfirmVisibleText.Visibility = Visibility.Collapsed;
            ConfirmText.Visibility = Visibility.Visible;
            ConfirmEyeButton.Content = "Show";
        }
    }

    private void PasswordText_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (!passwordVisible)
            PasswordVisibleText.Text = PasswordText.Password;
    }

    private void PasswordVisibleText_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        if (passwordVisible)
            PasswordText.Password = PasswordVisibleText.Text;
    }

    private void ConfirmText_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (!confirmVisible)
            ConfirmVisibleText.Text = ConfirmText.Password;
    }

    private void ConfirmVisibleText_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        if (confirmVisible)
            ConfirmText.Password = ConfirmVisibleText.Text;
    }

    private void Back_Click(object s, RoutedEventArgs e)
    {
        new LoginWindow().Show();
        Close();
    }
}
using System.Windows; using MySqlConnector; using StudentSaver.Helpers; using StudentSaver.Models;
namespace StudentSaver.Windows;
public partial class AdminLoginWindow:Window{ public AdminLoginWindow(){InitializeComponent(); MessageBox.Show(PasswordHasher.Hash("admin123"));
    } async void Login_Click(object s,RoutedEventArgs e){ try{ await using var con=DatabaseHelper.GetConnection(); await con.OpenAsync(); var cmd=new MySqlCommand("SELECT UserID,FullName,Email,Username,Occupation,PasswordHash,Role FROM Users WHERE Username=@x OR Email=@x LIMIT 1",con); cmd.Parameters.AddWithValue("@x",LoginText.Text.Trim()); await using var r=await cmd.ExecuteReaderAsync(); if(!await r.ReadAsync()){Msg.Text="Admin not found.";return;} if(r.GetString(6)!="Admin"){Msg.Text="Only Role='Admin' can login here.";return;}
            string savedPassword = r.GetString(5);

            bool passwordOk =
                PasswordHasher.Verify(PasswordText.Password, savedPassword)
                || PasswordText.Password == savedPassword; // allows plain text test password

            if (!passwordOk)
            {
                Msg.Text = "Wrong password.";
                return;
            }
            UserSession.UserID=r.GetInt32(0);UserSession.FullName=r.GetString(1);UserSession.Email=r.GetString(2);UserSession.Username=r.GetString(3);UserSession.Occupation=r.GetString(4);UserSession.Role="Admin"; new AdminDashboardWindow().Show(); Close(); }catch(Exception ex){Msg.Text=ex.Message;} } void Back_Click(object s,RoutedEventArgs e){new LoginWindow().Show();Close();}}

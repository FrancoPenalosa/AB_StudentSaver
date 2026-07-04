using System.Threading.Tasks;
using MySqlConnector;
using StudentSaver.Helpers;
using StudentSaver.Models;

namespace StudentSaver.Services
{
    public static class NotificationService
    {
        public static async Task AddAsync(string title, string message, string type = "Info")
        {
            await using var con = DatabaseHelper.GetConnection();
            await con.OpenAsync();

            await using var cmd = new MySqlCommand(
                @"INSERT INTO Notifications(UserID, Title, Message, Type)
                  VALUES(@u, @t, @m, @type)", con);

            cmd.Parameters.AddWithValue("@u", UserSession.UserID);
            cmd.Parameters.AddWithValue("@t", title);
            cmd.Parameters.AddWithValue("@m", message);
            cmd.Parameters.AddWithValue("@type", type);

            await cmd.ExecuteNonQueryAsync();
        }
    }
}
using MySqlConnector;
namespace StudentSaver.Helpers;
public static class DatabaseHelper
{
    // CHANGE THIS: update server, uid, pwd, and port for your MySQL Workbench setup.
    public static string ConnectionString = "server=localhost;port=3306;database=STUDENTSAVERDB;uid=root;pwd=PenaFranco122007;AllowPublicKeyRetrieval=True;SslMode=None;";
    public static MySqlConnection GetConnection() => new(ConnectionString);
}

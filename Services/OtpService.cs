using MySqlConnector; using StudentSaver.Helpers;
namespace StudentSaver.Services;
public static class OtpService
{
    public static string Generate()=>Random.Shared.Next(100000,999999).ToString();
    public static async Task SaveAsync(int userId,string email,string otp,string purpose){ await using var con=DatabaseHelper.GetConnection(); await con.OpenAsync(); var cmd=new MySqlCommand("INSERT INTO OTPVerifications(UserID,Email,OTPCode,Purpose,ExpiresAt,IsUsed) VALUES(@u,@e,@o,@p,DATE_ADD(NOW(),INTERVAL 5 MINUTE),0)",con); cmd.Parameters.AddWithValue("@u",userId);cmd.Parameters.AddWithValue("@e",email);cmd.Parameters.AddWithValue("@o",otp);cmd.Parameters.AddWithValue("@p",purpose); await cmd.ExecuteNonQueryAsync(); }
    public static async Task<bool> VerifyAsync(int userId,string otp,string purpose){ await using var con=DatabaseHelper.GetConnection(); await con.OpenAsync(); var cmd=new MySqlCommand("SELECT OTPID FROM OTPVerifications WHERE UserID=@u AND OTPCode=@o AND Purpose=@p AND IsUsed=0 AND ExpiresAt>NOW() ORDER BY OTPID DESC LIMIT 1",con); cmd.Parameters.AddWithValue("@u",userId);cmd.Parameters.AddWithValue("@o",otp);cmd.Parameters.AddWithValue("@p",purpose); var id=await cmd.ExecuteScalarAsync(); if(id==null)return false; var up=new MySqlCommand("UPDATE OTPVerifications SET IsUsed=1 WHERE OTPID=@id",con); up.Parameters.AddWithValue("@id",id); await up.ExecuteNonQueryAsync(); return true; }
}

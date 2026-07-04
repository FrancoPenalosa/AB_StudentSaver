using System;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;
using System.Windows;

public static class EmailService
{
    private static readonly string senderEmail = "studentsavers019@gmail.com";
    private static readonly string appPassword = "lsfdmfezmabfdrmw";

    public static async Task SendOtpAsync(string recipient, string otp)
    {
        try
        {
            using (SmtpClient client = new SmtpClient("smtp.gmail.com", 587))
            {
                client.EnableSsl = true;
                client.UseDefaultCredentials = false;
                client.Credentials = new NetworkCredential(senderEmail, appPassword);

                MailMessage mail = new MailMessage();
                mail.From = new MailAddress(senderEmail, "StudentSaver");
                mail.To.Add(recipient);
                mail.Subject = "StudentSaver OTP Verification";
                mail.IsBodyHtml = true;

                mail.Body = $@"
                <div style='font-family:Segoe UI; padding:20px;'>
                    <h2 style='color:#5F9D68;'>StudentSaver OTP Verification</h2>
                    <p>Greetings from StudentSaver! 

Your StudentSaver Verification code is:</p>

                    <div style='
                        font-size:32px;
                        font-weight:bold;
                        color:#5F9D68;
                        padding:15px;
                        border:2px solid #5F9D68;
                        width:160px;
                        text-align:center;
                        border-radius:10px;'>
                        {otp}
                    </div>

                    <p style='margin-top:20px;'>
                        This code will expire in 10 minutes. Don't share this code with anyone.
                    </p>
                </div>";

                await client.SendMailAsync(mail);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "Failed to send OTP.\n\n" + ex.Message,
                "Email Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }
}
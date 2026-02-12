using System.Net;
using System.Net.Mail;

namespace Practical_Assignment.Services
{
    public class EmailService
  {
     private readonly IConfiguration _configuration;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
        {
          _configuration = configuration;
    _logger = logger;
   }

        public async Task<bool> SendEmailAsync(string toEmail, string subject, string htmlBody)
        {
            try
            {
      var smtpHost = _configuration["Email:SmtpHost"];
   var smtpPortStr = _configuration["Email:SmtpPort"];
  var senderEmail = _configuration["Email:SenderEmail"];
      var senderPassword = _configuration["Email:SenderPassword"];
                var senderName = _configuration["Email:SenderName"] ?? "Fresh Farm Market";

       if (string.IsNullOrEmpty(smtpHost) || string.IsNullOrEmpty(senderEmail) || string.IsNullOrEmpty(senderPassword))
      {
      _logger.LogWarning("Email SMTP settings are not configured. Skipping email send.");
            return false;
          }

        int smtpPort = int.TryParse(smtpPortStr, out var port) ? port : 587;

                var message = new MailMessage
   {
        From = new MailAddress(senderEmail, senderName),
                Subject = subject,
     Body = htmlBody,
        IsBodyHtml = true
      };
  message.To.Add(new MailAddress(toEmail));

                using var smtpClient = new SmtpClient(smtpHost, smtpPort)
       {
          Credentials = new NetworkCredential(senderEmail, senderPassword),
               EnableSsl = true
        };

                await smtpClient.SendMailAsync(message);
    _logger.LogInformation("Email sent successfully to {Email}", toEmail);
    return true;
  }
    catch (Exception ex)
   {
  _logger.LogError(ex, "Failed to send email to {Email}", toEmail);
    return false;
            }
        }

   public async Task<bool> SendPasswordResetEmailAsync(string toEmail, string resetUrl)
    {
            var subject = "Fresh Farm Market - Password Reset Request";
            var htmlBody = $@"
<!DOCTYPE html>
<html>
<head>
    <style>
   body {{ font-family: Arial, sans-serif; background-color: #f8f9fa; margin: 0; padding: 0; }}
   .container {{ max-width: 600px; margin: 30px auto; background: #ffffff; border-radius: 12px; overflow: hidden; box-shadow: 0 2px 10px rgba(0,0,0,0.1); }}
  .header {{ background-color: #198754; color: white; padding: 25px; text-align: center; }}
        .header h1 {{ margin: 0; font-size: 24px; }}
   .content {{ padding: 30px; color: #333; }}
        .content p {{ line-height: 1.6; margin-bottom: 15px; }}
        .btn {{ display: inline-block; background-color: #198754; color: white; text-decoration: none; padding: 14px 30px; border-radius: 6px; font-size: 16px; font-weight: bold; }}
   .btn:hover {{ background-color: #157347; }}
    .footer {{ background-color: #f1f1f1; padding: 15px; text-align: center; font-size: 12px; color: #888; }}
   .warning {{ background-color: #fff3cd; border: 1px solid #ffc107; border-radius: 6px; padding: 12px; margin-top: 20px; font-size: 13px; color: #856404; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
      <h1>&#127793; Fresh Farm Market</h1>
        </div>
        <div class='content'>
       <h2>Password Reset Request</h2>
 <p>Hello,</p>
     <p>We received a request to reset the password for your Fresh Farm Market account associated with <strong>{System.Web.HttpUtility.HtmlEncode(toEmail)}</strong>.</p>
            <p>Click the button below to reset your password:</p>
            <p style='text-align: center; margin: 25px 0;'>
          <a href='{System.Web.HttpUtility.HtmlAttributeEncode(resetUrl)}' class='btn'>Reset My Password</a>
            </p>
     <p>Or copy and paste this link into your browser:</p>
            <p style='word-break: break-all; background: #f8f9fa; padding: 10px; border-radius: 4px; font-size: 13px;'>
           {System.Web.HttpUtility.HtmlEncode(resetUrl)}
            </p>
            <div class='warning'>
             <strong>&#9888; Security Notice:</strong> This link will expire in <strong>1 hour</strong>. 
                If you did not request a password reset, please ignore this email. Your password will remain unchanged.
      </div>
   </div>
        <div class='footer'>
    <p>&copy; {DateTime.Now.Year} Fresh Farm Market. All rights reserved.</p>
    <p>This is an automated message. Please do not reply to this email.</p>
        </div>
    </div>
</body>
</html>";

            return await SendEmailAsync(toEmail, subject, htmlBody);
        }
    }
}

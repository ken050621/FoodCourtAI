using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;

namespace FoodCourt.WebAPI.Services
{
    public class EmailService : IEmailService
    {
        private readonly EmailSettings _settings;
        private readonly ILogger<EmailService> _logger;
        private readonly IWebHostEnvironment _environment;

        public EmailService(
            IOptions<EmailSettings> settings,
            ILogger<EmailService> logger,
            IWebHostEnvironment environment)
        {
            _settings = settings.Value;
            _logger = logger;
            _environment = environment;
        }

        public async Task SendPasswordResetEmailAsync(string toEmail, string username, string resetLink)
        {
            var subject = "Reset Your FoodCourt AI Password";
            var bodyHtml = BuildPasswordResetEmailHtml(username, resetLink);

            // Determine if we should send via real SMTP
            bool hasSmtpConfig = !string.IsNullOrWhiteSpace(_settings.SmtpHost) && !_settings.UseLocalFallback;

            if (hasSmtpConfig)
            {
                try
                {
                    using var message = new MailMessage
                    {
                        From = new MailAddress(_settings.SenderEmail, _settings.SenderName),
                        Subject = subject,
                        Body = bodyHtml,
                        IsBodyHtml = true
                    };
                    message.To.Add(new MailAddress(toEmail));

                    using var smtpClient = new SmtpClient(_settings.SmtpHost, _settings.SmtpPort)
                    {
                        EnableSsl = _settings.EnableSsl,
                        Credentials = new NetworkCredential(_settings.Username, _settings.Password)
                    };

                    await smtpClient.SendMailAsync(message);
                    _logger.LogInformation("Password reset email sent to {Email} via SMTP.", toEmail);
                    return;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to send email to {Email} via SMTP. Falling back to local storage.", toEmail);
                }
            }

            // Local fallback: Save HTML email file to App_Data/SentEmails/
            await SaveEmailLocallyAsync(toEmail, subject, bodyHtml);
        }

        private async Task SaveEmailLocallyAsync(string toEmail, string subject, string bodyHtml)
        {
            try
            {
                var directory = Path.Combine(_environment.ContentRootPath, "App_Data", "SentEmails");
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var safeEmail = string.Concat(toEmail.Split(Path.GetInvalidFileNameChars())).Replace("@", "_at_");
                var fileName = $"reset_{DateTime.UtcNow:yyyyMMdd_HHmmss}_{safeEmail}.html";
                var filePath = Path.Combine(directory, fileName);

                var previewContent = $@"<!--
Local Email Development Fallback
Recipient: {toEmail}
Subject: {subject}
Generated: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC
-->
{bodyHtml}";

                await File.WriteAllTextAsync(filePath, previewContent);
                _logger.LogInformation("Password reset email saved to local fallback: {FilePath}", filePath);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save password reset email to local fallback directory.");
            }
        }

        private static string BuildPasswordResetEmailHtml(string username, string resetLink)
        {
            var escapedUsername = WebUtility.HtmlEncode(username);
            var escapedLink = WebUtility.HtmlEncode(resetLink);

            return $@"<!DOCTYPE html>
<html lang=""en"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>Reset Your Password</title>
    <style>
        body {{
            font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif;
            background-color: #f4f5f7;
            margin: 0;
            padding: 24px;
            color: #333333;
        }}
        .email-container {{
            max-width: 540px;
            margin: 0 auto;
            background: #ffffff;
            border-radius: 12px;
            box-shadow: 0 4px 16px rgba(0,0,0,0.06);
            overflow: hidden;
            border: 1px solid #e5e7eb;
        }}
        .header {{
            background: linear-gradient(135deg, #f97316 0%, #ea580c 100%);
            padding: 28px 24px;
            text-align: center;
            color: #ffffff;
        }}
        .header h1 {{
            margin: 0;
            font-size: 22px;
            font-weight: 700;
            letter-spacing: -0.5px;
        }}
        .header p {{
            margin: 4px 0 0 0;
            font-size: 13px;
            opacity: 0.9;
        }}
        .content {{
            padding: 32px 28px;
            line-height: 1.6;
        }}
        .content h2 {{
            margin-top: 0;
            font-size: 18px;
            color: #1f2937;
        }}
        .btn-wrapper {{
            text-align: center;
            margin: 28px 0;
        }}
        .btn {{
            display: inline-block;
            background-color: #f97316;
            color: #ffffff !important;
            text-decoration: none;
            padding: 13px 28px;
            border-radius: 8px;
            font-weight: 600;
            font-size: 15px;
            box-shadow: 0 2px 4px rgba(249, 115, 22, 0.25);
        }}
        .link-text {{
            font-size: 12px;
            color: #6b7280;
            word-break: break-all;
            background-color: #f9fafb;
            padding: 10px 12px;
            border-radius: 6px;
            border: 1px solid #e5e7eb;
        }}
        .footer {{
            background-color: #f9fafb;
            padding: 18px 24px;
            text-align: center;
            font-size: 12px;
            color: #9ca3af;
            border-top: 1px solid #f3f4f6;
        }}
    </style>
</head>
<body>
    <div class=""email-container"">
        <div class=""header"">
            <h1>FoodCourt AI</h1>
            <p>Smart Dining & Campus Food Court Management</p>
        </div>
        <div class=""content"">
            <h2>Hello, {escapedUsername}!</h2>
            <p>We received a request to reset the password for your customer member account. Click the button below to choose a new password:</p>
            <div class=""btn-wrapper"">
                <a href=""{escapedLink}"" class=""btn"" target=""_blank"">Reset My Password</a>
            </div>
            <p style=""font-size: 13px; color: #4b5563;"">
                <strong>Note:</strong> This link is single-use and will expire in <strong>30 minutes</strong>.
            </p>
            <p style=""font-size: 13px; color: #4b5563;"">
                If the button above does not work, copy and paste this link into your browser:
            </p>
            <div class=""link-text"">
                <a href=""{escapedLink}"" style=""color: #f97316; text-decoration: none;"">{escapedLink}</a>
            </div>
            <p style=""margin-top: 24px; font-size: 12px; color: #9ca3af;"">
                If you did not request a password reset, you can safely ignore this email. Your current password remains secure.
            </p>
        </div>
        <div class=""footer"">
            &copy; {DateTime.UtcNow.Year} FoodCourt AI. All rights reserved.
        </div>
    </div>
</body>
</html>";
        }
    }
}

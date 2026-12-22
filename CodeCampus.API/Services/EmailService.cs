using System.Net;
using System.Net.Mail;

namespace CodeCampus.API.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration config;

        public EmailService(IConfiguration config)
        {
            this.config = config;
        }

        public async Task SendEmailAsync(string toEmail, string subject, string htmlBody)
        {
            string host = config["Smtp:Host"]
                ?? throw new InvalidOperationException("SMTP Host is not configured.");
            string username = config["Smtp:Username"]
                ?? throw new InvalidOperationException("SMTP Username is not configured.");
            string password = (config["Smtp:Password"] ?? string.Empty).Replace(" ", "");

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
                throw new InvalidOperationException("SMTP credentials (Username/Password) are not configured.");

            int port = int.TryParse(config["Smtp:Port"], out int parsedPort) ? parsedPort : 587;
            bool enableSsl = !bool.TryParse(config["Smtp:EnableSsl"], out bool parsedSsl) || parsedSsl;

            string fromEmail = string.IsNullOrWhiteSpace(config["Smtp:FromEmail"])
                ? username
                : config["Smtp:FromEmail"]!;
            string fromName = string.IsNullOrWhiteSpace(config["Smtp:FromName"])
                ? "CodeCampus"
                : config["Smtp:FromName"]!;

            using var client = new SmtpClient(host, port)
            {
                DeliveryMethod = SmtpDeliveryMethod.Network,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(username, password),
                EnableSsl = enableSsl
            };

            using var message = new MailMessage
            {
                From = new MailAddress(fromEmail, fromName),
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true
            };
            message.To.Add(toEmail);

            await client.SendMailAsync(message);
        }

        public Task SendVerificationCodeAsync(string toEmail, string fullName, string code)
        {
            string safeName = WebUtility.HtmlEncode(fullName);
            string safeCode = WebUtility.HtmlEncode(code);

            string html = $"""
                <div style="font-family: Arial, sans-serif; line-height: 1.6;">
                    <h2>تأكيد البريد الإلكتروني - CodeCampus</h2>
                    <p>مرحباً {safeName}،</p>
                    <p>استخدم الكود التالي لتأكيد حسابك (صالح لمدة 10 دقائق):</p>
                    <div style="font-size: 28px; font-weight: bold; letter-spacing: 6px; padding: 12px 0;">
                        {safeCode}
                    </div>
                    <p>إذا لم تقم بإنشاء هذا الحساب، تجاهل هذه الرسالة.</p>
                </div>
                """;

            return SendEmailAsync(toEmail, "CodeCampus - تأكيد البريد الإلكتروني", html);
        }

        public Task SendTwoFactorCodeAsync(string toEmail, string fullName, string code)
        {
            string safeName = WebUtility.HtmlEncode(fullName);
            string safeCode = WebUtility.HtmlEncode(code);

            string html = $"""
                <div style="font-family: Arial, sans-serif; line-height: 1.6;">
                    <h2>رمز التحقق الثنائي (2FA) - CodeCampus</h2>
                    <p>مرحباً {safeName}،</p>
                    <p>أدخل الرمز التالي لإتمام تسجيل الدخول (صالح لمدة 5 دقائق):</p>
                    <div style="font-size: 28px; font-weight: bold; letter-spacing: 6px; padding: 12px 0;">
                        {safeCode}
                    </div>
                    <p>إذا لم تحاول تسجيل الدخول، يُنصح بتغيير كلمة المرور فوراً.</p>
                </div>
                """;

            return SendEmailAsync(toEmail, "CodeCampus - رمز تسجيل الدخول (2FA)", html);
        }
        public Task SendPasswordResetCodeAsync(string toEmail, string fullName, string code)
        {
            string safeName = WebUtility.HtmlEncode(fullName);
            string safeCode = WebUtility.HtmlEncode(code);

            string html = $"""
        <div style="font-family: Arial, sans-serif; line-height: 1.6;">
            <h2>إعادة تعيين كلمة المرور - CodeCampus</h2>
            <p>مرحباً {safeName}،</p>
            <p>استخدم الرمز التالي لإعادة تعيين كلمة المرور (صالح لمدة 10 دقائق):</p>
            <div style="font-size: 28px; font-weight: bold; letter-spacing: 6px; padding: 12px 0;">
                {safeCode}
            </div>
            <p>إذا لم تطلب إعادة تعيين كلمة المرور، يمكنك تجاهل هذه الرسالة بأمان.</p>
        </div>
        """;

            return SendEmailAsync(toEmail, "CodeCampus - رمز إعادة تعيين كلمة المرور", html);
        }

        public Task SendPasswordChangedNotificationAsync(string toEmail, string fullName)
        {
            string safeName = WebUtility.HtmlEncode(fullName);

            string html = $"""
        <div style="font-family: Arial, sans-serif; line-height: 1.6;">
            <h2>تم تغيير كلمة المرور - CodeCampus</h2>
            <p>مرحباً {safeName}،</p>
            <p>نؤكد أنه تم تغيير كلمة مرور حسابك بنجاح بتاريخ {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC.</p>
            <p>إذا لم تقم بهذا التغيير، يرجى التواصل مع مسؤول النظام فوراً.</p>
        </div>
        """;

            return SendEmailAsync(toEmail, "CodeCampus - إشعار تغيير كلمة المرور", html);
        }
    }
}
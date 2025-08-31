using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using MimeKit;

namespace TripMate.Services
{
    public interface IEmailService
    {
        Task SendEmailAsync(string toEmail, string subject, string htmlBody);
    }

    public class EmailService : IEmailService
    {
        private readonly IConfiguration _cfg;
        private readonly IWebHostEnvironment _env;

        public EmailService(IConfiguration cfg, IWebHostEnvironment env)
        {
            _cfg = cfg;
            _env = env;
        }

        public async Task SendEmailAsync(string toEmail, string subject, string htmlBody)
        {
            var host = _cfg["Smtp:Host"];
            var port = int.TryParse(_cfg["Smtp:Port"], out var p) ? p : 587;
            var useSsl = bool.TryParse(_cfg["Smtp:UseSsl"], out var s) ? s : false;
            var fromEmail = _cfg["Smtp:FromEmail"] ?? "no-reply@tripmate.test";
            var fromName = _cfg["Smtp:FromName"] ?? "TripMate";
            var user = _cfg["Smtp:User"];
            var pass = _cfg["Smtp:Pass"];

            if (string.IsNullOrWhiteSpace(host))
            {
                if (_env.IsDevelopment())
                    Console.WriteLine("[EMAIL] Skipped: no SMTP host configured (Dev).");
                return;
            }

            var msg = new MimeMessage();
            msg.From.Add(new MailboxAddress(fromName, fromEmail));
            msg.To.Add(MailboxAddress.Parse(toEmail));
            msg.Subject = subject;
            msg.Body = new BodyBuilder { HtmlBody = htmlBody }.ToMessageBody();

            using var client = new SmtpClient();
            try
            {
                var socket = useSsl ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTlsWhenAvailable;
                await client.ConnectAsync(host, port, socket);

                if (!string.IsNullOrWhiteSpace(user))
                    await client.AuthenticateAsync(user, pass);

                await client.SendAsync(msg);
                await client.DisconnectAsync(true);
            }
            catch (Exception ex)
            {
                if (_env.IsDevelopment())
                {
                    Console.WriteLine($"[EMAIL DEV ERROR] {ex.Message}");
                    return;
                }
                throw;
            }
        }
    }
}

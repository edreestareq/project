using System;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using AspnetStarterApp.Application.Interfaces;

namespace AspnetStarterApp.Infrastructure.Services
{
    public class SmtpEmailService : IEmailService
    {
        private readonly IConfiguration _config;
        private readonly ILogger<SmtpEmailService> _logger;

        public SmtpEmailService(IConfiguration config, ILogger<SmtpEmailService> logger)
        {
            _config = config;
            _logger = logger;
        }

        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(_config["Smtp:SenderEmail"]) &&
            !string.IsNullOrWhiteSpace(_config["Smtp:Password"]);

        public async Task<bool> SendEmailAsync(string toEmail, string subject, string htmlBody)
        {
            if (!IsConfigured) return false;

            try
            {
                var host = _config["Smtp:Host"] ?? "smtp.gmail.com";
                var port = int.TryParse(_config["Smtp:Port"], out var p) ? p : 587;
                var enableSsl = !bool.TryParse(_config["Smtp:EnableSsl"], out var ssl) || ssl;
                var senderEmail = _config["Smtp:SenderEmail"]!;
                var senderName = _config["Smtp:SenderName"] ?? "KARAJAK AI";
                var password = _config["Smtp:Password"]!;

                using var client = new SmtpClient(host, port)
                {
                    EnableSsl = enableSsl,
                    Timeout = 10000,
                    Credentials = new NetworkCredential(senderEmail, password)
                };

                using var msg = new MailMessage
                {
                    From = new MailAddress(senderEmail, senderName),
                    Subject = subject,
                    Body = htmlBody,
                    IsBodyHtml = true
                };
                msg.To.Add(toEmail);

                await client.SendMailAsync(msg);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send SMTP email to {Email}", toEmail);
                return false;
            }
        }
    }
}

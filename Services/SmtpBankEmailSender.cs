using System.Net;
using System.Net.Mail;

namespace LonghornBank.Services
{
    public class SmtpBankEmailSender : IBankEmailSender
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<SmtpBankEmailSender> _logger;

        public SmtpBankEmailSender(IConfiguration configuration, ILogger<SmtpBankEmailSender> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SendAsync(string? recipient, string subject, string body)
        {
            IConfigurationSection settings = _configuration.GetSection("Email");
            string? host = settings["Host"];
            string? user = settings["Username"];
            string? password = settings["Password"];
            string? destination = settings["TestRecipient"];
            if (string.IsNullOrWhiteSpace(destination))
            {
                destination = recipient;
            }

            if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(user)
                || string.IsNullOrWhiteSpace(password)
                || !MailAddress.TryCreate(settings["FromAddress"], out MailAddress? from))
            {
                _logger.LogWarning("Email is not configured for {Subject}.", subject);
                return;
            }

            if (!MailAddress.TryCreate(destination, out MailAddress? to))
            {
                _logger.LogWarning("Email was skipped for {Subject} because the recipient address is invalid.", subject);
                return;
            }

            // Sending mail is independent of saving a banking transaction.
            // A mail server error must not make a saved transaction look like it failed.
            try
            {
                int port = settings.GetValue("Port", 587);
                using var message = new MailMessage(from, to) { Subject = "Team 02: " + subject, Body = body };
                using var client = new SmtpClient(host, port)
                {
                    EnableSsl = true,
                    Credentials = new NetworkCredential(user, password)
                };
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
                await client.SendMailAsync(message, timeout.Token);
            }
            catch (Exception ex) when (ex is SmtpException or OperationCanceledException
                or ArgumentException or InvalidOperationException)
            {
                _logger.LogWarning("Email delivery failed for {Subject} ({ErrorType}).", subject, ex.GetType().Name);
            }
        }
    }
}
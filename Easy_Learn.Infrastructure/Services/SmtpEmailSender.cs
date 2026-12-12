using MailKit;
using Microsoft.Extensions.Configuration;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace Easy_Learn.Infrastructure.Services
{
    /// <summary>
    /// SMTP transport built on MailKit. Every network operation is awaited and
    /// observes the caller's cancellation token, so the request thread is never blocked.
    /// </summary>
    public sealed class SmtpEmailSender : IEmailSender
    {
        private readonly IConfiguration _configuration;

        public SmtpEmailSender(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task SendAsync(string toEmail, string subject, string body, bool isHtml, CancellationToken cancellationToken = default)
        {
            using var emailMessage = new MimeMessage
            {
                Subject = subject,
                Body = new BodyBuilder
                {
                    HtmlBody = isHtml ? body : null,
                    TextBody = isHtml ? null : body
                }.ToMessageBody()
            };
            emailMessage.From.Add(MailboxAddress.Parse(_configuration["EmailSetting:Email_Complete"]!)); // with @gmail.com
            emailMessage.To.Add(MailboxAddress.Parse(toEmail));

            using var client = new SmtpClient();
            await client.ConnectAsync(
                _configuration["EmailSetting:Host"]!,
                int.Parse(_configuration["EmailSetting:Port"]!),
                SecureSocketOptions.Auto,
                cancellationToken);
            await client.AuthenticateAsync(
                _configuration["EmailSetting:Email"]!, // without @gmail.com
                _configuration["EmailSetting:Password"]!,
                cancellationToken);
            await client.SendAsync(emailMessage, cancellationToken);
            await client.DisconnectAsync(quit: true, cancellationToken);
        }
    }
}

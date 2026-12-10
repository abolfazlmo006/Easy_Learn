using Easy_Learn.UI.Contracts;

namespace Easy_Learn.UI.Services
{
    /// <summary>
    /// Application-level facade: decides the message content and delegates the
    /// actual delivery to <see cref="IEmailSender"/> without blocking the caller.
    /// </summary>
    public sealed class MessageSender : IMessageSender
    {
        private readonly IEmailSender _emailSender;

        public MessageSender(IEmailSender emailSender)
        {
            _emailSender = emailSender;
        }

        public async Task SendEmailAsync(string toEmail, string subject, string message, bool isMessageHtml = false, CancellationToken cancellationToken = default)
        {
            await _emailSender.SendAsync(toEmail, subject, message, isMessageHtml, cancellationToken);
        }
    }
}

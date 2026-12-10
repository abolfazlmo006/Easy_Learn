namespace Easy_Learn.Application.Contracts.Services
{
    public interface IMessageSender
    {
        Task SendEmailAsync(string toEmail, string subject, string message, bool isMessageHtml = false, CancellationToken cancellationToken = default);
    }
}

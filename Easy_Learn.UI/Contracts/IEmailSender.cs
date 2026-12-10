namespace Easy_Learn.UI.Contracts
{
    /// <summary>
    /// Low-level transport that delivers a single email. Kept separate from
    /// <see cref="IMessageSender"/> so the sending logic can be replaced in tests.
    /// </summary>
    public interface IEmailSender
    {
        Task SendAsync(string toEmail, string subject, string body, bool isHtml, CancellationToken cancellationToken = default);
    }
}

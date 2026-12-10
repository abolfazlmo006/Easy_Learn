using Easy_Learn.Application.Contracts.Services;
using Easy_learn.WebApi.Services;
using Easy_Learn.Infrastructure.Services;

namespace Easy_Learn.WebApi.Tests;

/// <summary>
/// The email facade must hand the message to the transport and await it,
/// instead of blocking the request thread on a synchronous SMTP send.
/// </summary>
public sealed class MessageSenderTests
{
    private sealed class RecordingEmailSender : IEmailSender
    {
        private readonly TaskCompletionSource _completion =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public string? ToEmail { get; private set; }
        public string? Subject { get; private set; }
        public string? Body { get; private set; }
        public bool IsHtml { get; private set; }
        public CancellationToken CancellationToken { get; private set; }
        public int Calls { get; private set; }

        public void Complete() => _completion.TrySetResult();

        public async Task SendAsync(string toEmail, string subject, string body, bool isHtml, CancellationToken cancellationToken = default)
        {
            Calls++;
            ToEmail = toEmail;
            Subject = subject;
            Body = body;
            IsHtml = isHtml;
            CancellationToken = cancellationToken;

            // Stays pending until the test releases it, so the caller's task
            // can only complete if it genuinely awaits this send.
            await _completion.Task;
        }
    }

    [Fact]
    public async Task SendEmailAsync_DoesNotBlockAndAwaitsTheSend()
    {
        var transport = new RecordingEmailSender();
        var sender = new MessageSender(transport);

        var send = sender.SendEmailAsync("user@example.com", "Welcome", "<b>hello</b>", isMessageHtml: true);

        // A blocking implementation (Send/.Result/.Wait) would not return here,
        // and one that fires-and-forgets would report completion too early.
        Assert.False(send.IsCompleted);
        Assert.Equal(1, transport.Calls);
        Assert.Equal("user@example.com", transport.ToEmail);
        Assert.Equal("Welcome", transport.Subject);
        Assert.Equal("<b>hello</b>", transport.Body);
        Assert.True(transport.IsHtml);

        transport.Complete();
        await send;
        Assert.True(send.IsCompletedSuccessfully);
    }

    [Fact]
    public async Task SendEmailAsync_ForwardsTheCancellationToken()
    {
        using var cts = new CancellationTokenSource();
        var transport = new RecordingEmailSender();
        var sender = new MessageSender(transport);

        var send = sender.SendEmailAsync("user@example.com", "Reset", "plain body", cancellationToken: cts.Token);

        Assert.Equal(cts.Token, transport.CancellationToken);
        Assert.False(transport.IsHtml);

        transport.Complete();
        await send;
    }
}

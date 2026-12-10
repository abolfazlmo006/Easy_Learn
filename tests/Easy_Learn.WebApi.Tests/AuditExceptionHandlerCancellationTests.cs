using Easy_learn.WebApi.Middleware;
using Easy_learn.WebApi.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;

namespace Easy_Learn.WebApi.Tests;

/// <summary>
/// A client disconnect surfaces as an <see cref="OperationCanceledException"/> with
/// <see cref="HttpContext.RequestAborted"/> already cancelled. That is not a server
/// fault: no ProblemDetails body, no error log and no audit row may be produced.
/// </summary>
public class AuditExceptionHandlerCancellationTests
{
    [Fact]
    public async Task OperationCanceled_WhenRequestAborted_IsHandledSilently()
    {
        using var aborted = new CancellationTokenSource();
        aborted.Cancel();

        var context = new DefaultHttpContext();
        context.RequestAborted = aborted.Token;
        context.Response.Body = new MemoryStream();

        var auditQueue = new Mock<IAuditQueue>();
        var logger = new Mock<ILogger<AuditExceptionHandler>>();
        var handler = new AuditExceptionHandler(auditQueue.Object, logger.Object);

        var handled = await handler.TryHandleAsync(
            context,
            new OperationCanceledException(aborted.Token),
            aborted.Token);

        handled.Should().BeTrue();
        context.Response.HasStarted.Should().BeFalse();
        context.Response.Body.Length.Should().Be(0);
        logger.Invocations.Should().BeEmpty();
        auditQueue.Verify(q => q.TryEnqueue(It.IsAny<AuditEntry>()), Times.Never);
    }
}

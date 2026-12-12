using Easy_learn.WebApi.Services;
using Easy_Learn.Infrastructure.Services;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Easy_Learn.WebApi.Tests;

/// <summary>
/// The audit write moved off the request path. This proves the background worker
/// still flushes everything that was queued when the host shuts down.
/// </summary>
public class AuditQueueWorkerTests
{
    [Fact]
    public async Task Worker_DrainsQueuedEntries_OnShutdown()
    {
        const int entries = 20;

        var audit = new Mock<IAuditService>();
        var services = new ServiceCollection();
        services.AddSingleton(audit.Object);
        services.AddSingleton<IAuditQueue, AuditQueue>();
        services.AddLogging();

        using var provider = services.BuildServiceProvider();
        var queue = provider.GetRequiredService<IAuditQueue>();

        using var worker = new AuditQueueWorker(
            queue,
            provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<AuditQueueWorker>.Instance);

        for (var i = 0; i < entries; i++)
        {
            queue.TryEnqueue(new AuditEntry("API", $"error {i}", "details", "user", "127.0.0.1"));
        }

        await worker.StartAsync(CancellationToken.None);
        await worker.StopAsync(CancellationToken.None);

        audit.Verify(a => a.LogErrorAsync(
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Exactly(entries));

        queue.Reader.Count.Should().Be(0);
    }
}

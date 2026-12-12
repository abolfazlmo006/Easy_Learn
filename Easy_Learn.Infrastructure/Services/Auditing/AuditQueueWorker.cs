using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Easy_Learn.Infrastructure.Services.Auditing
{
    /// <summary>
    /// Drains <see cref="IAuditQueue"/> and persists each entry through a fresh
    /// service scope. A failure (or a slow database) can therefore never mask the
    /// original exception that the request already answered.
    /// </summary>
    public sealed class AuditQueueWorker : BackgroundService
    {
        // Shutdown must not hang on an unreachable database.
        private static readonly TimeSpan DrainTimeout = TimeSpan.FromSeconds(5);

        private readonly IAuditQueue _queue;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<AuditQueueWorker> _logger;

        public AuditQueueWorker(
            IAuditQueue queue,
            IServiceScopeFactory scopeFactory,
            ILogger<AuditQueueWorker> logger)
        {
            _queue = queue;
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                while (await _queue.Reader.WaitToReadAsync(stoppingToken))
                {
                    while (_queue.Reader.TryRead(out var entry))
                    {
                        await PersistAsync(entry, stoppingToken);
                    }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // Host is stopping; the bounded drain runs from StopAsync.
            }
        }

        /// <summary>
        /// Flushes what is still queued on shutdown, within <see cref="DrainTimeout"/>.
        /// It lives here (not in <see cref="ExecuteAsync"/>) because the host may cancel
        /// a just-started worker before its ExecuteAsync ever runs.
        /// </summary>
        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            await base.StopAsync(cancellationToken);
            await DrainAsync();
        }

        private async Task DrainAsync()
        {
            using var timeout = new CancellationTokenSource(DrainTimeout);

            while (_queue.Reader.TryRead(out var entry))
            {
                if (timeout.IsCancellationRequested)
                {
                    _logger.LogWarning("Audit queue drain timed out; remaining entries were dropped");
                    return;
                }

                await PersistAsync(entry, timeout.Token);
            }
        }

        private async Task PersistAsync(AuditEntry entry, CancellationToken cancellationToken)
        {
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                var audit = scope.ServiceProvider.GetRequiredService<IAuditService>();
                await audit.LogErrorAsync(
                    entry.Source,
                    entry.Description,
                    entry.Details,
                    entry.UserName,
                    entry.IpAddress,
                    cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning("Audit persistence cancelled for {Description}", entry.Description);
            }
            catch (Exception ex)
            {
                // Losing one audit row must never take down the worker or the host.
                _logger.LogError(ex, "Failed to persist queued audit entry for {Description}", entry.Description);
            }
        }
    }
}

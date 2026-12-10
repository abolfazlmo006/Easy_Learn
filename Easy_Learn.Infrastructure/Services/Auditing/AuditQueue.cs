using System.Threading.Channels;

namespace Easy_Learn.Infrastructure.Services.Auditing
{
    /// <summary>
    /// One unhandled-exception audit record waiting to be persisted by
    /// <see cref="AuditQueueWorker"/>. Plain data only: it must not capture the
    /// HttpContext or any request-scoped service.
    /// </summary>
    public sealed record AuditEntry(
        string Source,
        string Description,
        string Details,
        string UserName,
        string IpAddress);

    /// <summary>
    /// Hands audit records from the request path to a background writer. Enqueueing
    /// is non-blocking and can never fail the request.
    /// </summary>
    public interface IAuditQueue
    {
        /// <summary>Non-blocking enqueue. Returns false when the queue is full.</summary>
        bool TryEnqueue(AuditEntry entry);

        ChannelReader<AuditEntry> Reader { get; }
    }

    /// <summary>
    /// Bounded in-memory queue. The bound keeps a broken database from exhausting
    /// memory: when it is full, entries are dropped (and logged) instead of slowing
    /// down or blocking the request that is already failing.
    /// </summary>
    public sealed class AuditQueue : IAuditQueue
    {
        private const int Capacity = 1024;

        private readonly Channel<AuditEntry> _channel = Channel.CreateBounded<AuditEntry>(
            new BoundedChannelOptions(Capacity)
            {
                // TryWrite never blocks; it returns false once the buffer is full.
                FullMode = BoundedChannelFullMode.Wait,
                SingleReader = true,
                SingleWriter = false
            });

        public ChannelReader<AuditEntry> Reader => _channel.Reader;

        public bool TryEnqueue(AuditEntry entry) => _channel.Writer.TryWrite(entry);
    }
}

using System.Threading.Channels;

namespace Easy_Learn.UI.Services.ErrorReporting;

/// <summary>
/// Bounded in-memory queue between the request path (many producers) and
/// <see cref="UiErrorReportWorker"/> (single consumer). Producers never block:
/// when the queue is full the report is dropped and the caller logs it.
/// </summary>
public sealed class UiErrorReportQueue
{
    public const int Capacity = 500;

    private readonly Channel<ErrorReport> _channel = Channel.CreateBounded<ErrorReport>(
        new BoundedChannelOptions(Capacity)
        {
            FullMode = BoundedChannelFullMode.DropWrite,
            SingleReader = true,
            SingleWriter = false
        });

    public ChannelReader<ErrorReport> Reader => _channel.Reader;

    /// <summary>Non-blocking enqueue. Returns <c>false</c> when the queue is full or completed.</summary>
    public bool TryEnqueue(ErrorReport report) => _channel.Writer.TryWrite(report);

    /// <summary>Signals the worker that no more reports will arrive, so it can drain and exit.</summary>
    public void Complete() => _channel.Writer.TryComplete();
}

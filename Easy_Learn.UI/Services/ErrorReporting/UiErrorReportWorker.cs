using System.Net.Http.Json;

namespace Easy_Learn.UI.Services.ErrorReporting;

/// <summary>
/// Drains <see cref="UiErrorReportQueue"/> and posts every report to the API audit
/// endpoint through the named <see cref="ClientName"/> client. Runs off the request
/// path, so a slow or unreachable API never delays a UI response.
/// </summary>
public sealed class UiErrorReportWorker : BackgroundService
{
    /// <summary>Name of the <see cref="IHttpClientFactory"/> client used for error reports.</summary>
    public const string ClientName = "error-reporting";

    public const string ReportPath = "/api/Audit/ReportUiError";

    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(5);

    private readonly UiErrorReportQueue _queue;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<UiErrorReportWorker> _logger;

    public UiErrorReportWorker(
        UiErrorReportQueue queue,
        IHttpClientFactory httpClientFactory,
        ILogger<UiErrorReportWorker> logger)
    {
        _queue = queue;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Deliberately not bound to stoppingToken: on shutdown StopAsync completes the
        // queue and the worker drains whatever is left instead of dropping it.
        await foreach (var report in _queue.Reader.ReadAllAsync(CancellationToken.None))
        {
            await PostAsync(report);
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _queue.Complete();
        // BackgroundService schedules ExecuteAsync on the thread pool, so an
        // immediate shutdown can cancel it before it ever drains the queue.
        // Wait for the completed queue to be consumed first; the stopping token
        // only cancels the drain after this wait, bounded by the caller's token.
        await _queue.Reader.Completion.WaitAsync(cancellationToken);
        await base.StopAsync(cancellationToken);
    }

    private async Task PostAsync(ErrorReport report)
    {
        using var timeout = new CancellationTokenSource(RequestTimeout);
        try
        {
            var client = _httpClientFactory.CreateClient(ClientName);
            using var response = await client.PostAsJsonAsync(ReportPath, report, timeout.Token);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "UI error report was rejected with {StatusCode}",
                    (int)response.StatusCode);
            }
        }
        catch (Exception ex)
        {
            // The error reporter must never turn into an error itself.
            _logger.LogWarning(ex, "Failed to deliver UI error report");
        }
    }
}

using Easy_Learn.UI.Services.ErrorReporting;
using Serilog;

namespace Easy_Learn.UI.Services
{
    /// <summary>
    /// Central reporter for caught errors - per the project's rule:
    /// every exception caught in try/catch must be recorded:
    /// 1) Serilog log file  2) admin panel (AuditLog with Error[UI])
    /// so errors are not lost even after being caught.
    /// </summary>
    public interface IUiErrorReporter
    {
        /// <summary>
        /// Record an error with its location - enqueues the API report and returns;
        /// the HTTP call happens on a background worker, never inline.
        /// </summary>
        /// <param name="ex">The caught exception</param>
        /// <param name="action">Where it happened, e.g. "delete comment"</param>
        /// <param name="extra">Extra info such as the record id</param>
        void Report(Exception ex, string action, string? extra = null);
    }

    public class UiErrorReporter : IUiErrorReporter
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly UiErrorReportQueue _queue;
        private readonly Serilog.ILogger _logger = Log.ForContext<UiErrorReporter>();

        public UiErrorReporter(IHttpContextAccessor httpContextAccessor, UiErrorReportQueue queue)
        {
            _httpContextAccessor = httpContextAccessor;
            _queue = queue;
        }

        public void Report(Exception ex, string action, string? extra = null)
        {
            if (ex == null) return;

            var context = HttpContext?.Request;
            var url = context != null
                ? $"{context.Scheme}://{context.Host}{context.Path}{context.QueryString}"
                : "-";

            // 1) Log file
            _logger.Error(ex, "Caught exception at {Action} {Url} {Extra}", action, url, extra ?? "-");

            // 2) Admin panel - handed to the background worker that posts it to the API
            var payload = new ErrorReport(
                url,
                $"[{action}] {ex.GetType().Name}: {ex.Message}" + (string.IsNullOrEmpty(extra) ? "" : $" | {extra}"),
                ex.StackTrace ?? "-");

            if (!_queue.TryEnqueue(payload))
            {
                _logger.Warning("Error report queue is full; dropped report for {Action}", action);
            }
        }

        private HttpContext HttpContext => _httpContextAccessor?.HttpContext;
    }
}

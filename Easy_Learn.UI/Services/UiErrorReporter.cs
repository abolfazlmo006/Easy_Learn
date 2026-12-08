using System.Net.Http.Json;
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
        /// Record an error with its location - fire-and-forget; never breaks the main flow.
        /// </summary>
        /// <param name="ex">The caught exception</param>
        /// <param name="action">Where it happened, e.g. "delete comment"</param>
        /// <param name="extra">Extra info such as the record id</param>
        void Report(Exception ex, string action, string extra = null);
    }

    public class UiErrorReporter : IUiErrorReporter
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly Serilog.ILogger _logger = Log.ForContext<UiErrorReporter>();

        // Like UiErrorReportingMiddleware - a static client that accepts any certificate (local deployment)
        private static readonly HttpClient _httpClient = new HttpClient(
            new HttpClientHandler
            {
                ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
            })
        {
            Timeout = TimeSpan.FromSeconds(5)
        };

        private readonly string _apiBase;

        public UiErrorReporter(IHttpContextAccessor httpContextAccessor, IConfiguration configuration)
        {
            _httpContextAccessor = httpContextAccessor;
            _apiBase = (configuration["BaseAddress"] ?? "https://localhost:7297").TrimEnd('/');
        }

        public void Report(Exception ex, string action, string extra = null)
        {
            if (ex == null) return;

            var context = HttpContext?.Request;
            var url = context != null
                ? $"{context.Scheme}://{context.Host}{context.Path}{context.QueryString}"
                : "-";

            // 1) Log file
            _logger.Error(ex, "Caught exception at {Action} {Url} {Extra}", action, url, extra ?? "-");

            // 2) Admin panel - fire-and-forget
            var payload = new
            {
                url,
                message = $"[{action}] {ex.GetType().Name}: {ex.Message}" + (string.IsNullOrEmpty(extra) ? "" : $" | {extra}"),
                stackTrace = ex.StackTrace ?? "-"
            };

            _ = Task.Run(async () =>
            {
                try
                {
                    await _httpClient.PostAsJsonAsync($"{_apiBase}/api/Audit/ReportUiError", payload);
                }
                catch { /* گزارشگرِ خطا نباید خودش خطا تولید کند */ }
            });
        }

        private HttpContext HttpContext => _httpContextAccessor?.HttpContext;
    }
}

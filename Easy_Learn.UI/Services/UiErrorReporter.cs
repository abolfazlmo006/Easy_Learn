using System.Net.Http.Json;
using Serilog;

namespace Easy_Learn.UI.Services
{
    /// <summary>
    /// گزارشگر مرکزی خطاهای catch شده — طبق فرمول پروژه:
    /// هر Exception که در try/catch گرفته می‌شود باید ثبت شود:
    /// ۱) فایل لاگ Serilog  ۲) پنل ادمین (AuditLog با Error[UI])
    /// تا خطاها حتی بعد از گرفته شدن، گم نشوند.
    /// </summary>
    public interface IUiErrorReporter
    {
        /// <summary>
        /// ثبت خطا با محل وقوع — fire-and-forget؛ هرگز روند اصلی را نمی‌شکند.
        /// </summary>
        /// <param name="ex">Exception گرفته‌شده</param>
        /// <param name="action">محل وقوع به فارسی، مثل «حذف کامنت»</param>
        /// <param name="extra">اطلاعات تکمیلی مثل شناسه رکورد</param>
        void Report(Exception ex, string action, string extra = null);
    }

    public class UiErrorReporter : IUiErrorReporter
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly Serilog.ILogger _logger = Log.ForContext<UiErrorReporter>();

        // مثل UiErrorReportingMiddleware — کلاینت استاتیک با accept هر certificate (دبیپلویمنت لوکال)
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

            // ۱) فایل لاگ
            _logger.Error(ex, "Caught exception at {Action} {Url} {Extra}", action, url, extra ?? "-");

            // ۲) پنل ادمین — fire-and-forget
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

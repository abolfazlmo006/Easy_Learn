using System.Net.Http.Json;
using System.Text.Json;

namespace Easy_Learn.UI.Middleware
{
    /// <summary>
    /// هر Exception دست‌نخورده در UI را به‌صورت AuditLog به API گزارش می‌کند
    /// (URL + پیام + StackTrace) و سپس صفحه‌ی خطای عمومی را نشان می‌دهد.
    /// </summary>
    public class UiErrorReportingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<UiErrorReportingMiddleware> _logger;
        private static readonly HttpClient _httpClient = new HttpClient(
            new HttpClientHandler
            {
                ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
            });

        public UiErrorReportingMiddleware(RequestDelegate next, ILogger<UiErrorReportingMiddleware> logger, IConfiguration configuration)
        {
            _next = next;
            _logger = logger;
            _apiBase = (configuration["BaseAddress"] ?? "https://localhost:7297").TrimEnd('/');
        }

        private readonly string _apiBase;

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                try
                {
                    var url = $"{context.Request.Scheme}://{context.Request.Host}{context.Request.Path}{context.Request.QueryString}";

                    var payload = new
                    {
                        url,
                        message = $"{ex.GetType().Name}: {ex.Message}",
                        stackTrace = ex.StackTrace ?? "-"
                    };

                    // fire-and-forget با timeout کوتاه — پاسخ کاربر نباید معطل لاگ شود
                    _ = Task.Run(async () =>
                    {
                        try
                        {
                            _httpClient.Timeout = TimeSpan.FromSeconds(5);
                            await _httpClient.PostAsJsonAsync($"{_apiBase}/api/Audit/ReportUiError", payload);
                        }
                        catch { /* خطای گزارش‌دهی خطا را نادیده بگیر */ }
                    });

                    _logger.LogError(ex, "Unhandled UI exception on {Path}", context.Request.Path);
                }
                catch { }

                // ریدایرکت به صفحه خطای عمومی
                context.Response.Redirect("/Home/Error");
            }
        }
    }
}

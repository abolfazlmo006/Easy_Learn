using Easy_Learn.UI.Services.Base;
using System.Net.Http.Json;
using System.Text.Json;

namespace Easy_Learn.UI.Middleware
{
    /// <summary>
    /// Reports every unhandled UI exception to the API as an AuditLog
    /// (URL + message + stack trace) and then shows the generic error page.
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
                // A 409 means someone else changed the data first: show the friendly retry
                // page instead of the generic error page (and do not report it as a bug).
                if (ex is ApiException { StatusCode: 409 })
                {
                    context.Response.Redirect("/Home/ConcurrencyConflict");
                    return;
                }

                try
                {
                    var url = $"{context.Request.Scheme}://{context.Request.Host}{context.Request.Path}{context.Request.QueryString}";

                    var payload = new
                    {
                        url,
                        message = $"{ex.GetType().Name}: {ex.Message}",
                        stackTrace = ex.StackTrace ?? "-"
                    };

                    // Fire-and-forget with a short timeout - the response must not wait for logging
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

                // Redirect to the generic error page
                context.Response.Redirect("/Home/Error");
            }
        }
    }
}

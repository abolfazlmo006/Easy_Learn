using Easy_learn.WebApi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.Text;

namespace Easy_learn.WebApi.Middleware
{
    /// <summary>
    /// Records every unhandled exception as an AuditLog with request details as
    /// a copyable curl command - so the admin can reproduce the error exactly.
    /// </summary>
    public class AuditExceptionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<AuditExceptionMiddleware> _logger;

        public AuditExceptionMiddleware(RequestDelegate next, ILogger<AuditExceptionMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context, IAuditService auditService)
        {
            try
            {
                await _next(context);
            }
            catch (DbUpdateConcurrencyException ex)
            {
                // A stale write is a client conflict, not a server fault: answer 409 with a
                // friendly message and keep it out of the AuditLog error stream.
                // Task 3.8 will move this into the consolidated ProblemDetails mapping.
                _logger.LogWarning(ex, "Concurrency conflict on {Method} {Path}", context.Request.Method, context.Request.Path);

                context.Response.StatusCode = StatusCodes.Status409Conflict;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync(
                    "{\"successFul\":false,\"message\":\"اطلاعات این بخش توسط کاربر دیگری تغییر کرده است؛ لطفاً صفحه را دوباره بارگذاری کرده و مجدداً تلاش کنید\",\"errors\":null}");
            }
            catch (Exception ex)
            {
                try
                {
                    var request = context.Request;

                    var url = $"{request.Scheme}://{request.Host}{request.Path}{request.QueryString}";

                    // Rebuild the request as curl
                    var sb = new StringBuilder();
                    sb.Append("curl -k -X ").Append(request.Method).Append(" '").Append(url).Append('\'');

                    foreach (var h in request.Headers)
                    {
                        // Do not log sensitive headers
                        if (h.Key.Equals("Authorization", StringComparison.OrdinalIgnoreCase) ||
                            h.Key.Equals("Cookie", StringComparison.OrdinalIgnoreCase))
                        {
                            sb.Append(" \\\n  -H '").Append(h.Key).Append(": <redacted>'");
                            continue;
                        }
                        sb.Append(" \\\n  -H '").Append(h.Key).Append(": ").Append(h.Value).Append('\'');
                    }

                    if (request.ContentLength > 0 || request.Method == "POST" || request.Method == "PUT")
                    {
                        request.EnableBuffering();
                        var body = await new StreamReader(request.Body, Encoding.UTF8,
                            detectEncodingFromByteOrderMarks: false, leaveOpen: true).ReadToEndAsync();
                        request.Body.Position = 0; // برای middleware های بعدی

                        if (!string.IsNullOrWhiteSpace(body))
                        {
                            var escaped = body.Replace("'", "'\\''");
                            sb.Append(" \\\n  -d '").Append(escaped).Append('\'');
                        }
                    }

                    var details =
                        "=== Request (curl) ===\n" + sb.ToString() +
                        "\n\n=== Exception ===\n" + ex.GetType().Name + ": " + ex.Message +
                        "\n\n=== StackTrace ===\n" + ex.StackTrace;

                    await auditService.LogErrorAsync(
                        source: "API",
                        description: $"{request.Method} {request.Path} → 500: {ex.Message}",
                        details: details,
                        userName: context.User?.Identity?.Name ?? "Anonymous",
                        ipAddress: context.Connection.RemoteIpAddress?.ToString());

                    _logger.LogError(ex, "Unhandled exception on {Method} {Path}", request.Method, request.Path);
                }
                catch
                {
                    // Logging must never break the error response
                }

                // RFC 9457 response. Task 3.8 will move this into an IExceptionHandler;
                // keep the audit write above so that migration only has to move it.
                if (!context.Response.HasStarted)
                {
                    var problem = new ProblemDetails
                    {
                        Status = StatusCodes.Status500InternalServerError,
                        Title = "خطای غیرمنتظره در سرور رخ داد",
                        Detail = "An unexpected error occurred while processing the request.",
                        Instance = context.Request.Path,
                        Type = "https://tools.ietf.org/html/rfc9110#section-15.6.1"
                    };
                    problem.Extensions["traceId"] = Activity.Current?.Id ?? context.TraceIdentifier;

                    context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                    await context.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json");
                }
            }
        }
    }
}

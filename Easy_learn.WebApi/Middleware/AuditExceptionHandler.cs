using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using Easy_Learn.Infrastructure.Services.Auditing;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Easy_learn.WebApi.Middleware
{
    /// <summary>
    /// Global exception handler: turns every unhandled exception into an RFC 9457
    /// ProblemDetails response and queues an audit record for background persistence.
    /// It is registered first in the pipeline (<see cref="IExceptionHandler"/>), so it
    /// sees failures from authentication, endpoints and everything in between.
    /// </summary>
    public sealed class AuditExceptionHandler : IExceptionHandler
    {
        private static readonly Regex JsonSecretPattern = new(
            @"(?<prefix>""[^""]*(?:password|passwd|pwd|secret|token|api[_-]?key|authorization)[^""]*""\s*:\s*)""(?:\\.|[^""\\])*""",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex PairSecretPattern = new(
            @"(?<prefix>\b(?:password|passwd|pwd|secret|token|api[_-]?key|access_token|refresh_token|authorization)\b\s*[=:]\s*)[^&;\s'""]+",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private readonly IAuditQueue _auditQueue;
        private readonly ILogger<AuditExceptionHandler> _logger;

        public AuditExceptionHandler(IAuditQueue auditQueue, ILogger<AuditExceptionHandler> logger)
        {
            _auditQueue = auditQueue;
            _logger = logger;
        }

        public async ValueTask<bool> TryHandleAsync(
            HttpContext context,
            Exception exception,
            CancellationToken cancellationToken)
        {
            // A started response cannot be rewritten; let the server abort the connection.
            if (context.Response.HasStarted)
            {
                return false;
            }

            // The client went away mid-request: there is nobody to receive a
            // ProblemDetails body, and this is not a server fault. Mark it handled
            // without logging an error or queueing an audit entry.
            if (exception is OperationCanceledException && context.RequestAborted.IsCancellationRequested)
            {
                return true;
            }

            if (context.RequestAborted.IsCancellationRequested)
            {
                return false;
            }

            var request = context.Request;

            if (exception is DbUpdateConcurrencyException)
            {
                // A stale write is a client conflict, not a server fault: 409 and no audit error.
                _logger.LogWarning("Concurrency conflict on {Method} {Path}", request.Method, request.Path);

                await WriteProblemAsync(
                    context,
                    StatusCodes.Status409Conflict,
                    title: "اطلاعات این بخش توسط کاربر دیگری تغییر کرده است",
                    detail: "اطلاعات این بخش توسط کاربر دیگری تغییر کرده است؛ لطفاً صفحه را دوباره بارگذاری کرده و مجدداً تلاش کنید",
                    type: "https://tools.ietf.org/html/rfc9110#section-15.5.10",
                    cancellationToken);

                return true;
            }

            // Technical log keeps the stack trace; the message is redacted so credentials
            // embedded in it never reach the sink.
            _logger.LogError(
                "Unhandled exception {ExceptionType} on {Method} {Path}: {Message}\n{StackTrace}",
                exception.GetType().FullName,
                request.Method,
                request.Path,
                RedactSensitive(exception.Message),
                exception.StackTrace);

            await QueueAuditEntryAsync(context, exception);

            await WriteProblemAsync(
                context,
                StatusCodes.Status500InternalServerError,
                title: "خطای غیرمنتظره در سرور رخ داد",
                detail: "An unexpected error occurred while processing the request.",
                type: "https://tools.ietf.org/html/rfc9110#section-15.6.1",
                cancellationToken);

            return true;
        }

        private async Task QueueAuditEntryAsync(HttpContext context, Exception exception)
        {
            var request = context.Request;

            var entry = new AuditEntry(
                Source: "API",
                // The exception type is enough for the admin table; the raw message may
                // hold secrets and is only kept (redacted) in Details.
                Description: $"{request.Method} {request.Path} → 500: {exception.GetType().Name}",
                Details: await BuildDetailsAsync(request, exception),
                UserName: context.User?.Identity?.Name ?? "Anonymous",
                IpAddress: context.Connection.RemoteIpAddress?.ToString() ?? "-");

            if (!_auditQueue.TryEnqueue(entry))
            {
                _logger.LogWarning(
                    "Audit queue is full; dropped the audit entry for {Method} {Path}",
                    request.Method,
                    request.Path);
            }
        }

        private static async Task<string> BuildDetailsAsync(HttpRequest request, Exception exception)
        {
            var url = $"{request.Scheme}://{request.Host}{request.Path}{request.QueryString}";

            var sb = new StringBuilder();
            sb.Append("curl -k -X ").Append(request.Method).Append(" '").Append(url).Append('\'');

            foreach (var header in request.Headers)
            {
                if (IsSensitiveHeader(header.Key))
                {
                    sb.Append(" \\\n  -H '").Append(header.Key).Append(": <redacted>'");
                    continue;
                }

                sb.Append(" \\\n  -H '").Append(header.Key).Append(": ").Append(header.Value).Append('\'');
            }

            var body = await ReadBodyAsync(request);
            if (!string.IsNullOrWhiteSpace(body))
            {
                var escaped = RedactSensitive(body).Replace("'", "'\\''");
                sb.Append(" \\\n  -d '").Append(escaped).Append('\'');
            }

            return "=== Request (curl) ===\n" + sb +
                   "\n\n=== Exception ===\n" + exception.GetType().Name + ": " + RedactSensitive(exception.Message) +
                   "\n\n=== StackTrace ===\n" + exception.StackTrace;
        }

        private static async Task<string> ReadBodyAsync(HttpRequest request)
        {
            try
            {
                if (request.ContentLength is not > 0 && request.Method is not ("POST" or "PUT" or "PATCH"))
                {
                    return string.Empty;
                }

                request.EnableBuffering();
                if (request.Body.CanSeek)
                {
                    request.Body.Position = 0;
                }

                using var reader = new StreamReader(
                    request.Body,
                    Encoding.UTF8,
                    detectEncodingFromByteOrderMarks: false,
                    leaveOpen: true);
                var body = await reader.ReadToEndAsync();

                if (request.Body.CanSeek)
                {
                    request.Body.Position = 0; // later middleware must still be able to read it
                }

                return body;
            }
            catch
            {
                // The request stream may already be disposed by the time the error surfaces.
                return string.Empty;
            }
        }

        private static bool IsSensitiveHeader(string name) =>
            name.Equals("Authorization", StringComparison.OrdinalIgnoreCase) ||
            name.Equals("Proxy-Authorization", StringComparison.OrdinalIgnoreCase) ||
            name.Equals("Cookie", StringComparison.OrdinalIgnoreCase) ||
            name.Equals("Set-Cookie", StringComparison.OrdinalIgnoreCase) ||
            name.Equals("X-Api-Key", StringComparison.OrdinalIgnoreCase);

        /// <summary>Masks credentials in JSON bodies and in <c>key=value</c> pairs.</summary>
        internal static string RedactSensitive(string? value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            var redacted = JsonSecretPattern.Replace(value, "${prefix}\"***\"");
            return PairSecretPattern.Replace(redacted, "${prefix}***");
        }

        private static async Task WriteProblemAsync(
            HttpContext context,
            int statusCode,
            string title,
            string detail,
            string type,
            CancellationToken cancellationToken)
        {
            var problem = new ProblemDetails
            {
                Status = statusCode,
                Title = title,
                Detail = detail,
                Instance = context.Request.Path,
                Type = type
            };
            problem.Extensions["traceId"] = Activity.Current?.Id ?? context.TraceIdentifier;

            context.Response.StatusCode = statusCode;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(
                problem,
                options: null,
                contentType: "application/problem+json",
                cancellationToken);
        }
    }
}

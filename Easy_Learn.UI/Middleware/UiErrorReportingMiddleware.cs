using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Auth;
using Easy_Learn.UI.Services.Base;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Easy_Learn.UI.Middleware
{
    /// <summary>
    /// Reports every unhandled UI exception (the reporter queues it for the API's
    /// AuditLog) and then shows the generic error page.
    /// </summary>
    public class UiErrorReportingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly IUiErrorReporter _errorReporter;

        public UiErrorReportingMiddleware(RequestDelegate next, IUiErrorReporter errorReporter)
        {
            _next = next;
            _errorReporter = errorReporter;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                // The API token could not be refreshed: the bearer handler already
                // cleared the session. Drop the cookie too, otherwise the login page
                // would bounce the still-"authenticated" user straight back home.
                if (ex is SessionExpiredException)
                {
                    await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                    context.Response.Redirect("/Authentication/Login");
                    return;
                }

                // A 409 means someone else changed the data first: show the friendly retry
                // page instead of the generic error page (and do not report it as a bug).
                if (ex is ApiException { StatusCode: 409 })
                {
                    context.Response.Redirect("/Home/ConcurrencyConflict");
                    return;
                }

                _errorReporter.Report(ex, "unhandled UI request");

                // Redirect to the generic error page
                context.Response.Redirect("/Home/Error");
            }
        }
    }
}

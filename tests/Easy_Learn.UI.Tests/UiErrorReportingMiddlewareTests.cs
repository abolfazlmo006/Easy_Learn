using System.Security.Claims;
using Easy_Learn.UI.Middleware;
using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Auth;
using Easy_Learn.UI.Services.Base;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace Easy_Learn.UI.Tests;

/// <summary>
/// The error middleware decides how a failed API call surfaces: a 401 for a still
/// cookie-authenticated user means the server-side session is gone, so it signs the
/// cookie out and asks for a fresh login; anything else keeps the generic error page.
/// </summary>
public sealed class UiErrorReportingMiddlewareTests
{
    private static (
        UiErrorReportingMiddleware Middleware,
        DefaultHttpContext Context,
        Mock<IAuthenticationService> Authentication,
        Mock<ITokenStore> TokenStore,
        Mock<IUiErrorReporter> Reporter) Create(
        Exception exception,
        bool authenticated,
        string path,
        string method = "GET")
    {
        var reporter = new Mock<IUiErrorReporter>();
        var tokenStore = new Mock<ITokenStore>();
        var authentication = new Mock<IAuthenticationService>();
        authentication
            .Setup(a => a.SignOutAsync(
                It.IsAny<HttpContext>(),
                It.IsAny<string?>(),
                It.IsAny<AuthenticationProperties?>()))
            .Returns(Task.CompletedTask);

        var services = new ServiceCollection()
            .AddSingleton(authentication.Object)
            .BuildServiceProvider();

        var context = new DefaultHttpContext { RequestServices = services };
        context.Request.Path = path;
        context.Request.Method = method;
        if (authenticated)
        {
            context.User = new ClaimsPrincipal(
                new ClaimsIdentity([new Claim(ClaimTypes.Name, "teacher")], "Test"));
        }

        var middleware = new UiErrorReportingMiddleware(
            _ => throw exception,
            reporter.Object);

        return (middleware, context, authentication, tokenStore, reporter);
    }

    private static ApiException Unauthorized() =>
        new("The HTTP status code of the response was not expected (401).", 401, null, null!, null);

    [Fact]
    public async Task Unauthorized_WithAuthenticatedUser_ClearsSessionAndRedirectsToLogin()
    {
        var (middleware, context, authentication, tokenStore, _) =
            Create(Unauthorized(), authenticated: true, "/User");

        await middleware.InvokeAsync(context, tokenStore.Object);

        tokenStore.Verify(s => s.Clear(), Times.Once);
        authentication.Verify(a => a.SignOutAsync(
            context,
            It.IsAny<string?>(),
            It.IsAny<AuthenticationProperties?>()), Times.Once);
        Assert.StartsWith("/Authentication/Login?returnUrl=", context.Response.Headers.Location.ToString());
        Assert.Contains("%2FUser", context.Response.Headers.Location.ToString());
    }

    [Fact]
    public async Task Unauthorized_OnAuthenticationEndpoint_FallsThroughToErrorPage()
    {
        var (middleware, context, authentication, tokenStore, reporter) =
            Create(Unauthorized(), authenticated: true, "/Authentication/Login", "POST");

        await middleware.InvokeAsync(context, tokenStore.Object);

        authentication.Verify(a => a.SignOutAsync(
            It.IsAny<HttpContext>(),
            It.IsAny<string?>(),
            It.IsAny<AuthenticationProperties?>()), Times.Never);
        reporter.Verify(r => r.Report(
            It.IsAny<Exception>(),
            It.IsAny<string>(),
            It.IsAny<string?>()), Times.Once);
        Assert.Equal("/Home/Error", context.Response.Headers.Location.ToString());
    }

    [Fact]
    public async Task Unauthorized_WhenNotAuthenticated_FallsThroughToErrorPage()
    {
        var (middleware, context, authentication, tokenStore, _) =
            Create(Unauthorized(), authenticated: false, "/User");

        await middleware.InvokeAsync(context, tokenStore.Object);

        authentication.Verify(a => a.SignOutAsync(
            It.IsAny<HttpContext>(),
            It.IsAny<string?>(),
            It.IsAny<AuthenticationProperties?>()), Times.Never);
        Assert.Equal("/Home/Error", context.Response.Headers.Location.ToString());
    }

    [Fact]
    public async Task SessionExpired_SignsOutAndRedirectsToLogin()
    {
        var (middleware, context, authentication, tokenStore, _) =
            Create(new SessionExpiredException(), authenticated: true, "/Teacher/Manage");

        await middleware.InvokeAsync(context, tokenStore.Object);

        authentication.Verify(a => a.SignOutAsync(
            context,
            It.IsAny<string?>(),
            It.IsAny<AuthenticationProperties?>()), Times.Once);
        Assert.Equal("/Authentication/Login", context.Response.Headers.Location.ToString());
    }
}

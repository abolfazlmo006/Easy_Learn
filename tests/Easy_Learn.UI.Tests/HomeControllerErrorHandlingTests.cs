using AutoMapper;
using Easy_Learn.UI.Controllers;
using Easy_Learn.UI.Models;
using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Easy_Learn.UI.Tests;

/// <summary>
/// HomeController.Details used to let the API exception escape to the global
/// middleware. It now guards the call itself: report the real error, then show the
/// error page instead of an unhandled exception.
/// </summary>
public sealed class HomeControllerErrorHandlingTests
{
    private static ApiException ApiError(int statusCode) =>
        new(
            "error",
            statusCode,
            null,
            new Dictionary<string, IEnumerable<string>>(),
            null);

    [Fact]
    public async Task Details_WhenApiFails_ReportsErrorAndShowsErrorPage()
    {
        var exception = ApiError(500);
        var client = new Mock<IClient>();
        client
            .Setup(c => c.CourseGETAsync(42, 1, 10, It.IsAny<CancellationToken>()))
            .ThrowsAsync(exception);
        var reporter = new Mock<IUiErrorReporter>();

        var controller = new HomeController(
            NullLogger<HomeController>.Instance,
            new Mock<IMapper>().Object,
            client.Object,
            reporter.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

        var result = await controller.Details(42);

        var view = Assert.IsType<ViewResult>(result.Result);
        Assert.Equal("Error", view.ViewName);
        Assert.IsType<ErrorViewModel>(view.Model);
        reporter.Verify(r => r.Report(exception, "جزئیات دوره", "id=42"), Times.Once);
    }
}

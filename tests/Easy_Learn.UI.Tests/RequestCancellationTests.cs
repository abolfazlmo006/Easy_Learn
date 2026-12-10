using AutoMapper;
using Easy_Learn.UI.Areas.Admin.Controllers;
using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;

namespace Easy_Learn.UI.Tests;

/// <summary>
/// MVC controllers must forward the request-aborted token to the generated API
/// client so an aborted browser request also cancels the outbound API call.
/// </summary>
public sealed class RequestCancellationTests
{
    [Fact]
    public async Task CategoryDelete_PropagatesRequestAbortedToken()
    {
        using var cts = new CancellationTokenSource();
        var client = new Mock<IClient>();
        client.Setup(c => c.CategoryDELETEAsync(7, cts.Token)).Returns(Task.CompletedTask);
        var mapper = new Mock<IMapper>();

        var httpContext = new DefaultHttpContext { RequestAborted = cts.Token };
        var controller = new CategoryController(client.Object, mapper.Object, Mock.Of<IUiErrorReporter>())
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext },
            TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>())
        };

        var result = await controller.Delete(7);

        client.Verify(c => c.CategoryDELETEAsync(7, cts.Token), Times.Once);
        Assert.IsType<RedirectToActionResult>(result);
    }
}

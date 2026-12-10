using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.Routing;
using Moq;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Easy_Learn.UI.Tests;

/// <summary>
/// Compiles and renders the real ResponseRegister view: the registration email
/// error must be displayed, and reading it must clear it from TempData.
/// </summary>
public sealed class ResponseRegisterViewTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public ResponseRegisterViewTests(WebApplicationFactory<Program> factory) => _factory = factory;

    [Fact]
    public async Task ResponseRegister_ShowsRegisterError_AndConsumesIt()
    {
        using var scope = _factory.Services.CreateScope();
        var viewEngine = scope.ServiceProvider.GetRequiredService<IRazorViewEngine>();
        var tempDataFactory = scope.ServiceProvider.GetRequiredService<ITempDataDictionaryFactory>();

        const string message = "ارسال ایمیل تایید با خطا مواجه شد";
        var httpContext = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        // No endpoint routing in a bare ActionContext: seed the UrlHelper cache the
        // view's anchor tag helper would otherwise create and fail on.
        httpContext.Items[typeof(IUrlHelper)] =
            Mock.Of<IUrlHelper>(u => u.Action(It.IsAny<UrlActionContext>()) == "/Authentication/Login");
        var tempData = tempDataFactory.GetTempData(httpContext);
        tempData["Error"] = message;

        var actionContext = new ActionContext(httpContext, new RouteData(), new ActionDescriptor());
        var viewResult = viewEngine.GetView(
            executingFilePath: null,
            viewPath: "~/Views/Authentication/ResponseRegister.cshtml",
            isMainPage: false);
        Assert.True(viewResult.Success, string.Join(", ", viewResult.SearchedLocations ?? Array.Empty<string>()));

        using var writer = new StringWriter();
        var viewContext = new ViewContext(
            actionContext,
            viewResult.View,
            new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary()),
            tempData,
            writer,
            new HtmlHelperOptions());

        await viewResult.View.RenderAsync(viewContext);

        var html = writer.ToString();
        Assert.Contains(message, html);
        Assert.Null(tempData["Error"]);
    }
}

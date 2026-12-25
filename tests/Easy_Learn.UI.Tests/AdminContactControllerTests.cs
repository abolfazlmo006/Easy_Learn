using System.Reflection;
using Easy_Learn.UI.Areas.Admin.Controllers;
using Easy_Learn.UI.Authorization;
using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;
using Easy_Learn.UI.ViewModels.AdminVM;
using Easy_Learn.UI.ViewModels.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;

namespace Easy_Learn.UI.Tests;

public sealed class AdminContactControllerTests
{
    private static ContactController CreateController(Mock<IClient> client, Mock<IUiErrorReporter>? reporter = null)
    {
        var httpContext = new DefaultHttpContext();
        return new ContactController(client.Object, (reporter ?? new Mock<IUiErrorReporter>()).Object)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext },
            TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>())
        };
    }

    [Fact]
    public void Controller_HasAreaAdminAndAdminOnlyAuthorizeAttribute()
    {
        var type = typeof(ContactController);
        var area = type.GetCustomAttribute<AreaAttribute>();
        Assert.NotNull(area);
        Assert.Equal("Admin", area!.RouteValue);

        var auth = type.GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(auth);
        Assert.Equal(PolicyNames.AdminOnly, auth!.Policy);

        foreach (var actionName in new[] { "Reply", "MarkStatus", "Delete" })
        {
            var method = type.GetMethod(actionName);
            Assert.NotNull(method);
            Assert.NotNull(method!.GetCustomAttribute<HttpPostAttribute>());
            Assert.NotNull(method.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>());
        }
    }

    [Fact]
    public async Task Index_PassesFiltersToClientAndHandlesErrorGracefully()
    {
        var client = new Mock<IClient>();
        client.Setup(c => c.AdminContactsAsync(2, 10, "Ali", "New", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedVM<AdminContactListVM>
            {
                Items = new List<AdminContactListVM> { new() { Id = 1, FullName = "Ali", Status = "New" } },
                Page = 2,
                PageSize = 10,
                TotalCount = 11
            });

        var controller = CreateController(client);
        var result = await controller.Index(page: 2, pageSize: 10, search: "Ali", status: "New");
        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<PagedViewModel<AdminContactListVM>>(view.Model);
        Assert.Equal(11, model.TotalCount);
        Assert.Single(model.Items);

        // Error path reports and returns empty page with ViewBag.Error
        var failing = new Mock<IClient>();
        failing.Setup(c => c.AdminContactsAsync(1, 10, null, null, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("down"));
        var reporter = new Mock<IUiErrorReporter>();
        var errController = CreateController(failing, reporter);
        var errView = Assert.IsType<ViewResult>(await errController.Index());
        Assert.NotNull(errController.ViewBag.Error);
        reporter.Verify(r => r.Report(It.IsAny<Exception>(), It.IsAny<string>(), It.IsAny<string>()), Times.Once);
        Assert.Empty(Assert.IsType<PagedViewModel<AdminContactListVM>>(errView.Model).Items);
    }

    [Fact]
    public async Task Details_WhenNotFound_SetsErrorTempDataAndRedirectsToIndex()
    {
        var client = new Mock<IClient>();
        client.Setup(c => c.AdminContactDetailAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((AdminContactDetailVM?)null);

        var controller = CreateController(client);
        var result = await controller.Details(99);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(ContactController.Index), redirect.ActionName);
        Assert.NotNull(controller.TempData["Error"]);
    }

    [Fact]
    public async Task Reply_EmptyReply_SetsErrorTempDataWithoutCallingApi()
    {
        var client = new Mock<IClient>();
        var controller = CreateController(client);

        var result = await controller.Reply(5, "   ");

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(ContactController.Details), redirect.ActionName);
        Assert.Equal(5, redirect.RouteValues!["id"]);
        Assert.NotNull(controller.TempData["Error"]);
        client.Verify(c => c.AdminReplyContactAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Reply_ValidReply_CallsApiAndSetsTempData()
    {
        var client = new Mock<IClient>();
        client.Setup(c => c.AdminReplyContactAsync(5, "پاسخ تست", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Response { SuccessFul = true, Message = "ارسال شد" });

        var controller = CreateController(client);
        var result = await controller.Reply(5, "پاسخ تست");

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(ContactController.Details), redirect.ActionName);
        Assert.Equal("ارسال شد", controller.TempData["Success"]);
    }

    [Fact]
    public async Task MarkStatus_And_Delete_CallApiAndRedirect()
    {
        var client = new Mock<IClient>();
        client.Setup(c => c.AdminUpdateContactStatusAsync(5, "New", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Response { SuccessFul = true, Message = "به‌روزرسانی شد" });
        client.Setup(c => c.AdminDeleteContactAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Response { SuccessFul = true, Message = "حذف شد" });

        var controller = CreateController(client);

        var statusRedirect = Assert.IsType<RedirectToActionResult>(await controller.MarkStatus(5, "New"));
        Assert.Equal(nameof(ContactController.Details), statusRedirect.ActionName);
        Assert.Equal("به‌روزرسانی شد", controller.TempData["Success"]);

        var deleteRedirect = Assert.IsType<RedirectToActionResult>(await controller.Delete(5));
        Assert.Equal(nameof(ContactController.Index), deleteRedirect.ActionName);
        Assert.Equal("حذف شد", controller.TempData["Success"]);
    }
}

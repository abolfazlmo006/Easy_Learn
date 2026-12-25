using System.Security.Claims;
using AutoMapper;
using Easy_Learn.UI.Controllers;
using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;
using Easy_Learn.UI.ViewModels.Common;
using Easy_Learn.UI.ViewModels.ContactVM;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Easy_Learn.UI.Tests;

public sealed class ContactControllerTests
{
    private static ApiException ApiError(int statusCode, string? response = null) =>
        new("error", statusCode, response, new Dictionary<string, IEnumerable<string>>(), null);

    private static HomeController CreateController(Mock<IClient> client, ClaimsPrincipal? user = null)
    {
        var httpContext = new DefaultHttpContext();
        if (user != null)
        {
            httpContext.User = user;
        }

        var urlHelper = new Mock<IUrlHelper>();
        urlHelper.Setup(u => u.Action(It.IsAny<UrlActionContext>())).Returns("/");

        return new HomeController(
            NullLogger<HomeController>.Instance,
            new Mock<IMapper>().Object,
            client.Object,
            new Mock<IUiErrorReporter>().Object)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext },
            Url = urlHelper.Object
        };
    }

    [Fact]
    public async Task Contact_Get_Anonymous_ReturnsEmptyModelWithoutCallingProfileApi()
    {
        var client = new Mock<IClient>();
        var controller = CreateController(client);

        var result = await controller.Contact(CancellationToken.None);

        var view = Assert.IsType<ViewResult>(result);
        var vm = Assert.IsType<ContactFormVM>(view.Model);
        Assert.Equal(string.Empty, vm.FullName);
        Assert.Equal(string.Empty, vm.Email);
        client.Verify(c => c.GetUserProfileFullAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Contact_Get_Authenticated_PrefillsFullNameAndEmailFromProfile_AndFallsBackToClaimOnError()
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "u1"),
            new Claim(ClaimTypes.Name, "ali"),
            new Claim(ClaimTypes.GivenName, "علی رضایی")
        };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "Cookie"));

        // Success case
        var client = new Mock<IClient>();
        client.Setup(c => c.GetUserProfileFullAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserProfileDetailDto
            {
                Full_Name = "علی رضایی",
                Email = "ali@example.com"
            });

        var okView = Assert.IsType<ViewResult>(await CreateController(client, principal).Contact(CancellationToken.None));
        var okVm = Assert.IsType<ContactFormVM>(okView.Model);
        Assert.Equal("علی رضایی", okVm.FullName);
        Assert.Equal("ali@example.com", okVm.Email);

        // Fallback case when profile API fails
        var failingClient = new Mock<IClient>();
        failingClient.Setup(c => c.GetUserProfileFullAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(ApiError(500));

        var fallbackView = Assert.IsType<ViewResult>(await CreateController(failingClient, principal).Contact(CancellationToken.None));
        var fallbackVm = Assert.IsType<ContactFormVM>(fallbackView.Model);
        Assert.Equal("علی رضایی", fallbackVm.FullName);
        Assert.Equal(string.Empty, fallbackVm.Email);
    }

    [Fact]
    public async Task Contact_Post_InvalidModelState_ReturnsViewWithoutCallingApi()
    {
        var client = new Mock<IClient>();
        var controller = CreateController(client);
        controller.ModelState.AddModelError("Email", "ایمیل معتبر نیست");

        var vm = new ContactFormVM { FullName = "Ali", Email = "bad" };
        var result = await controller.Contact(vm, CancellationToken.None);

        var view = Assert.IsType<ViewResult>(result);
        Assert.Same(vm, view.Model);
        client.Verify(c => c.SubmitContactAsync(It.IsAny<ContactSubmitRequestDto>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Contact_Post_ValidModel_CallsSubmitContactAsyncAndReturnsContactSuccessView()
    {
        var client = new Mock<IClient>();
        ContactSubmitRequestDto? captured = null;
        client.Setup(c => c.SubmitContactAsync(It.IsAny<ContactSubmitRequestDto>(), It.IsAny<CancellationToken>()))
            .Callback<ContactSubmitRequestDto, CancellationToken>((dto, _) => captured = dto)
            .ReturnsAsync(new Response { SuccessFul = true, Message = "ثبت شد", Data = "1" });

        var controller = CreateController(client);
        var vm = new ContactFormVM
        {
            FullName = "علی رضایی",
            Email = "ali@example.com",
            Phone = "09121234567",
            Subject = "سوال",
            Message = "سلام، این یک پیام آزمایشی است.",
            Website = ""
        };

        var result = await controller.Contact(vm, CancellationToken.None);

        var view = Assert.IsType<ViewResult>(result);
        Assert.Equal("ContactSuccess", view.ViewName);
        Assert.IsType<ResultMessageVM>(view.Model);
        Assert.NotNull(captured);
        Assert.Equal("علی رضایی", captured!.FullName);
        Assert.Equal("ali@example.com", captured.Email);
        Assert.Equal("09121234567", captured.Phone);
        Assert.Equal("", captured.Website);
    }

    [Fact]
    public async Task Contact_Post_WhenApiReturns429Or422_PreservesInputsAndAddsModelError()
    {
        var client = new Mock<IClient>();
        client.Setup(c => c.SubmitContactAsync(It.IsAny<ContactSubmitRequestDto>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(ApiError(429, """{"Message":"تعداد درخواست‌ها بیش از حد مجاز است."}"""));

        var controller = CreateController(client);
        var vm = new ContactFormVM
        {
            FullName = "سارا",
            Email = "sara@example.com",
            Subject = "تست",
            Message = "متن پیام برای تست محدودیت درخواست."
        };

        var result = await controller.Contact(vm, CancellationToken.None);

        var view = Assert.IsType<ViewResult>(result);
        var returned = Assert.IsType<ContactFormVM>(view.Model);
        Assert.Equal("سارا", returned.FullName);
        Assert.Equal("متن پیام برای تست محدودیت درخواست.", returned.Message);
        Assert.False(controller.ModelState.IsValid);
        Assert.Contains(
            controller.ModelState[string.Empty]!.Errors,
            e => e.ErrorMessage.Contains("تعداد درخواست"));
    }
}

using AutoMapper;
using Easy_Learn.UI.Contracts;
using Easy_Learn.UI.Controllers;
using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;
using Easy_Learn.UI.ViewModels.UserVM;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;

namespace Easy_Learn.UI.Tests;

/// <summary>
/// A failed confirmation email during registration must be visible on the
/// ResponseRegister page (and not leak to an unrelated page through TempData).
/// </summary>
public sealed class AuthenticationControllerErrorHandlingTests
{
    private const string ErrorMessage = "ثبت‌نام انجام شد اما ارسال ایمیل تایید با خطا مواجه شد";

    private static AuthenticationController CreateController(
        Mock<IClient> client,
        Mock<IMessageSender> messageSender,
        Mock<IUiErrorReporter> reporter,
        out DefaultHttpContext httpContext)
    {
        httpContext = new DefaultHttpContext();
        var url = new Mock<IUrlHelper>();
        url.Setup(u => u.Action(It.IsAny<UrlActionContext>())).Returns("https://ui.local/confirm");

        var mapper = new Mock<IMapper>();
        mapper.Setup(m => m.Map<RegisterDto>(It.IsAny<RegisterVM>())).Returns(new RegisterDto());

        var controller = new AuthenticationController(
            mapper.Object,
            client.Object,
            messageSender.Object,
            Mock.Of<ITokenStore>(),
            reporter.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext },
            TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>()),
            Url = url.Object
        };

        return controller;
    }

    [Fact]
    public async Task Register_WhenConfirmationEmailFails_SetsVisibleErrorAndReturnsResponseView()
    {
        var client = new Mock<IClient>();
        client
            .Setup(c => c.RegisterAsync(It.IsAny<RegisterDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Response { SuccessFul = true, Data = "confirm-token" });

        var messageSender = new Mock<IMessageSender>();
        messageSender
            .Setup(s => s.SendEmailAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<bool>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("smtp down"));

        var reporter = new Mock<IUiErrorReporter>();

        var controller = CreateController(client, messageSender, reporter, out _);

        var result = await controller.Register(new RegisterVM
        {
            Full_Name = "Ali Rezaei",
            UserName = "ali",
            Email = "ali@example.com",
            Password = "Secret#1",
            Confirm_Password = "Secret#1"
        });

        var view = Assert.IsType<ViewResult>(result);
        Assert.Equal("ResponseRegister", view.ViewName);
        Assert.Equal(ErrorMessage, controller.TempData["Error"]);
        reporter.Verify(
            r => r.Report(It.IsAny<InvalidOperationException>(), "ثبت‌نام — ارسال ایمیل تایید", "user=ali"),
            Times.Once);
    }
}

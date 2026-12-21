using AutoMapper;
using Easy_Learn.UI.Controllers;
using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;
using Easy_Learn.UI.Services.FileUpload;
using Easy_Learn.UI.ViewModels.UserVM;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;
using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace Easy_Learn.UI.Tests;

public sealed class UserPanelSecurityTests
{
    [Theory]
    [InlineData(typeof(QuestionsController), nameof(QuestionsController.Delete))]
    [InlineData(typeof(FavoriteController), nameof(FavoriteController.Remove))]
    [InlineData(typeof(CartController), nameof(CartController.Delete))]
    public void DestructiveActions_RequireHttpPost_And_ValidateAntiForgeryToken(Type controllerType, string actionName)
    {
        var method = controllerType.GetMethod(actionName, BindingFlags.Public | BindingFlags.Instance);
        Assert.NotNull(method);

        var hasHttpPost = method.GetCustomAttribute<HttpPostAttribute>() is not null;
        var hasValidateAntiForgery = method.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>() is not null;

        Assert.True(hasHttpPost, $"{controllerType.Name}.{actionName} must be decorated with [HttpPost].");
        Assert.True(hasValidateAntiForgery, $"{controllerType.Name}.{actionName} must be decorated with [ValidateAntiForgeryToken].");
    }

    [Fact]
    public async Task ChangePassword_InvalidModelState_ReturnsViewWithoutCallingApi()
    {
        var client = new Mock<IClient>();
        var mapper = new Mock<IMapper>();
        var errorReporter = new Mock<IUiErrorReporter>();
        var env = new Mock<IWebHostEnvironment>();
        env.SetupGet(e => e.WebRootPath).Returns(Path.GetTempPath());
        env.SetupGet(e => e.ContentRootPath).Returns(Path.GetTempPath());
        var fileUploadService = new FileUploadService(env.Object);

        var controller = new UserController(client.Object, mapper.Object, errorReporter.Object, fileUploadService, Mock.Of<INotificationBadgeService>())
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

        var vm = new ChangePasswordVM
        {
            CurrentPassword = "OldPassword1!",
            NewPassword = "NewPassword1!",
            ConfirmNewPassword = "DifferentPassword1!"
        };
        controller.ModelState.AddModelError(nameof(ChangePasswordVM.ConfirmNewPassword), "تکرار رمز عبور جدید با رمز عبور جدید مطابقت ندارد.");

        var result = await controller.ChangePassword(vm);

        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.Same(vm, viewResult.Model);
        client.Verify(
            c => c.ChangePasswordAsync(It.IsAny<ChangePasswordDto>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public void ChangePasswordVM_Validation_RejectsEmptyAndMismatchedPasswords()
    {
        var emptyVm = new ChangePasswordVM();
        var emptyResults = ValidateModel(emptyVm);
        Assert.Contains(emptyResults, r => r.MemberNames.Contains(nameof(ChangePasswordVM.CurrentPassword)));
        Assert.Contains(emptyResults, r => r.MemberNames.Contains(nameof(ChangePasswordVM.NewPassword)));
        Assert.Contains(emptyResults, r => r.MemberNames.Contains(nameof(ChangePasswordVM.ConfirmNewPassword)));

        var mismatchedVm = new ChangePasswordVM
        {
            CurrentPassword = "OldPassword1!",
            NewPassword = "NewPassword1!",
            ConfirmNewPassword = "OtherPassword1!"
        };
        var mismatchedResults = ValidateModel(mismatchedVm);
        Assert.Contains(mismatchedResults, r => r.MemberNames.Contains(nameof(ChangePasswordVM.ConfirmNewPassword)));

        var validVm = new ChangePasswordVM
        {
            CurrentPassword = "OldPassword1!",
            NewPassword = "NewPassword1!",
            ConfirmNewPassword = "NewPassword1!"
        };
        var validResults = ValidateModel(validVm);
        Assert.Empty(validResults);
    }

    [Fact]
    public async Task QuestionsDelete_WithLocalReturnUrl_RedirectsToReturnUrl()
    {
        var client = new Mock<IClient>();
        client.Setup(c => c.QuestionCourseDELETEAsync(42, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var urlHelper = new Mock<IUrlHelper>();
        urlHelper.Setup(u => u.IsLocalUrl("/User/Questions")).Returns(true);

        var httpContext = new DefaultHttpContext();
        var controller = new QuestionsController(new Mock<IMapper>().Object, client.Object, new Mock<IUiErrorReporter>().Object)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext },
            TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>()),
            Url = urlHelper.Object
        };

        var result = await controller.Delete(42, courseId: null, returnUrl: "/User/Questions");

        var redirect = Assert.IsType<RedirectResult>(result);
        Assert.Equal("/User/Questions", redirect.Url);
    }

    [Fact]
    public async Task QuestionsDelete_WithExternalReturnUrl_IgnoresExternalUrl()
    {
        var client = new Mock<IClient>();
        client.Setup(c => c.QuestionCourseDELETEAsync(42, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var urlHelper = new Mock<IUrlHelper>();
        urlHelper.Setup(u => u.IsLocalUrl("https://evil.example")).Returns(false);

        var httpContext = new DefaultHttpContext();
        var controller = new QuestionsController(new Mock<IMapper>().Object, client.Object, new Mock<IUiErrorReporter>().Object)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext },
            TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>()),
            Url = urlHelper.Object
        };

        var result = await controller.Delete(42, courseId: null, returnUrl: "https://evil.example");

        var redirect = Assert.IsType<RedirectResult>(result);
        Assert.Equal("/user", redirect.Url);
    }

    private static List<ValidationResult> ValidateModel(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }
}

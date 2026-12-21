using AutoMapper;
using Easy_Learn.UI.Controllers;
using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;
using Easy_Learn.UI.Services.FileUpload;
using Easy_Learn.UI.ViewModels.UserVM;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using System.Security.Claims;

namespace Easy_Learn.UI.Tests;

public sealed class UserProfileEditTests : IDisposable
{
    private readonly string _tempRoot;
    private readonly FileUploadService _fileUploadService;

    private static readonly byte[] ValidPngBytes =
    [
        0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A,
        0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52,
        0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x01,
        0x08, 0x06, 0x00, 0x00, 0x00, 0x1F, 0x15, 0xC4,
        0x89, 0x00, 0x00, 0x00, 0x0A, 0x49, 0x44, 0x41,
        0x54, 0x78, 0x9C, 0x63, 0x00, 0x01, 0x00, 0x00,
        0x05, 0x00, 0x01, 0x0D, 0x0A, 0x2D, 0xB4, 0x00,
        0x00, 0x00, 0x00, 0x49, 0x45, 0x4E, 0x44, 0xAE,
        0x42, 0x60, 0x82
    ];

    public UserProfileEditTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), "easylearn-edit-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempRoot);

        var env = new Mock<IWebHostEnvironment>();
        env.SetupGet(e => e.WebRootPath).Returns(_tempRoot);
        env.SetupGet(e => e.ContentRootPath).Returns(_tempRoot);

        _fileUploadService = new FileUploadService(env.Object);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempRoot))
            {
                Directory.Delete(_tempRoot, recursive: true);
            }
        }
        catch (IOException)
        {
        }
    }

    [Fact]
    public async Task Edit_Get_LoadsProfileIntoUpdateProfileVM()
    {
        var profile = new UserProfileDetailDto
        {
            Email = "student@example.com",
            Full_Name = "سارا احمدی",
            Age = 24,
            Avatar = "existing-avatar.png"
        };

        var client = new Mock<IClient>();
        client.Setup(c => c.GetUserProfileFullAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(profile);

        var controller = CreateController(client.Object, out _);

        var result = await controller.Edit();

        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<UpdateProfileVM>(viewResult.Model);
        Assert.Equal("student@example.com", model.Email);
        Assert.Equal("سارا احمدی", model.Full_Name);
        Assert.Equal(24, model.Age);
        Assert.Equal("existing-avatar.png", model.Avatar);
        client.Verify(c => c.GetUserProfileFullAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Edit_Post_ValidModel_CallsUpdateUserProfileAsync_AndRedirectsWithSuccessTempData()
    {
        UpdateProfileRequestDto? capturedDto = null;
        var client = new Mock<IClient>();
        client.Setup(c => c.GetUserProfileFullAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserProfileDetailDto
            {
                Email = "student@example.com",
                Full_Name = "نام قبلی",
                Age = 22,
                Avatar = "old-avatar.png"
            });
        client.Setup(c => c.UpdateUserProfileAsync(It.IsAny<UpdateProfileRequestDto>(), It.IsAny<CancellationToken>()))
            .Callback<UpdateProfileRequestDto, CancellationToken>((dto, _) => capturedDto = dto)
            .ReturnsAsync(new Response { SuccessFul = true, Message = "به‌روزرسانی انجام شد" });

        var controller = CreateController(client.Object, out var authService);
        var expectedProperties = new AuthenticationProperties
        {
            IsPersistent = true,
            ExpiresUtc = new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero)
        };
        authService.ExistingProperties = expectedProperties;

        var vm = new UpdateProfileVM
        {
            Full_Name = "نام جدید",
            Age = 25,
            Email = "student@example.com",
            Avatar = "old-avatar.png"
        };

        var result = await controller.Edit(vm);

        Assert.True(controller.ModelState.IsValid, string.Join(" | ", controller.ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));
        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(UserController.Index), redirect.ActionName);
        Assert.True(controller.TempData.ContainsKey("Success"));

        Assert.NotNull(capturedDto);
        Assert.Equal("نام جدید", capturedDto!.Full_Name);
        Assert.Equal(25, capturedDto.Age);
        Assert.Equal("old-avatar.png", capturedDto.Avatar);

        Assert.Equal(1, authService.SignInCount);
        Assert.NotNull(authService.LastPrincipal);
        Assert.Equal("نام جدید", authService.LastPrincipal!.FindFirstValue(ClaimTypes.GivenName));
        Assert.Equal("user-1", authService.LastPrincipal.FindFirstValue(ClaimTypes.NameIdentifier));
        Assert.Same(expectedProperties, authService.LastProperties);
    }

    [Fact]
    public async Task Edit_Post_WhenServerAvatarIsNull_IgnoresClientSubmittedHiddenAvatar()
    {
        UpdateProfileRequestDto? capturedDto = null;
        var client = new Mock<IClient>();
        client.Setup(c => c.GetUserProfileFullAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserProfileDetailDto
            {
                Email = "student@example.com",
                Full_Name = "سارا احمدی",
                Age = 24,
                Avatar = null
            });
        client.Setup(c => c.UpdateUserProfileAsync(It.IsAny<UpdateProfileRequestDto>(), It.IsAny<CancellationToken>()))
            .Callback<UpdateProfileRequestDto, CancellationToken>((dto, _) => capturedDto = dto)
            .ReturnsAsync(new Response { SuccessFul = true, Message = "ok" });

        var controller = CreateController(client.Object, out _);
        var vm = new UpdateProfileVM
        {
            Full_Name = "سارا احمدی",
            Age = 24,
            Email = "student@example.com",
            Avatar = "../tampered-avatar.png"
        };

        var result = await controller.Edit(vm);

        Assert.IsType<RedirectToActionResult>(result);
        Assert.NotNull(capturedDto);
        Assert.Null(capturedDto!.Avatar);
    }

    [Fact]
    public async Task Edit_Post_InvalidModel_ReturnsViewWithoutCallingApi()
    {
        var client = new Mock<IClient>();
        var controller = CreateController(client.Object, out _);
        controller.ModelState.AddModelError(nameof(UpdateProfileVM.Full_Name), "نام الزامی است");

        var vm = new UpdateProfileVM { Full_Name = "", Age = 20 };

        var result = await controller.Edit(vm);

        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.Same(vm, viewResult.Model);
        client.Verify(c => c.UpdateUserProfileAsync(It.IsAny<UpdateProfileRequestDto>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Edit_Post_ApiFailure_AddsModelError_AndReturnsView()
    {
        var client = new Mock<IClient>();
        client.Setup(c => c.GetUserProfileFullAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserProfileDetailDto
            {
                Email = "student@example.com",
                Full_Name = "سارا احمدی",
                Age = 24,
                Avatar = "existing.png"
            });
        client.Setup(c => c.UpdateUserProfileAsync(It.IsAny<UpdateProfileRequestDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Response { SuccessFul = false, Message = "خطا در ذخیره پروفایل" });

        var controller = CreateController(client.Object, out var authService);
        var vm = new UpdateProfileVM
        {
            Full_Name = "سارا کریمی",
            Age = 25,
            Email = "student@example.com",
            Avatar = "existing.png"
        };

        var result = await controller.Edit(vm);

        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.Same(vm, viewResult.Model);
        Assert.False(controller.ModelState.IsValid);
        Assert.Contains(
            controller.ModelState[string.Empty]!.Errors,
            e => e.ErrorMessage.Contains("خطا در ذخیره پروفایل"));
        Assert.Equal(0, authService.SignInCount);
    }

    [Fact]
    public async Task Edit_Post_ValidModelWithNewAvatar_SavesAvatar_DeletesOld_AndUpdatesClaim()
    {
        Directory.CreateDirectory(_fileUploadService.AvatarImageDirectory);
        var oldAvatarName = "old-profile-avatar.png";
        var oldAvatarPath = Path.Combine(_fileUploadService.AvatarImageDirectory, oldAvatarName);
        await File.WriteAllBytesAsync(oldAvatarPath, ValidPngBytes);

        UpdateProfileRequestDto? capturedDto = null;
        var client = new Mock<IClient>();
        client.Setup(c => c.GetUserProfileFullAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserProfileDetailDto
            {
                Email = "ali@example.com",
                Full_Name = "علی رضایی",
                Age = 28,
                Avatar = oldAvatarName
            });
        client.Setup(c => c.UpdateUserProfileAsync(It.IsAny<UpdateProfileRequestDto>(), It.IsAny<CancellationToken>()))
            .Callback<UpdateProfileRequestDto, CancellationToken>((dto, _) => capturedDto = dto)
            .ReturnsAsync(new Response { SuccessFul = true, Message = "ok" });

        var controller = CreateController(client.Object, out var authService);

        var vm = new UpdateProfileVM
        {
            Full_Name = "علی محمدی",
            Age = 29,
            AvatarFile = CreateFormFile("new.png", "image/png", ValidPngBytes)
        };

        var result = await controller.Edit(vm);

        Assert.True(controller.ModelState.IsValid, string.Join(" | ", controller.ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));
        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(UserController.Index), redirect.ActionName);
        Assert.NotNull(capturedDto);
        Assert.Equal("علی محمدی", capturedDto!.Full_Name);
        Assert.False(string.IsNullOrWhiteSpace(capturedDto.Avatar));
        Assert.NotEqual(oldAvatarName, capturedDto.Avatar);
        Assert.True(File.Exists(Path.Combine(_fileUploadService.AvatarImageDirectory, capturedDto.Avatar!)));
        Assert.False(File.Exists(oldAvatarPath));
        Assert.Equal("علی محمدی", authService.LastPrincipal?.FindFirstValue(ClaimTypes.GivenName));
    }

    [Fact]
    public async Task Edit_Post_ApiFailureWithNewAvatar_RollsBackNewAvatar_AndKeepsOldAvatar()
    {
        Directory.CreateDirectory(_fileUploadService.AvatarImageDirectory);
        var oldAvatarName = "keep-old.png";
        var oldAvatarPath = Path.Combine(_fileUploadService.AvatarImageDirectory, oldAvatarName);
        await File.WriteAllBytesAsync(oldAvatarPath, ValidPngBytes);

        var client = new Mock<IClient>();
        client.Setup(c => c.GetUserProfileFullAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserProfileDetailDto
            {
                Email = "maryam@example.com",
                Full_Name = "مریم",
                Age = 26,
                Avatar = oldAvatarName
            });
        client.Setup(c => c.UpdateUserProfileAsync(It.IsAny<UpdateProfileRequestDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Response { SuccessFul = false, Message = "خطای سرور" });

        var controller = CreateController(client.Object, out _);
        var vm = new UpdateProfileVM
        {
            Full_Name = "مریم کریمی",
            Age = 27,
            AvatarFile = CreateFormFile("new.png", "image/png", ValidPngBytes)
        };

        var result = await controller.Edit(vm);

        Assert.IsType<ViewResult>(result);
        Assert.True(File.Exists(oldAvatarPath));
        Assert.Single(Directory.GetFiles(_fileUploadService.AvatarImageDirectory));
    }

    [Fact]
    public async Task Edit_Post_InvalidAvatarFile_AddsModelError_WithoutCallingUpdateApi_OrWritingFile()
    {
        var client = new Mock<IClient>();
        var controller = CreateController(client.Object, out _);
        var vm = new UpdateProfileVM
        {
            Full_Name = "سارا احمدی",
            Age = 24,
            AvatarFile = CreateFormFile("../spoof.jpg", "image/jpeg", "fake jpeg content"u8.ToArray())
        };

        var result = await controller.Edit(vm);

        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.Same(vm, viewResult.Model);
        Assert.False(controller.ModelState.IsValid);
        client.Verify(c => c.UpdateUserProfileAsync(It.IsAny<UpdateProfileRequestDto>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.False(Directory.Exists(_fileUploadService.AvatarImageDirectory) && Directory.GetFiles(_fileUploadService.AvatarImageDirectory).Length > 0);
    }

    private UserController CreateController(IClient client, out FakeAuthenticationService authService)
    {
        authService = new FakeAuthenticationService();

        var services = new ServiceCollection();
        services.AddSingleton<IAuthenticationService>(authService);
        services.AddSingleton(Mock.Of<IUrlHelperFactory>());

        var httpContext = new DefaultHttpContext
        {
            RequestServices = services.BuildServiceProvider(),
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, "user-1"), new Claim(ClaimTypes.GivenName, "سارا احمدی")],
                CookieAuthenticationDefaults.AuthenticationScheme))
        };

        return new UserController(
            client,
            Mock.Of<IMapper>(),
            Mock.Of<IUiErrorReporter>(),
            _fileUploadService,
            Mock.Of<INotificationBadgeService>())
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext },
            TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>())
        };
    }

    private sealed class FakeAuthenticationService : IAuthenticationService
    {
        public int SignInCount { get; private set; }
        public ClaimsPrincipal? LastPrincipal { get; private set; }
        public AuthenticationProperties? ExistingProperties { get; set; }
        public AuthenticationProperties? LastProperties { get; private set; }

        public Task<AuthenticateResult> AuthenticateAsync(HttpContext context, string? scheme)
        {
            if (ExistingProperties == null)
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            var ticket = new AuthenticationTicket(context.User, ExistingProperties, scheme ?? CookieAuthenticationDefaults.AuthenticationScheme);
            return Task.FromResult(AuthenticateResult.Success(ticket));
        }

        public Task ChallengeAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) =>
            Task.CompletedTask;

        public Task ForbidAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) =>
            Task.CompletedTask;

        public Task SignInAsync(HttpContext context, string? scheme, ClaimsPrincipal principal, AuthenticationProperties? properties)
        {
            SignInCount++;
            LastPrincipal = principal;
            LastProperties = properties;
            return Task.CompletedTask;
        }

        public Task SignOutAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) =>
            Task.CompletedTask;
    }

    private static IFormFile CreateFormFile(string fileName, string contentType, byte[] content)
    {
        var stream = new MemoryStream(content);
        return new FormFile(stream, 0, content.Length, "AvatarFile", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType
        };
    }
}

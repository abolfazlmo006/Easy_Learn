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
using System.Security.Claims;

namespace Easy_Learn.UI.Tests;

public sealed class UserDashboardControllerTests : IDisposable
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

    public UserDashboardControllerTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), "easylearn-ud-tests-" + Guid.NewGuid().ToString("N"));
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
    public async Task Index_HandlesNullCollectionsGracefully_AndPopulatesProfileViewModel()
    {
        var dto = new UserProfileDetailDto
        {
            Email = "student@example.com",
            Full_Name = "سارا احمدی",
            Age = 24,
            Avatar = null,
            UnreadNotificationCount = 0,
            RecentNotifications = null,
            CourseCount = 0,
            CommentCount = 0,
            QuestionCount = 0,
            AnswerCount = 0,
            courses = null,
            questions = null,
            answers = null,
            comments = null
        };

        var client = new Mock<IClient>();
        client.Setup(c => c.GetUserProfileFullAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dto);

        var mapper = new Mock<IMapper>();
        mapper.Setup(m => m.Map<ProfileUserVM>(dto))
            .Returns(new ProfileUserVM
            {
                Email = dto.Email,
                Full_Name = dto.Full_Name,
                Age = dto.Age,
                Avatar = dto.Avatar,
                courses = dto.courses,
                questions = dto.questions,
                answers = dto.answers,
                comments = dto.comments,
                RecentNotifications = null
            });

        var controller = CreateController(client.Object, mapper.Object, Mock.Of<INotificationBadgeService>());

        var result = await controller.Index();

        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<ProfileUserVM>(viewResult.Model);
        Assert.Equal("student@example.com", model.Email);
        Assert.Equal("سارا احمدی", model.Full_Name);
        Assert.NotNull(model.courses);
        Assert.NotNull(model.questions);
        Assert.NotNull(model.answers);
        Assert.NotNull(model.comments);
        Assert.NotNull(model.RecentNotifications);
        Assert.Empty(model.courses);
        Assert.Empty(model.questions);
        Assert.Empty(model.answers);
        Assert.Empty(model.comments);
        Assert.Empty(model.RecentNotifications);
        client.Verify(c => c.GetUserProfileFullAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UploadAvatar_InvalidFile_SetsErrorTempData_AndDoesNotCallUpdateApi()
    {
        var client = new Mock<IClient>();
        var controller = CreateController(client.Object, Mock.Of<IMapper>(), Mock.Of<INotificationBadgeService>());

        var spoofedBytes = "not a real jpeg"u8.ToArray();
        var file = CreateFormFile("../evil.jpg", "image/jpeg", spoofedBytes);

        var result = await controller.UploadAvatar(file);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(UserController.Index), redirect.ActionName);
        Assert.True(controller.TempData.ContainsKey("Error"));
        client.Verify(c => c.UpdateUserProfileAsync(It.IsAny<UpdateProfileRequestDto>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.False(Directory.Exists(_fileUploadService.AvatarImageDirectory) && Directory.GetFiles(_fileUploadService.AvatarImageDirectory).Length > 0);
    }

    [Fact]
    public async Task UploadAvatar_ValidPng_SavesAvatar_CallsUpdateProfile_AndDeletesOldAvatar()
    {
        Directory.CreateDirectory(_fileUploadService.AvatarImageDirectory);
        var oldAvatarName = "old-avatar.png";
        var oldAvatarPath = Path.Combine(_fileUploadService.AvatarImageDirectory, oldAvatarName);
        await File.WriteAllBytesAsync(oldAvatarPath, ValidPngBytes);

        var currentProfile = new UserProfileDetailDto
        {
            Email = "ali@example.com",
            Full_Name = "علی رضایی",
            Age = 28,
            Avatar = oldAvatarName
        };

        UpdateProfileRequestDto? capturedUpdate = null;
        var client = new Mock<IClient>();
        client.Setup(c => c.GetUserProfileFullAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(currentProfile);
        client.Setup(c => c.UpdateUserProfileAsync(It.IsAny<UpdateProfileRequestDto>(), It.IsAny<CancellationToken>()))
            .Callback<UpdateProfileRequestDto, CancellationToken>((dto, _) => capturedUpdate = dto)
            .ReturnsAsync(new Response { SuccessFul = true, Message = "ok" });

        var controller = CreateController(client.Object, Mock.Of<IMapper>(), Mock.Of<INotificationBadgeService>());
        var file = CreateFormFile("avatar.png", "image/png", ValidPngBytes);

        var result = await controller.UploadAvatar(file);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(UserController.Index), redirect.ActionName);
        Assert.True(controller.TempData.ContainsKey("Success"));

        Assert.NotNull(capturedUpdate);
        Assert.Equal("علی رضایی", capturedUpdate!.Full_Name);
        Assert.Equal(28, capturedUpdate.Age);
        Assert.False(string.IsNullOrWhiteSpace(capturedUpdate.Avatar));
        Assert.NotEqual(oldAvatarName, capturedUpdate.Avatar);
        Assert.EndsWith(".png", capturedUpdate.Avatar);

        var newAvatarPath = Path.Combine(_fileUploadService.AvatarImageDirectory, capturedUpdate.Avatar!);
        Assert.True(File.Exists(newAvatarPath));
        Assert.False(File.Exists(oldAvatarPath));
    }

    [Fact]
    public async Task UploadAvatar_WhenUpdateProfileFails_DeletesNewlySavedAvatar_AndSetsErrorTempData()
    {
        Directory.CreateDirectory(_fileUploadService.AvatarImageDirectory);
        var oldAvatarName = "keep-me.png";
        var oldAvatarPath = Path.Combine(_fileUploadService.AvatarImageDirectory, oldAvatarName);
        await File.WriteAllBytesAsync(oldAvatarPath, ValidPngBytes);

        var client = new Mock<IClient>();
        client.Setup(c => c.GetUserProfileFullAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserProfileDetailDto
            {
                Full_Name = "مریم کریمی",
                Age = 26,
                Avatar = oldAvatarName
            });
        client.Setup(c => c.UpdateUserProfileAsync(It.IsAny<UpdateProfileRequestDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Response { SuccessFul = false, Message = "خطای سرور" });

        var controller = CreateController(client.Object, Mock.Of<IMapper>(), Mock.Of<INotificationBadgeService>());
        var file = CreateFormFile("new-avatar.png", "image/png", ValidPngBytes);

        var result = await controller.UploadAvatar(file);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(UserController.Index), redirect.ActionName);
        Assert.Equal("خطای سرور", controller.TempData["Error"]);
        Assert.True(File.Exists(oldAvatarPath));
        Assert.Single(Directory.GetFiles(_fileUploadService.AvatarImageDirectory));
    }

    [Fact]
    public async Task MarkNotificationRead_AjaxRequest_CallsApi_InvalidatesBadge_AndReturnsJson()
    {
        var client = new Mock<IClient>();
        client.Setup(c => c.MarkNotificationReadAsync(15, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var badgeService = new Mock<INotificationBadgeService>();
        var controller = CreateController(client.Object, Mock.Of<IMapper>(), badgeService.Object);
        controller.HttpContext.Request.Headers["X-Requested-With"] = "fetch";

        var result = await controller.MarkNotificationRead(15);

        Assert.IsType<JsonResult>(result);
        client.Verify(c => c.MarkNotificationReadAsync(15, It.IsAny<CancellationToken>()), Times.Once);
        badgeService.Verify(b => b.Invalidate(It.IsAny<ClaimsPrincipal>()), Times.Once);
    }

    private UserController CreateController(
        IClient client,
        IMapper mapper,
        INotificationBadgeService badgeService)
    {
        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, "user-1"), new Claim(ClaimTypes.GivenName, "سارا احمدی")],
                "TestAuth"))
        };

        return new UserController(client, mapper, Mock.Of<IUiErrorReporter>(), _fileUploadService, badgeService)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext },
            TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>())
        };
    }

    private static IFormFile CreateFormFile(string fileName, string contentType, byte[] content)
    {
        var stream = new MemoryStream(content);
        return new FormFile(stream, 0, content.Length, "avatarFile", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType
        };
    }
}

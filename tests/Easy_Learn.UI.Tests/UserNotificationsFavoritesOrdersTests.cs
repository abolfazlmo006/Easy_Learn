using System.Reflection;
using System.Security.Claims;
using AutoMapper;
using Easy_Learn.UI.Controllers;
using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;
using Easy_Learn.UI.Services.FileUpload;
using Easy_Learn.UI.ViewModels.CourseVM;
using Easy_Learn.UI.ViewModels.UserVM;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;

namespace Easy_Learn.UI.Tests;

public sealed class UserNotificationsFavoritesOrdersTests : IDisposable
{
    private readonly string _tempRoot;
    private readonly FileUploadService _fileUploadService;

    public UserNotificationsFavoritesOrdersTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), "easylearn-t10-tests-" + Guid.NewGuid().ToString("N"));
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
    public void Notifications_LegacyTypoRoute_RedirectsToNotifications()
    {
        var notificationsMethod = typeof(UserController).GetMethod(nameof(UserController.Notifications));
        Assert.NotNull(notificationsMethod);

        var primaryRoutes = notificationsMethod!
            .GetCustomAttributes<RouteAttribute>()
            .Select(r => r.Template)
            .ToList();
        Assert.Contains("Notifications", primaryRoutes);
        Assert.DoesNotContain("Noifications", primaryRoutes);

        var legacyMethod = typeof(UserController).GetMethod("LegacyNotificationsRedirect");
        Assert.NotNull(legacyMethod);

        var legacyRoutes = legacyMethod!
            .GetCustomAttributes<RouteAttribute>()
            .Select(r => r.Template)
            .ToList();
        Assert.Contains("Noifications", legacyRoutes);
        Assert.NotNull(legacyMethod.GetCustomAttribute<HttpGetAttribute>());

        var controller = CreateUserController(Mock.Of<IClient>(), Mock.Of<IMapper>(), Mock.Of<INotificationBadgeService>());
        var result = legacyMethod.Invoke(controller, null);

        var redirect = Assert.IsType<RedirectResult>(result);
        Assert.True(redirect.Permanent);
        Assert.Equal("/Notifications", redirect.Url);
    }

    [Fact]
    public async Task Notifications_UsesFullNotificationsEndpoint_AndOrdersNewestFirst()
    {
        var dtos = new List<UserNotificationItemDto>
        {
            new() { Id = 1, Title = "قدیمی", Message = "msg1", IsRead = true, DateTime = DateTimeOffset.UtcNow.AddDays(-2) },
            new() { Id = 3, Title = "جدید", Message = "msg3", IsRead = false, DateTime = DateTimeOffset.UtcNow },
            new() { Id = 2, Title = "میانی", Message = "msg2", IsRead = false, DateTime = DateTimeOffset.UtcNow.AddDays(-1) }
        };

        var client = new Mock<IClient>();
        client.Setup(c => c.GetUserNotificationsFullAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dtos);

        var mapper = new Mock<IMapper>();
        mapper.Setup(m => m.Map<List<GetNotificationVM>>(It.IsAny<object>()))
            .Returns((object src) => ((IEnumerable<UserNotificationItemDto>)src)
                .Select(d => new GetNotificationVM
                {
                    Id = d.Id,
                    Title = d.Title,
                    Message = d.Message,
                    DateTime = d.DateTime,
                    IsRead = d.IsRead
                }).ToList());

        var controller = CreateUserController(client.Object, mapper.Object, Mock.Of<INotificationBadgeService>());
        var result = await controller.Notifications();

        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<List<GetNotificationVM>>(viewResult.Model);
        Assert.Equal([3, 2, 1], model.Select(m => m.Id).ToArray());

        client.Verify(c => c.GetUserNotificationsFullAsync(It.IsAny<CancellationToken>()), Times.Once);
        client.Verify(c => c.GetByUser4Async(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task MarkNotificationRead_CallsClient_AndInvalidatesBadgeCache()
    {
        var client = new Mock<IClient>();
        client.Setup(c => c.MarkNotificationReadAsync(42, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var badgeService = new Mock<INotificationBadgeService>();
        var controller = CreateUserController(client.Object, Mock.Of<IMapper>(), badgeService.Object);

        var result = await controller.MarkNotificationRead(42);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(UserController.Notifications), redirect.ActionName);
        client.Verify(c => c.MarkNotificationReadAsync(42, It.IsAny<CancellationToken>()), Times.Once);
        badgeService.Verify(b => b.Invalidate(It.IsAny<ClaimsPrincipal>()), Times.Once);
    }

    [Fact]
    public async Task MarkAllNotificationsRead_And_DeleteNotification_CallClient_AndInvalidateBadgeCache()
    {
        var client = new Mock<IClient>();
        client.Setup(c => c.MarkAllNotificationsReadAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        client.Setup(c => c.DeleteNotificationAsync(7, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var badgeService = new Mock<INotificationBadgeService>();
        var controller = CreateUserController(client.Object, Mock.Of<IMapper>(), badgeService.Object);

        var markAllMethod = typeof(UserController).GetMethod("MarkAllNotificationsRead");
        Assert.NotNull(markAllMethod);
        Assert.NotNull(markAllMethod!.GetCustomAttribute<HttpPostAttribute>());
        Assert.NotNull(markAllMethod.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>());

        var deleteMethod = typeof(UserController).GetMethod("DeleteNotification");
        Assert.NotNull(deleteMethod);
        Assert.NotNull(deleteMethod!.GetCustomAttribute<HttpPostAttribute>());
        Assert.NotNull(deleteMethod.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>());

        var markAllResult = await (Task<IActionResult>)markAllMethod.Invoke(controller, null)!;
        var markAllRedirect = Assert.IsType<RedirectToActionResult>(markAllResult);
        Assert.Equal(nameof(UserController.Notifications), markAllRedirect.ActionName);

        controller.HttpContext.Request.Headers["X-Requested-With"] = "fetch";
        var deleteResult = await (Task<IActionResult>)deleteMethod.Invoke(controller, [7])!;
        Assert.IsType<JsonResult>(deleteResult);

        client.Verify(c => c.MarkAllNotificationsReadAsync(It.IsAny<CancellationToken>()), Times.Once);
        client.Verify(c => c.DeleteNotificationAsync(7, It.IsAny<CancellationToken>()), Times.Once);
        badgeService.Verify(b => b.Invalidate(It.IsAny<ClaimsPrincipal>()), Times.Exactly(2));
    }

    [Fact]
    public async Task FavoriteIndex_UsesSingleBatchCall_InsteadOfPerCourseGet()
    {
        var expectedCourses = new List<CourseListVM>
        {
            new() { Id = 10, Name = "دوره اول", ShortDescription = "توضیح ۱", Image = "a.jpg", Price = 100000, IsFree = false },
            new() { Id = 20, Name = "دوره دوم", ShortDescription = "توضیح ۲", Image = "b.jpg", Price = 0, IsFree = true }
        };

        var client = new Mock<IClient>();
        client.Setup(c => c.GetFavoriteCoursesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedCourses);

        var controller = new FavoriteController(client.Object, Mock.Of<IMapper>(), Mock.Of<IUiErrorReporter>())
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
            TempData = new TempDataDictionary(new DefaultHttpContext(), Mock.Of<ITempDataProvider>())
        };

        var result = await controller.Index();

        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<List<CourseListVM>>(viewResult.Model);
        Assert.Equal(2, model.Count);
        Assert.Equal([10, 20], model.Select(c => c.Id).ToArray());

        client.Verify(c => c.GetFavoriteCoursesAsync(It.IsAny<CancellationToken>()), Times.Once);
        client.Verify(c => c.GetByUser3Async(It.IsAny<CancellationToken>()), Times.Never);
        client.Verify(c => c.CourseGETAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private UserController CreateUserController(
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
}

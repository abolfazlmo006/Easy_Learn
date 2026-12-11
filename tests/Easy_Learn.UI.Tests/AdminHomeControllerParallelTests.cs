using AutoMapper;
using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;
using Easy_Learn.UI.ViewModels.AdminVM;
using Easy_Learn.UI.ViewModels.CourseVM;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using AdminHomeController = Easy_Learn.UI.Areas.Admin.Controllers.HomeController;

namespace Easy_Learn.UI.Tests;

// These tests drive real async continuations. Keep them out of the parallel
// pool so they cannot perturb timing-sensitive tests in other collections.
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class UiSerialCollection
{
    public const string Name = "UI serial";
}

/// <summary>
/// Admin dashboard Index used to await the stats call and then the courses call
/// one after the other. The calls are independent, so both must be in flight at
/// the same time, and a failure of one must not hide the other's result.
/// </summary>
[Collection(UiSerialCollection.Name)]
public sealed class AdminHomeControllerParallelTests
{
    private static (AdminHomeController Controller, Mock<IClient> Client, Mock<IUiErrorReporter> Reporter) CreateController()
    {
        var client = new Mock<IClient>();
        var mapper = new Mock<IMapper>();
        mapper
            .Setup(m => m.Map<List<CourseDetailVM>>(It.IsAny<object>()))
            .Returns(new List<CourseDetailVM>());
        var reporter = new Mock<IUiErrorReporter>();

        var controller = new AdminHomeController(client.Object, mapper.Object, reporter.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
        return (controller, client, reporter);
    }

    [Fact]
    public async Task Index_StartsDashboardAndCoursesBeforeEitherCompletes()
    {
        var dashboardStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var coursesStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var dashboardGate = new TaskCompletionSource<AdminDashboardVM>(TaskCreationOptions.RunContinuationsAsynchronously);
        var coursesGate = new TaskCompletionSource<ICollection<CourseDetailDto>>(TaskCreationOptions.RunContinuationsAsynchronously);

        var completed = 0;
        var dashboardCompletedWhenStarted = -1;
        var coursesCompletedWhenStarted = -1;

        var (controller, client, _) = CreateController();
        client
            .Setup(c => c.AdminDashboardAsync())
            .Returns(() =>
            {
                dashboardCompletedWhenStarted = Volatile.Read(ref completed);
                dashboardStarted.TrySetResult();
                return CompleteDashboardAsync();
            });
        client
            .Setup(c => c.GetByAdmin2Async(It.IsAny<CancellationToken>()))
            .Returns((CancellationToken _) =>
            {
                coursesCompletedWhenStarted = Volatile.Read(ref completed);
                coursesStarted.TrySetResult();
                return CompleteCoursesAsync();
            });

        var indexTask = controller.Index();

        // Fails (instead of hanging) if the calls are made one after the other.
        await Task.WhenAll(dashboardStarted.Task, coursesStarted.Task)
            .WaitAsync(TimeSpan.FromSeconds(5));

        // Sequential control: neither call may have finished when the other starts.
        Assert.Equal(0, dashboardCompletedWhenStarted);
        Assert.Equal(0, coursesCompletedWhenStarted);

        dashboardGate.SetResult(new AdminDashboardVM { UserCount = 7 });
        coursesGate.SetResult(new List<CourseDetailDto> { new() });

        var result = await indexTask.WaitAsync(TimeSpan.FromSeconds(5));

        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<AdminHomeVM>(view.Model);
        Assert.Equal(7, model.Dashboard.UserCount);
        Assert.NotNull(model.Courses);
        Assert.Null(controller.ViewBag.Error);
        Assert.Null(controller.ViewBag.CourseError);

        async Task<AdminDashboardVM> CompleteDashboardAsync()
        {
            var dashboard = await dashboardGate.Task;
            Interlocked.Increment(ref completed);
            return dashboard;
        }

        async Task<ICollection<CourseDetailDto>> CompleteCoursesAsync()
        {
            var courses = await coursesGate.Task;
            Interlocked.Increment(ref completed);
            return courses;
        }
    }

    [Fact]
    public async Task Index_WhenDashboardFails_StillShowsCoursesAndReportsDashboardError()
    {
        var exception = new InvalidOperationException("dashboard down");
        var (controller, client, reporter) = CreateController();
        client
            .Setup(c => c.AdminDashboardAsync())
            .ThrowsAsync(exception);
        client
            .Setup(c => c.GetByAdmin2Async(It.IsAny<CancellationToken>()))
            .Returns(() => Task.FromResult<ICollection<CourseDetailDto>>(new List<CourseDetailDto> { new() }));

        var result = await controller.Index();

        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<AdminHomeVM>(view.Model);
        Assert.NotNull(model.Courses);
        Assert.Equal("دریافت آمار داشبورد از سرور با خطا مواجه شد", controller.ViewBag.Error);
        Assert.Null(controller.ViewBag.CourseError);
        reporter.Verify(
            r => r.Report(exception, "داشبورد مدیر — دریافت آمار", null),
            Times.Once);
    }

    [Fact]
    public async Task Index_WhenCoursesFail_StillShowsDashboardAndReportsCoursesError()
    {
        var exception = new InvalidOperationException("courses down");
        var (controller, client, reporter) = CreateController();
        client
            .Setup(c => c.AdminDashboardAsync())
            .Returns(() => Task.FromResult(new AdminDashboardVM { UserCount = 3 }));
        client
            .Setup(c => c.GetByAdmin2Async(It.IsAny<CancellationToken>()))
            .ThrowsAsync(exception);

        var result = await controller.Index();

        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<AdminHomeVM>(view.Model);
        Assert.Equal(3, model.Dashboard.UserCount);
        Assert.NotNull(model.Courses);
        Assert.Equal("دریافت لیست دوره‌ها از سرور با خطا مواجه شد", controller.ViewBag.CourseError);
        Assert.Null(controller.ViewBag.Error);
        reporter.Verify(
            r => r.Report(exception, "داشبورد مدیر — دریافت دوره‌ها", null),
            Times.Once);
    }
}

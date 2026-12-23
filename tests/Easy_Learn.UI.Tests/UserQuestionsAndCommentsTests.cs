using AutoMapper;
using Easy_Learn.UI.Controllers;
using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;
using Easy_Learn.UI.Services.FileUpload;
using Easy_Learn.UI.ViewModels.AnswerQuestionVM;
using Easy_Learn.UI.ViewModels.QuestionVM;
using Easy_Learn.UI.ViewModels.UserVM;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Easy_Learn.UI.Tests;

public sealed class UserQuestionsAndCommentsTests
{
    [Fact]
    public async Task Questions_FetchesQuestionsAndAnswersInParallel_AndHandlesNullGracefully()
    {
        var questionsStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var answersStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var client = new Mock<IClient>();
        client.Setup(c => c.GetForUser2Async(It.IsAny<CancellationToken>()))
            .Returns(async () =>
            {
                questionsStarted.TrySetResult();
                await Task.WhenAny(answersStarted.Task, Task.Delay(TimeSpan.FromSeconds(2)));
                await release.Task;
                return (ICollection<GetQuestionCourseListDto>?)null!;
            });

        client.Setup(c => c.GetForUserAsync(It.IsAny<CancellationToken>()))
            .Returns(async () =>
            {
                answersStarted.TrySetResult();
                await Task.WhenAny(questionsStarted.Task, Task.Delay(TimeSpan.FromSeconds(2)));
                await release.Task;
                return (ICollection<GetAnswerQuestionListDto>?)null!;
            });

        var mapper = new Mock<IMapper>();
        mapper.Setup(m => m.Map<List<GetQuestionCourseListVM>>(It.IsAny<object>()))
            .Returns((List<GetQuestionCourseListVM>)null!);
        mapper.Setup(m => m.Map<List<GetAnswerQuestionListVM>>(It.IsAny<object>()))
            .Returns((List<GetAnswerQuestionListVM>)null!);

        var controller = CreateController(client.Object, mapper.Object);

        var actionTask = controller.Questions();
        await Task.WhenAll(
            questionsStarted.Task,
            answersStarted.Task)
            .WaitAsync(TimeSpan.FromSeconds(3));

        release.TrySetResult();

        var result = await actionTask;
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<Answers_QuestionsVM>(viewResult.Model);
        Assert.NotNull(model.GetQuestions);
        Assert.NotNull(model.GetAnswers);
        Assert.Empty(model.GetQuestions);
        Assert.Empty(model.GetAnswers);
    }

    [Fact]
    public void Comments_View_ReferencesUppercaseCssPath_AndLoadsUserCommentsScript()
    {
        var repoRoot = FindRepoRoot();
        var viewPath = Path.Combine(repoRoot, "Easy_Learn.UI", "Views", "User", "Comments.cshtml");
        var content = File.ReadAllText(viewPath);

        Assert.Contains("~/CSS/comments.css", content, StringComparison.Ordinal);
        Assert.DoesNotContain("~/css/comments.css", content, StringComparison.Ordinal);
        Assert.Contains("user-comments.js", content, StringComparison.Ordinal);
        Assert.Contains("asp-controller=\"Home\" asp-action=\"Details\" asp-route-id=\"@comment.CourseId\"", content, StringComparison.Ordinal);
        Assert.Contains("AntiForgeryToken", content, StringComparison.Ordinal);
    }

    [Fact]
    public void Questions_View_HasRealAriaTabs_NullSafeCounts_JalaliDates_AndPostDeleteReturnUrl()
    {
        var repoRoot = FindRepoRoot();
        var viewPath = Path.Combine(repoRoot, "Easy_Learn.UI", "Views", "User", "Questions.cshtml");
        var content = File.ReadAllText(viewPath);

        Assert.Contains("role=\"tablist\"", content, StringComparison.Ordinal);
        Assert.Contains("role=\"tab\"", content, StringComparison.Ordinal);
        Assert.Contains("aria-selected=", content, StringComparison.Ordinal);
        Assert.Contains("aria-controls=", content, StringComparison.Ordinal);
        Assert.Contains("questions-panel", content, StringComparison.Ordinal);
        Assert.Contains("answers-panel", content, StringComparison.Ordinal);
        Assert.Contains("Model?.GetQuestions", content, StringComparison.Ordinal);
        Assert.Contains("Model?.GetAnswers", content, StringComparison.Ordinal);
        Assert.Contains("PersianDateHelper.ToJalaliDate", content, StringComparison.Ordinal);
        Assert.Contains("/Question/@item.QuestionCourseId", content, StringComparison.Ordinal);
        Assert.Contains("asp-route-returnUrl=\"/User/Questions\"", content, StringComparison.Ordinal);
    }

    private static UserController CreateController(IClient client, IMapper mapper)
    {
        var env = new Mock<IWebHostEnvironment>();
        env.SetupGet(e => e.WebRootPath).Returns(Path.GetTempPath());
        env.SetupGet(e => e.ContentRootPath).Returns(Path.GetTempPath());
        var fileUploadService = new FileUploadService(env.Object);

        return new UserController(
            client,
            mapper,
            Mock.Of<IUiErrorReporter>(),
            fileUploadService,
            Mock.Of<INotificationBadgeService>())
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Easy_Learn.sln")) ||
                Directory.Exists(Path.Combine(dir.FullName, "Easy_Learn.UI")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate repository root.");
    }
}

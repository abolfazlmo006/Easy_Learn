using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Easy_Learn.Application.Contracts;
using Easy_Learn.Application.Contracts.Repositories;
using Easy_Learn.Application.DTOs.QuestionCourseDto;
using Easy_Learn.Application.DTOs.VideoDto;
using Easy_Learn.Domain.Entities;
using Easy_Learn.Domain.Enums;
using Easy_learn.WebApi.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace Easy_Learn.WebApi.Tests;

/// <summary>
/// Resource ownership for the mutating video/question endpoints: a teacher only
/// touches their own course, admins bypass the check, missing resources are 404.
/// </summary>
public class VideoQuestionOwnershipTests : IClassFixture<EasyLearnApiFactory>
{
    private readonly EasyLearnApiFactory _factory;

    public VideoQuestionOwnershipTests(EasyLearnApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Teacher_CanAddVideoToOwnCourse()
    {
        var videos = new Mock<IVideoRepository>();
        videos.Setup(v => v.Add(It.IsAny<VideoEntity>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new VideoEntity());
        var client = CreateClient(NewUser("teacher1"), [RoleNames.Teacher], UnitOfWork(1, videos));

        var response = await client.PostAsJsonAsync("/api/Video/7", ValidVideo());

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        videos.Verify(v => v.Add(It.IsAny<VideoEntity>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Teacher_CannotAddVideoToAnotherTeachersCourse()
    {
        var videos = new Mock<IVideoRepository>();
        var client = CreateClient(NewUser("teacher1"), [RoleNames.Teacher], UnitOfWork(2, videos));

        var response = await client.PostAsJsonAsync("/api/Video/7", ValidVideo());

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        videos.Verify(v => v.Add(It.IsAny<VideoEntity>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Admin_CanAddVideoToAnyCourse()
    {
        var videos = new Mock<IVideoRepository>();
        videos.Setup(v => v.Add(It.IsAny<VideoEntity>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new VideoEntity());
        var client = CreateClient(NewUser("admin"), [RoleNames.Admin], UnitOfWork(2, videos));

        var response = await client.PostAsJsonAsync("/api/Video/7", ValidVideo());

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        videos.Verify(v => v.Add(It.IsAny<VideoEntity>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AddVideo_WhenCourseIsMissing_Returns404()
    {
        var client = CreateClient(NewUser("teacher1"), [RoleNames.Teacher], UnitOfWork(1, courseExists: false));

        var response = await client.PostAsJsonAsync("/api/Video/7", ValidVideo());

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Teacher_CanUpdateOwnVideo()
    {
        var videos = new Mock<IVideoRepository>();
        var client = CreateClient(NewUser("teacher1"), [RoleNames.Teacher], UnitOfWork(1, videos));

        var response = await client.PutAsJsonAsync("/api/Video/5", ValidVideo());

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        videos.Verify(v => v.Update(It.IsAny<VideoEntity>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Teacher_CannotUpdateAnotherTeachersVideo()
    {
        var videos = new Mock<IVideoRepository>();
        var client = CreateClient(NewUser("teacher1"), [RoleNames.Teacher], UnitOfWork(2, videos));

        var response = await client.PutAsJsonAsync("/api/Video/5", ValidVideo());

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        videos.Verify(v => v.Update(It.IsAny<VideoEntity>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Admin_CanUpdateAnyVideo()
    {
        var videos = new Mock<IVideoRepository>();
        var client = CreateClient(NewUser("admin"), [RoleNames.Admin], UnitOfWork(2, videos));

        var response = await client.PutAsJsonAsync("/api/Video/5", ValidVideo());

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        videos.Verify(v => v.Update(It.IsAny<VideoEntity>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateVideo_WhenVideoIsMissing_Returns404()
    {
        var client = CreateClient(NewUser("teacher1"), [RoleNames.Teacher], UnitOfWork(1, videoExists: false));

        var response = await client.PutAsJsonAsync("/api/Video/5", ValidVideo());

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Teacher_CannotDeleteAnotherTeachersVideo()
    {
        var videos = new Mock<IVideoRepository>();
        var client = CreateClient(NewUser("teacher1"), [RoleNames.Teacher], UnitOfWork(2, videos));

        var response = await client.DeleteAsync("/api/Video/5");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        videos.Verify(v => v.Delete(5, It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task DeleteVideo_WhenVideoIsMissing_Returns404()
    {
        var client = CreateClient(NewUser("teacher1"), [RoleNames.Teacher], UnitOfWork(1, videoExists: false));

        var response = await client.DeleteAsync("/api/Video/5");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Owner_CanUpdateOwnQuestion()
    {
        var questions = new Mock<IQuestionCourseRepository>();
        var client = CreateClient(NewUser("owner"), [RoleNames.User], UnitOfWork(1, questions: questions, questionOwnerId: "owner-id"));

        var response = await client.PutAsJsonAsync("/api/QuestionCourse", ValidQuestionUpdate());

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        questions.Verify(q => q.Update(It.IsAny<QuestionCourseEntity>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task User_CannotUpdateAnotherUsersQuestion()
    {
        var questions = new Mock<IQuestionCourseRepository>();
        var client = CreateClient(NewUser("intruder"), [RoleNames.User], UnitOfWork(1, questions: questions, questionOwnerId: "owner-id"));

        var response = await client.PutAsJsonAsync("/api/QuestionCourse", ValidQuestionUpdate());

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        questions.Verify(q => q.Update(It.IsAny<QuestionCourseEntity>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Admin_CanUpdateAnyQuestion()
    {
        var questions = new Mock<IQuestionCourseRepository>();
        var client = CreateClient(NewUser("admin"), [RoleNames.Admin], UnitOfWork(1, questions: questions, questionOwnerId: "owner-id"));

        var response = await client.PutAsJsonAsync("/api/QuestionCourse", ValidQuestionUpdate());

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        questions.Verify(q => q.Update(It.IsAny<QuestionCourseEntity>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    // ------------------------------------------------------------------ helpers

    private static UserEntity NewUser(string userName) => new()
    {
        Id = $"{userName}-id",
        UserName = userName,
        Full_Name = userName
    };

    private static CreateVideoDto ValidVideo() => new()
    {
        VideoAddress = "clip.mp4",
        VideoTitle = "a video"
    };

    private static UpdateQuestionCourseDto ValidQuestionUpdate() => new()
    {
        Id = 9,
        Title = "edited title",
        Description = "edited description"
    };

    private static Mock<IUnitOfWork> UnitOfWork(
        int courseTeacherId,
        Mock<IVideoRepository>? videos = null,
        Mock<IQuestionCourseRepository>? questions = null,
        string? questionOwnerId = null,
        bool courseExists = true,
        bool videoExists = true)
    {
        var courses = new Mock<ICourseRepository>();
        if (courseExists)
        {
            courses.Setup(c => c.GetById(7, It.IsAny<CancellationToken>())).ReturnsAsync(new CourseEntity
            {
                Id = 7,
                TeacherId = courseTeacherId,
                Status = CourseStatus.Pending
            });
        }

        courses.Setup(c => c.Update(It.IsAny<CourseEntity>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        videos ??= new Mock<IVideoRepository>();
        videos.Setup(v => v.Add(It.IsAny<VideoEntity>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new VideoEntity());
        videos.Setup(v => v.Update(It.IsAny<VideoEntity>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        videos.Setup(v => v.Delete(5, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        if (videoExists)
        {
            videos.Setup(v => v.GetById(5, It.IsAny<CancellationToken>())).ReturnsAsync(new VideoEntity
            {
                Id = 5,
                CourseId = 7,
                VideoAddress = "clip.mp4",
                VideoTitle = "a video"
            });
        }

        questions ??= new Mock<IQuestionCourseRepository>();
        if (questionOwnerId is not null)
        {
            questions.Setup(q => q.GetById(9, It.IsAny<CancellationToken>())).ReturnsAsync(new QuestionCourseEntity
            {
                Id = 9,
                UserId = questionOwnerId,
                Title = "title",
                Description = "description"
            });
            questions.Setup(q => q.Update(It.IsAny<QuestionCourseEntity>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
        }

        var users = new Mock<IUserRepository>();
        users.Setup(u => u.GetWithIncludeId("teacher1", "Teacher", It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var uow = new Mock<IUnitOfWork>();
        uow.SetupGet(u => u.Course).Returns(courses.Object);
        uow.SetupGet(u => u.Video).Returns(videos.Object);
        uow.SetupGet(u => u.User).Returns(users.Object);
        uow.SetupGet(u => u.QuestionCourse).Returns(questions.Object);
        return uow;
    }

    private HttpClient CreateClient(UserEntity user, string[] roles, Mock<IUnitOfWork> uow)
    {
        var factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IUnitOfWork>();
                services.AddSingleton(uow.Object);
            });
        });

        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

        var token = JwtTokenFactory.Create(
            user,
            roles,
            _factory.Services.GetRequiredService<IConfiguration>());
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}

using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Easy_Learn.Application.Contracts;
using Easy_Learn.Application.Contracts.Repositories;
using Easy_Learn.Application.DTOs.AnswerQuestionDto;
using Easy_Learn.Application.DTOs.CourseDto;
using Easy_Learn.Domain.Entities;
using Easy_Learn.Domain.Enums;
using FluentAssertions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace Easy_Learn.WebApi.Tests;

/// <summary>
/// Policy authorization and resource ownership over the real HTTP pipeline.
/// The only replaced dependency is <see cref="IUnitOfWork"/>: authorization,
/// controllers, services and the current-user helper stay production code.
/// </summary>
public class AuthorizationTests : IClassFixture<EasyLearnApiFactory>
{
    private readonly EasyLearnApiFactory _factory;

    public AuthorizationTests(EasyLearnApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task RequiredPolicies_AreRegistered()
    {
        var provider = _factory.Services
            .GetRequiredService<Microsoft.AspNetCore.Authorization.IAuthorizationPolicyProvider>();

        (await provider.GetPolicyAsync("AdminOnly")).Should().NotBeNull();
        (await provider.GetPolicyAsync("TeacherOrAdmin")).Should().NotBeNull();
        (await provider.GetPolicyAsync("TeacherOnly")).Should().NotBeNull();
        (await provider.GetPolicyAsync("AuthenticatedUser")).Should().NotBeNull();
        (await provider.GetPolicyAsync("CommentModerator")).Should().NotBeNull();
    }

    [Fact]
    public async Task NormalUser_OnAdminEndpoint_Gets403()
    {
        var client = CreateClient("alice", [RoleNames.User]);

        var response = await client.PostAsJsonAsync("/api/Category", new { Title = "", Description = "" });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Teacher_CannotUpdateAnotherTeachersCourse()
    {
        var courses = new Mock<ICourseRepository>();
        courses.Setup(c => c.GetById(7)).ReturnsAsync(new CourseEntity
        {
            Id = 7,
            TeacherId = 2, // owned by another teacher
            Status = CourseStatus.Pending
        });

        var users = new Mock<IUserRepository>();
        users.Setup(u => u.GetWithIncludeId("teacher1", "Teacher")).ReturnsAsync(1);

        var uow = new Mock<IUnitOfWork>();
        uow.SetupGet(u => u.Course).Returns(courses.Object);
        uow.SetupGet(u => u.User).Returns(users.Object);

        var client = CreateClient("teacher1", [RoleNames.Teacher], services =>
        {
            services.RemoveAll<IUnitOfWork>();
            services.AddSingleton(uow.Object);
        });

        var response = await client.PutAsJsonAsync("/api/Course/7", ValidUpdateCourseDto());

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        courses.Verify(c => c.Update(It.IsAny<CourseEntity>()), Times.Never);
    }

    [Fact]
    public async Task User_CannotUpdateAnotherUsersAnswer()
    {
        var uow = AnswerUnitOfWork(ownerUserId: "owner");
        var client = CreateClient("intruder", [RoleNames.User], ReplaceUnitOfWork(uow));

        var response = await client.PutAsJsonAsync("/api/AnswerQuestion", new UpdateAnswerQuestionDto
        {
            Id = 5,
            Description = "an edited description long enough"
        });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        uow.Verify(u => u.AnswerQuestion.Update(It.IsAny<AnswerQuestionEntity>()), Times.Never);
    }

    [Fact]
    public async Task User_CannotDeleteAnotherUsersAnswer()
    {
        var uow = AnswerUnitOfWork(ownerUserId: "owner");
        var client = CreateClient("intruder", [RoleNames.User], ReplaceUnitOfWork(uow));

        var response = await client.DeleteAsync("/api/AnswerQuestion/5");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        uow.Verify(u => u.AnswerQuestion.Delete(5), Times.Never);
    }

    [Fact]
    public async Task Owner_CanDeleteOwnAnswer()
    {
        var uow = AnswerUnitOfWork(ownerUserId: "owner");
        var client = CreateClient("owner", [RoleNames.User], ReplaceUnitOfWork(uow));

        var response = await client.DeleteAsync("/api/AnswerQuestion/5");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        uow.Verify(u => u.AnswerQuestion.Delete(5), Times.Once);
    }

    // ------------------------------------------------------------------ helpers

    private static Mock<IUnitOfWork> AnswerUnitOfWork(string ownerUserId)
    {
        var answers = new Mock<IAnswerQuestionRepository>();
        answers.Setup(a => a.GetById(5)).ReturnsAsync(new AnswerQuestionEntity
        {
            Id = 5,
            UserId = ownerUserId,
            Description = "original"
        });
        answers.Setup(a => a.Update(It.IsAny<AnswerQuestionEntity>())).Returns(Task.CompletedTask);
        answers.Setup(a => a.Delete(5)).Returns(Task.CompletedTask);

        var uow = new Mock<IUnitOfWork>();
        uow.SetupGet(u => u.AnswerQuestion).Returns(answers.Object);
        return uow;
    }

    private static Action<IServiceCollection> ReplaceUnitOfWork(Mock<IUnitOfWork> uow) => services =>
    {
        services.RemoveAll<IUnitOfWork>();
        services.AddSingleton(uow.Object);
    };

    private HttpClient CreateClient(string user, string[] roles, Action<IServiceCollection>? configure = null)
    {
        var factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = HeaderTestAuthHandler.SchemeName;
                    options.DefaultChallengeScheme = HeaderTestAuthHandler.SchemeName;
                    options.DefaultScheme = HeaderTestAuthHandler.SchemeName;
                }).AddScheme<AuthenticationSchemeOptions, HeaderTestAuthHandler>(
                    HeaderTestAuthHandler.SchemeName, _ => { });

                configure?.Invoke(services);
            });
        });

        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
        client.DefaultRequestHeaders.Add("X-Test-User", user);
        client.DefaultRequestHeaders.Add("X-Test-Roles", string.Join(',', roles));
        return client;
    }

    private static UpdateCourseDto ValidUpdateCourseDto() => new()
    {
        Name = "Valid course name",
        ShortDescription = new string('a', 20),
        Description = new string('a', 100),
        Price = 1000,
        Status = "Pending",
        CourseLevel = "Beginner",
        Image = "image.png",
        CategoryId = 1,
        Prerequisite = []
    };

    /// <summary>
    /// Test-only authentication: the caller's identity and roles come from request
    /// headers, so each test can act as a different user. Never registered outside tests.
    /// </summary>
    private sealed class HeaderTestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public const string SchemeName = "Test";

        public HeaderTestAuthHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder)
            : base(options, logger, encoder)
        {
        }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var user = Request.Headers["X-Test-User"].ToString();
            if (string.IsNullOrEmpty(user))
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.Name, user),
                new(ClaimTypes.NameIdentifier, user)
            };

            var roles = Request.Headers["X-Test-Roles"].ToString()
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

            var identity = new ClaimsIdentity(claims, SchemeName);
            var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName);
            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }
}

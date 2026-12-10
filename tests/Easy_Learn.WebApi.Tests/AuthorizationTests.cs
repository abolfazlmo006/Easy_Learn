using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Easy_Learn.Application.Contracts;
using Easy_Learn.Application.Contracts.Repositories;
using Easy_Learn.Application.DTOs.AnswerQuestionDto;
using Easy_Learn.Application.DTOs.CourseDto;
using Easy_Learn.Domain.Entities;
using Easy_Learn.Domain.Enums;
using Easy_learn.WebApi.Services;
using Easy_Learn.Infrastructure.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace Easy_Learn.WebApi.Tests;

/// <summary>
/// Policy authorization and resource ownership over the real HTTP pipeline.
/// Requests carry a JWT produced by <see cref="JwtTokenFactory"/> - the same method
/// the login endpoint uses - so the identity shape (including <c>sub</c>) is the
/// production one. The only replaced dependency is <see cref="IUnitOfWork"/>.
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
    public void IssuedToken_CarriesUserId_SoCurrentUserCanResolveIt()
    {
        // The token factory is the same code path as login; the assertion pins the
        // sub claim that ownership checks depend on.
        var token = JwtTokenFactory.Create(
            new UserEntity { Id = "owner-id", UserName = "owner" },
            [RoleNames.User],
            _factory.Services.GetRequiredService<IConfiguration>());

        var parsed = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler().ReadJwtToken(token);

        parsed.Claims.Should().Contain(c => c.Type == "sub" && c.Value == "owner-id");
    }

    [Fact]
    public async Task NormalUser_OnAdminEndpoint_Gets403()
    {
        var client = CreateClient(NewUser("alice"), [RoleNames.User]);

        var response = await client.PostAsJsonAsync("/api/Category", new { Title = "", Description = "" });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Owner_CanUpdateOwnAnswer()
    {
        var answers = AnswerRepository(ownerUserId: "owner-id");
        var client = CreateClient(NewUser("owner"), [RoleNames.User], UnitOfWork(answers));

        var response = await client.PutAsJsonAsync("/api/AnswerQuestion", ValidUpdateAnswer());

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        answers.Verify(a => a.Update(It.IsAny<AnswerQuestionEntity>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Owner_CanDeleteOwnAnswer()
    {
        var answers = AnswerRepository(ownerUserId: "owner-id");
        var client = CreateClient(NewUser("owner"), [RoleNames.User], UnitOfWork(answers));

        var response = await client.DeleteAsync("/api/AnswerQuestion/5");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        answers.Verify(a => a.Delete(5, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task User_CannotUpdateAnotherUsersAnswer()
    {
        var answers = AnswerRepository(ownerUserId: "owner-id");
        var client = CreateClient(NewUser("intruder"), [RoleNames.User], UnitOfWork(answers));

        var response = await client.PutAsJsonAsync("/api/AnswerQuestion", ValidUpdateAnswer());

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        answers.Verify(a => a.Update(It.IsAny<AnswerQuestionEntity>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task MissingUserIdClaim_DeniesOwnership_FailsClosed()
    {
        // A token without sub/NameIdentifier must not be treated as the owner.
        var answers = AnswerRepository(ownerUserId: "owner-id");
        var client = CreateClientWithoutUserId("owner", [RoleNames.User], UnitOfWork(answers));

        var response = await client.DeleteAsync("/api/AnswerQuestion/5");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        answers.Verify(a => a.Delete(5, It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task User_CannotDeleteAnotherUsersAnswer()
    {
        var answers = AnswerRepository(ownerUserId: "owner-id");
        var client = CreateClient(NewUser("intruder"), [RoleNames.User], UnitOfWork(answers));

        var response = await client.DeleteAsync("/api/AnswerQuestion/5");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        answers.Verify(a => a.Delete(5, It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Teacher_CannotUpdateAnotherTeachersCourse()
    {
        var client = CreateClient(NewUser("teacher1"), [RoleNames.Teacher], UnitOfWork(courseTeacherId: 2));

        var response = await client.PutAsJsonAsync("/api/Course/7", ValidUpdateCourseDto());

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task CourseOwner_CanUpdateOwnCourse()
    {
        var courses = new Mock<ICourseRepository>();
        var uow = UnitOfWork(courseTeacherId: 1, courses: courses);

        var client = CreateClient(NewUser("teacher1"), [RoleNames.Teacher], uow);

        var response = await client.PutAsJsonAsync("/api/Course/7", ValidUpdateCourseDto());

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        courses.Verify(c => c.Update(It.IsAny<CourseEntity>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Admin_CanUpdateAnyCourse()
    {
        var courses = new Mock<ICourseRepository>();
        var client = CreateClient(NewUser("admin"), [RoleNames.Admin], UnitOfWork(courseTeacherId: 2, courses: courses));

        var response = await client.PutAsJsonAsync("/api/Course/7", ValidUpdateCourseDto());

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        courses.Verify(c => c.Update(It.IsAny<CourseEntity>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Teacher_CannotVerifyCommentOnAnotherTeachersCourse()
    {
        var comments = new Mock<ICommentRepository>();
        comments.Setup(c => c.GetById(9, It.IsAny<CancellationToken>())).ReturnsAsync(new CommentEntity
        {
            Id = 9,
            CourseId = 3,
            UserId = "student-id",
            Title = "comment"
        });

        var courses = new Mock<ICourseRepository>();
        courses.Setup(c => c.GetById(3, It.IsAny<CancellationToken>())).ReturnsAsync(new CourseEntity
        {
            Id = 3,
            Name = "another teacher's course",
            TeacherId = 2
        });

        var users = new Mock<IUserRepository>();
        users.Setup(u => u.GetWithIncludeId("teacher1", "Teacher", It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var uow = new Mock<IUnitOfWork>();
        uow.SetupGet(u => u.Comment).Returns(comments.Object);
        uow.SetupGet(u => u.Course).Returns(courses.Object);
        uow.SetupGet(u => u.User).Returns(users.Object);

        var client = CreateClient(NewUser("teacher1"), [RoleNames.Teacher], uow);

        var response = await client.GetAsync("/api/Comment/Verify/9");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        comments.Verify(c => c.Verify(9, It.IsAny<CancellationToken>()), Times.Never);
    }

    // ------------------------------------------------------------------ helpers

    private static UserEntity NewUser(string userName) => new()
    {
        Id = userName == "owner" ? "owner-id" : $"{userName}-id",
        UserName = userName,
        Full_Name = userName
    };

    private static UpdateAnswerQuestionDto ValidUpdateAnswer() => new()
    {
        Id = 5,
        Description = "an edited description long enough"
    };

    private static Mock<IAnswerQuestionRepository> AnswerRepository(string ownerUserId)
    {
        var answers = new Mock<IAnswerQuestionRepository>();
        answers.Setup(a => a.GetById(5, It.IsAny<CancellationToken>())).ReturnsAsync(new AnswerQuestionEntity
        {
            Id = 5,
            UserId = ownerUserId,
            Description = "original"
        });
        answers.Setup(a => a.Update(It.IsAny<AnswerQuestionEntity>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        answers.Setup(a => a.Delete(5, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        return answers;
    }

    private static Mock<IUnitOfWork> UnitOfWork(Mock<IAnswerQuestionRepository> answers)
    {
        var uow = new Mock<IUnitOfWork>();
        uow.SetupGet(u => u.AnswerQuestion).Returns(answers.Object);
        return uow;
    }

    private static Mock<IUnitOfWork> UnitOfWork(int courseTeacherId, Mock<ICourseRepository>? courses = null)
    {
        courses ??= new Mock<ICourseRepository>();
        courses.Setup(c => c.GetById(7, It.IsAny<CancellationToken>())).ReturnsAsync(new CourseEntity
        {
            Id = 7,
            TeacherId = courseTeacherId,
            Status = CourseStatus.Pending
        });
        courses.Setup(c => c.Update(It.IsAny<CourseEntity>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var users = new Mock<IUserRepository>();
        users.Setup(u => u.GetWithIncludeId("teacher1", "Teacher", It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var prerequisites = new Mock<IPrerequisiteRepository>();
        prerequisites.Setup(p => p.DeleteByCourse(7, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var uow = new Mock<IUnitOfWork>();
        uow.SetupGet(u => u.Course).Returns(courses.Object);
        uow.SetupGet(u => u.User).Returns(users.Object);
        uow.SetupGet(u => u.Prerequisite).Returns(prerequisites.Object);
        return uow;
    }

    private HttpClient CreateClient(UserEntity user, string[] roles, Mock<IUnitOfWork>? uow = null)
    {
        var factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                if (uow is not null)
                {
                    services.RemoveAll<IUnitOfWork>();
                    services.AddSingleton(uow.Object);
                }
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

    private HttpClient CreateClientWithoutUserId(string user, string[] roles, Mock<IUnitOfWork> uow)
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

        var configuration = _factory.Services.GetRequiredService<IConfiguration>();
        var claims = new List<Claim> { new(ClaimTypes.Name, user) };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var key = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(configuration["JWT:Secret"]!));
        var token = new JwtSecurityToken(
            issuer: configuration["JWT:ValidIssuer"],
            audience: configuration["JWT:ValidAudience"],
            expires: DateTime.UtcNow.AddDays(1),
            claims: claims,
            signingCredentials: new Microsoft.IdentityModel.Tokens.SigningCredentials(
                key, Microsoft.IdentityModel.Tokens.SecurityAlgorithms.HmacSha256));

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler().WriteToken(token));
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
}

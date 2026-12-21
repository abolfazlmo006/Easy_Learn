using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Easy_Learn.Application.Common;
using Easy_Learn.Application.DTOs.UserDto;
using Easy_Learn.Domain.Entities;
using Easy_Learn.Domain.Enums;
using Easy_Learn.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace Easy_Learn.WebApi.Tests;

public sealed class UserProfileApiTests : IDisposable
{
    private const string ValidPassword = "Str0ng!Passw0rd";

    private readonly SqliteConnection _connection;
    private readonly EasyLearnApiFactory _baseFactory;
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public UserProfileApiTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        _connection.Open();

        _baseFactory = new EasyLearnApiFactory();
        _factory = _baseFactory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("RateLimiting:Auth:PermitLimit", "1000");

            builder.ConfigureTestServices(services =>
            {
                ReplaceWithSqlite(services, _connection);

                services.RemoveAll<IAuditService>();
                services.AddSingleton(Mock.Of<IAuditService>());
            });
        });

        _client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Easy_LearnDbContext>();
        db.Database.EnsureCreated();
        SeedRoles(db);
    }

    [Fact]
    public async Task UpdateProfile_UpdatesFullNameAgeAndAvatar_AndReturnsUpdatedValuesInGetProfile()
    {
        var user = await CreateUserAsync("profile-user");
        var token = await GetAccessTokenAsync(user.UserName!);

        using var putRequest = new HttpRequestMessage(HttpMethod.Put, "/api/User/Profile")
        {
            Content = JsonContent.Create(new
            {
                Full_Name = "  علی رضایی  ",
                Age = 27,
                Avatar = "abc123.webp"
            })
        };
        putRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var putResponse = await _client.SendAsync(putRequest);
        putResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var putBody = await putResponse.Content.ReadFromJsonAsync<Response>();
        putBody.Should().NotBeNull();
        putBody!.SuccessFul.Should().BeTrue();

        using var getRequest = new HttpRequestMessage(HttpMethod.Get, "/api/User/Profile");
        getRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var getResponse = await _client.SendAsync(getRequest);
        getResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var profile = await getResponse.Content.ReadFromJsonAsync<ProfileUserDto>();
        profile.Should().NotBeNull();
        profile!.Full_Name.Should().Be("علی رضایی");
        profile.Age.Should().Be(27);
        profile.Avatar.Should().Be("abc123.webp");
    }

    [Fact]
    public async Task UpdateProfile_RejectsBlankFullName_With422()
    {
        var user = await CreateUserAsync("blank-name-user");
        var token = await GetAccessTokenAsync(user.UserName!);

        using var putRequest = new HttpRequestMessage(HttpMethod.Put, "/api/User/Profile")
        {
            Content = JsonContent.Create(new
            {
                Full_Name = "   ",
                Age = 25
            })
        };
        putRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var putResponse = await _client.SendAsync(putRequest);
        putResponse.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Theory]
    [InlineData("../evil.png")]
    [InlineData("dir/avatar.webp")]
    [InlineData("dir\\avatar.webp")]
    public async Task UpdateProfile_RejectsAvatarWithPathSeparator_With422(string invalidAvatar)
    {
        var user = await CreateUserAsync($"bad-avatar-{Guid.NewGuid():N}");
        var token = await GetAccessTokenAsync(user.UserName!);

        using var putRequest = new HttpRequestMessage(HttpMethod.Put, "/api/User/Profile")
        {
            Content = JsonContent.Create(new
            {
                Full_Name = "علی رضایی",
                Age = 25,
                Avatar = invalidAvatar
            })
        };
        putRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var putResponse = await _client.SendAsync(putRequest);
        putResponse.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task UpdateProfile_WithoutAuth_Returns401()
    {
        var response = await _client.PutAsJsonAsync("/api/User/Profile", new
        {
            Full_Name = "علی رضایی",
            Age = 25
        });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetProfile_IncludesQuestionCourseIdOnAnswers_AndUnreadNotificationCount()
    {
        var user = await CreateUserAsync("enriched-profile-user");
        int seededQuestionId;

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<Easy_LearnDbContext>();

            var teacher = new TeacherEntity { UserId = user.Id };
            var category = new CategoryEntity { Title = "Category", Description = "desc" };
            db.Teachers.Add(teacher);
            db.Categories.Add(category);
            await db.SaveChangesAsync();

            var course = new CourseEntity
            {
                Name = "Course",
                ShortDescription = "short",
                Description = "description",
                Price = 10m,
                CreateTime = DateTime.UtcNow,
                UpdateTime = DateTime.UtcNow,
                TeacherId = teacher.Id,
                CategoryId = category.Id,
                CourseLevel = "Beginner",
                Image = "image.png",
                RejectReason = string.Empty,
                Status = CourseStatus.Approved
            };
            db.Courses.Add(course);
            await db.SaveChangesAsync();

            var question = new QuestionCourseEntity
            {
                Title = "How does async work?",
                Description = "Question body",
                CreatedTime = DateTime.UtcNow,
                UserId = user.Id,
                CourseId = course.Id
            };
            db.QuestionsCourse.Add(question);
            await db.SaveChangesAsync();
            seededQuestionId = question.Id;

            db.AnswerQuestions.Add(new AnswerQuestionEntity
            {
                Description = "Use Task and await.",
                CreatedTime = DateTime.UtcNow,
                QuestionCourseId = question.Id,
                UserId = user.Id
            });

            var baseTime = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
            for (var i = 1; i <= 6; i++)
            {
                db.Notifications.Add(new NotificationEntity
                {
                    Title = $"Notice {i}",
                    Message = $"Message {i}",
                    UserId = user.Id,
                    DateTime = baseTime.AddMinutes(i),
                    IsRead = i <= 2
                });
            }

            await db.SaveChangesAsync();
        }

        var token = await GetAccessTokenAsync(user.UserName!);
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/User/Profile");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.SendAsync(request);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var profile = await response.Content.ReadFromJsonAsync<ProfileUserDto>();

        profile.Should().NotBeNull();
        profile!.answers.Should().NotBeNullOrEmpty();
        profile.answers![0].QuestionCourseId.Should().Be(seededQuestionId);
        profile.UnreadNotificationCount.Should().Be(4);
        profile.RecentNotifications.Should().NotBeNull();
        profile.RecentNotifications!.Select(n => n.Title).Should().Equal(
            "Notice 6", "Notice 5", "Notice 4", "Notice 3", "Notice 2");
    }

    private async Task<UserEntity> CreateUserAsync(string userName)
    {
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<UserEntity>>();

        var user = new UserEntity
        {
            UserName = userName,
            Email = $"{userName}@test.local",
            Full_Name = "Initial Name",
            Age = 20,
            EmailConfirmed = true
        };

        var result = await userManager.CreateAsync(user, ValidPassword);
        result.Succeeded.Should().BeTrue();

        var roleResult = await userManager.AddToRoleAsync(user, RoleNames.User);
        roleResult.Succeeded.Should().BeTrue();

        return user;
    }

    private async Task<string> GetAccessTokenAsync(string userName)
    {
        var response = await _client.PostAsJsonAsync("/api/Authentication/Login", new
        {
            UserName = userName,
            Password = ValidPassword
        });
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<LoginResponse>();
        body.Should().NotBeNull();
        body!.Data.Should().NotBeNullOrWhiteSpace();
        return body.Data!;
    }

    private static void SeedRoles(Easy_LearnDbContext db)
    {
        foreach (var role in new[] { RoleNames.Admin, RoleNames.Teacher, RoleNames.User })
        {
            db.Roles.Add(new IdentityRole
            {
                Name = role,
                NormalizedName = role.ToUpperInvariant(),
                ConcurrencyStamp = Guid.NewGuid().ToString()
            });
        }

        db.SaveChanges();
    }

    private static void ReplaceWithSqlite(IServiceCollection services, SqliteConnection connection)
    {
        var dbContextDescriptors = services
            .Where(descriptor =>
                descriptor.ServiceType == typeof(Easy_LearnDbContext)
                || (descriptor.ServiceType.IsGenericType
                    && descriptor.ServiceType.GetGenericArguments().Contains(typeof(Easy_LearnDbContext))))
            .ToList();

        foreach (var descriptor in dbContextDescriptors)
        {
            services.Remove(descriptor);
        }

        services.AddDbContext<Easy_LearnDbContext>(options => options.UseSqlite(connection));
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
        _baseFactory.Dispose();
        _connection.Dispose();
    }
}

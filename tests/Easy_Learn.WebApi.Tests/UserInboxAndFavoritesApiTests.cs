using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Easy_Learn.Application.Common;
using Easy_Learn.Application.DTOs.CourseDto;
using Easy_Learn.Application.DTOs.NotificationDto;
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

public sealed class UserInboxAndFavoritesApiTests : IDisposable
{
    private const string ValidPassword = "Str0ng!Passw0rd";

    private readonly SqliteConnection _connection;
    private readonly CountingCommandInterceptor _interceptor;
    private readonly EasyLearnApiFactory _baseFactory;
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public UserInboxAndFavoritesApiTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        _connection.Open();
        _interceptor = new CountingCommandInterceptor();

        _baseFactory = new EasyLearnApiFactory();
        _factory = _baseFactory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("RateLimiting:Auth:PermitLimit", "1000");

            builder.ConfigureTestServices(services =>
            {
                ReplaceWithSqlite(services, _connection, _interceptor);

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
    public async Task Notification_MarkAsRead_And_Delete_ScopedToOwner_OtherUserGets404()
    {
        var userA = await CreateUserAsync("inbox-owner");
        var userB = await CreateUserAsync("inbox-other");

        int notificationId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<Easy_LearnDbContext>();
            var notification = new NotificationEntity
            {
                Title = "Welcome",
                Message = "Hello User A",
                UserId = userA.Id,
                DateTime = DateTime.UtcNow,
                IsRead = false
            };
            db.Notifications.Add(notification);
            await db.SaveChangesAsync();
            notificationId = notification.Id;
        }

        var tokenA = await GetAccessTokenAsync(userA.UserName!);
        var tokenB = await GetAccessTokenAsync(userB.UserName!);

        // User B tries to mark User A's notification read -> 404
        using (var otherRead = CreateAuthorizedRequest(HttpMethod.Put, $"/api/Notification/{notificationId}/Read", tokenB))
        {
            var response = await _client.SendAsync(otherRead);
            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        // User B tries to delete User A's notification -> 404
        using (var otherDelete = CreateAuthorizedRequest(HttpMethod.Delete, $"/api/Notification/{notificationId}", tokenB))
        {
            var response = await _client.SendAsync(otherDelete);
            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        // User A still sees the notification as unread
        var initialList = await GetNotificationsAsync(tokenA);
        initialList.Should().ContainSingle(n => n.Id == notificationId && !n.IsRead);

        // User A marks it read -> 204
        using (var ownerRead = CreateAuthorizedRequest(HttpMethod.Put, $"/api/Notification/{notificationId}/Read", tokenA))
        {
            var response = await _client.SendAsync(ownerRead);
            response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        }

        var afterReadList = await GetNotificationsAsync(tokenA);
        afterReadList.Should().ContainSingle(n => n.Id == notificationId && n.IsRead);

        // Profile RecentNotifications also carries IsRead == true
        using (var profileRequest = CreateAuthorizedRequest(HttpMethod.Get, "/api/User/Profile", tokenA))
        {
            var response = await _client.SendAsync(profileRequest);
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var profile = await response.Content.ReadFromJsonAsync<ProfileUserDto>();
            profile.Should().NotBeNull();
            profile!.RecentNotifications.Should().ContainSingle(n => n.Id == notificationId && n.IsRead);
            profile.UnreadNotificationCount.Should().Be(0);
        }

        // User A deletes it -> 204
        using (var ownerDelete = CreateAuthorizedRequest(HttpMethod.Delete, $"/api/Notification/{notificationId}", tokenA))
        {
            var response = await _client.SendAsync(ownerDelete);
            response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        }

        var afterDeleteList = await GetNotificationsAsync(tokenA);
        afterDeleteList.Should().BeEmpty();

        // Missing ID returns 404
        using (var missingRead = CreateAuthorizedRequest(HttpMethod.Put, "/api/Notification/999999/Read", tokenA))
        {
            var response = await _client.SendAsync(missingRead);
            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        using (var missingDelete = CreateAuthorizedRequest(HttpMethod.Delete, "/api/Notification/999999", tokenA))
        {
            var response = await _client.SendAsync(missingDelete);
            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }
    }

    [Fact]
    public async Task Notification_ReadAll_MarksAllCallerNotificationsRead()
    {
        var userA = await CreateUserAsync("readall-a");
        var userB = await CreateUserAsync("readall-b");

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<Easy_LearnDbContext>();
            db.Notifications.AddRange(
                new NotificationEntity { Title = "A1", Message = "M1", UserId = userA.Id, DateTime = DateTime.UtcNow, IsRead = false },
                new NotificationEntity { Title = "A2", Message = "M2", UserId = userA.Id, DateTime = DateTime.UtcNow, IsRead = false },
                new NotificationEntity { Title = "A3", Message = "M3", UserId = userA.Id, DateTime = DateTime.UtcNow, IsRead = true },
                new NotificationEntity { Title = "B1", Message = "MB", UserId = userB.Id, DateTime = DateTime.UtcNow, IsRead = false });
            await db.SaveChangesAsync();
        }

        var tokenA = await GetAccessTokenAsync(userA.UserName!);
        var tokenB = await GetAccessTokenAsync(userB.UserName!);

        using (var readAllRequest = CreateAuthorizedRequest(HttpMethod.Put, "/api/Notification/ReadAll", tokenA))
        {
            var response = await _client.SendAsync(readAllRequest);
            response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        }

        var listA = await GetNotificationsAsync(tokenA);
        listA.Should().HaveCount(3);
        listA.Should().OnlyContain(n => n.IsRead);

        var listB = await GetNotificationsAsync(tokenB);
        listB.Should().ContainSingle(n => n.Title == "B1" && !n.IsRead);
    }

    [Fact]
    public async Task Favorite_GetCourses_ReturnsAllFavoriteCoursesInSingleQuery()
    {
        var userA = await CreateUserAsync("fav-owner");
        var userB = await CreateUserAsync("fav-other");
        var teacherUser = await CreateUserAsync("fav-teacher");

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<Easy_LearnDbContext>();
            var teacher = new TeacherEntity { UserId = teacherUser.Id };
            var category = new CategoryEntity { Title = "Programming", Description = "Programming courses" };
            db.Teachers.Add(teacher);
            db.Categories.Add(category);
            await db.SaveChangesAsync();

            var course1 = CreateCourse("Course 1", teacher.Id, category.Id, price: 100m, isFree: false);
            var course2 = CreateCourse("Course 2", teacher.Id, category.Id, price: 0m, isFree: true);
            var course3 = CreateCourse("Course 3", teacher.Id, category.Id, price: 250m, isFree: false);
            var deletedCourse = CreateCourse("Deleted Course", teacher.Id, category.Id, price: 50m, isFree: false);
            deletedCourse.IsDeleted = true;
            deletedCourse.DeletedAt = DateTime.UtcNow;
            var otherCourse = CreateCourse("Other Course", teacher.Id, category.Id, price: 99m, isFree: false);

            db.Courses.AddRange(course1, course2, course3, deletedCourse, otherCourse);
            await db.SaveChangesAsync();

            db.Favorites.AddRange(
                new FavoriteEntity { UserId = userA.Id, CourseId = course1.Id },
                new FavoriteEntity { UserId = userA.Id, CourseId = course2.Id },
                new FavoriteEntity { UserId = userA.Id, CourseId = course3.Id },
                new FavoriteEntity { UserId = userA.Id, CourseId = deletedCourse.Id },
                new FavoriteEntity { UserId = userB.Id, CourseId = otherCourse.Id });
            await db.SaveChangesAsync();
        }

        var tokenA = await GetAccessTokenAsync(userA.UserName!);
        _interceptor.Reset();

        using var request = CreateAuthorizedRequest(HttpMethod.Get, "/api/Favorite/Courses", tokenA);
        var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var courses = await response.Content.ReadFromJsonAsync<List<CourseListDto>>();
        courses.Should().NotBeNull();
        courses!.Should().HaveCount(3);
        courses.Select(c => c.Name).Should().BeEquivalentTo(["Course 1", "Course 2", "Course 3"]);
        courses.Should().OnlyContain(c => c.Teacher_Name == "Initial Name" && c.IsSuccess);

        var favoriteQueries = _interceptor.Commands
            .Where(sql => sql.Contains("Favorites", StringComparison.OrdinalIgnoreCase))
            .ToList();
        favoriteQueries.Should().HaveCount(1);
    }

    private async Task<List<GetNotificationDto>> GetNotificationsAsync(string token)
    {
        using var request = CreateAuthorizedRequest(HttpMethod.Get, "/api/Notification/GetByUser", token);
        var response = await _client.SendAsync(request);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var list = await response.Content.ReadFromJsonAsync<List<GetNotificationDto>>();
        list.Should().NotBeNull();
        return list!;
    }

    private static HttpRequestMessage CreateAuthorizedRequest(HttpMethod method, string url, string token)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
    }

    private static CourseEntity CreateCourse(string name, int teacherId, int categoryId, decimal price, bool isFree)
    {
        return new CourseEntity
        {
            Name = name,
            ShortDescription = $"{name} short",
            Description = $"{name} description",
            Price = price,
            CreateTime = DateTime.UtcNow,
            UpdateTime = DateTime.UtcNow,
            TeacherId = teacherId,
            CategoryId = categoryId,
            CourseLevel = "Beginner",
            Image = "course.png",
            RejectReason = string.Empty,
            Status = CourseStatus.Approved,
            IsFree = isFree,
            Length = 120
        };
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

    private static void ReplaceWithSqlite(
        IServiceCollection services,
        SqliteConnection connection,
        CountingCommandInterceptor interceptor)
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

        services.AddDbContext<Easy_LearnDbContext>(options =>
            options.UseSqlite(connection).AddInterceptors(interceptor));
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
        _baseFactory.Dispose();
        _connection.Dispose();
    }
}

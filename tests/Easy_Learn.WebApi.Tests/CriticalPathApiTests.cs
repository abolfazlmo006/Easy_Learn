using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Easy_Learn.Application.Common;
using Easy_Learn.Application.DTOs.CourseDto;
using Easy_Learn.Domain.Entities;
using Easy_Learn.Domain.Enums;
using Easy_Learn.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace Easy_Learn.WebApi.Tests;

/// <summary>
/// Critical paths over the real HTTP pipeline backed by SQLite: the sign-in happy path
/// that issues an access/refresh pair, register -> confirm email -> login, comment
/// moderation by the course's teacher (allowed on the own course, denied on another
/// teacher's) and an order purchase through the endpoint. Authorization, ownership
/// denial, lockout, refresh-token rotation and the purchase's atomicity already have
/// dedicated suites; these tests fill the remaining end-to-end gaps.
/// </summary>
public sealed class CriticalPathApiTests : IDisposable
{
    private const string ValidPassword = "Str0ng!Passw0rd";

    private readonly SqliteConnection _connection;
    private readonly EasyLearnApiFactory _baseFactory;
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public CriticalPathApiTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        _connection.Open();

        _baseFactory = new EasyLearnApiFactory();
        _factory = _baseFactory.WithWebHostBuilder(builder =>
        {
            // Several authentication calls per test: keep the auth window out of the way.
            builder.UseSetting("RateLimiting:Auth:PermitLimit", "1000");

            builder.ConfigureTestServices(services =>
            {
                ReplaceWithSqlite(services, _connection);

                // Audit writes would race the test's single SQLite connection on a
                // background worker; these tests are about the request outcome only.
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

    // ---------------------------------------------------------------- login

    [Fact]
    public async Task Login_WithConfirmedEmail_IssuesAnAccessAndRefreshToken()
    {
        var user = await CreateUserAsync("login-user", role: RoleNames.User);

        var response = await LoginAsync(user.UserName!);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<LoginResponse>();
        body.Should().NotBeNull();
        body!.SuccessFul.Should().BeTrue();
        body.FullName.Should().Be(user.Full_Name);
        body.Data.Should().NotBeNullOrWhiteSpace("the access token is the response payload");
        body.RefreshToken.Should().NotBeNullOrWhiteSpace();

        // The access token is the production token (same shape as SignInManager issues):
        // it authenticates a protected endpoint.
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/Order/GetOrderHistories");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", body.Data);
        (await _client.SendAsync(request)).StatusCode.Should().Be(HttpStatusCode.OK);

        // The refresh token is a real persisted token: rotating it over HTTP returns a
        // new pair and consumes the presented one.
        var refresh = await _client.PostAsJsonAsync(
            "/api/Authentication/Refresh",
            new { RefreshToken = body.RefreshToken });
        refresh.StatusCode.Should().Be(HttpStatusCode.OK);
        var refreshed = await refresh.Content.ReadFromJsonAsync<LoginResponse>();
        refreshed.Should().NotBeNull();
        refreshed!.SuccessFul.Should().BeTrue();
        refreshed.Data.Should().NotBe(body.Data);
        refreshed.RefreshToken.Should().NotBe(body.RefreshToken);
    }

    // ------------------------------------------------------- register -> login

    [Fact]
    public async Task Register_ThenConfirmEmail_ThenLogin_Succeeds()
    {
        const string userName = "registered-user";
        const string email = "registered-user@test.local";

        var register = await _client.PostAsJsonAsync("/api/Authentication/Register", new
        {
            Full_Name = "Registered User",
            UserName = userName,
            Age = 25,
            Email = email,
            Password = ValidPassword
        });

        register.StatusCode.Should().Be(HttpStatusCode.OK);
        var registered = await register.Content.ReadFromJsonAsync<Response>();
        registered.Should().NotBeNull();
        registered!.SuccessFul.Should().BeTrue();
        registered.Data.Should().NotBeNullOrWhiteSpace("register returns the email confirmation token");

        // Sign-in is refused until the address is confirmed...
        (await LoginAsync(userName)).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var confirm = await _client.PutAsJsonAsync("/api/Authentication/ConfirmEmail", new
        {
            UserName = userName,
            Token = registered.Data
        });

        confirm.StatusCode.Should().Be(HttpStatusCode.OK);
        (await confirm.Content.ReadFromJsonAsync<Response>())!.SuccessFul.Should().BeTrue();

        // ...and succeeds afterwards, with a full token pair.
        var login = await LoginAsync(userName);
        login.StatusCode.Should().Be(HttpStatusCode.OK);
        var loggedIn = await login.Content.ReadFromJsonAsync<LoginResponse>();
        loggedIn!.SuccessFul.Should().BeTrue();
        loggedIn.Data.Should().NotBeNullOrWhiteSpace();
        loggedIn.RefreshToken.Should().NotBeNullOrWhiteSpace();
    }

    // ------------------------------------------------------- comment moderation

    [Fact]
    public async Task Teacher_VerifiesCommentOnOwnCourse_AndIsDeniedOnAnotherTeachersCourse()
    {
        var (teacher, otherTeacher, student, ownComment, foreignComment) =
            await SeedModeratedCourseAsync();

        using var ownerClient = CreateAuthenticatedClient(teacher, RoleNames.Teacher);

        var verified = await ownerClient.GetAsync($"/api/Comment/Verify/{ownComment.Id}");

        verified.StatusCode.Should().Be(HttpStatusCode.NoContent);

        using var otherClient = CreateAuthenticatedClient(otherTeacher, RoleNames.Teacher);

        var denied = await otherClient.GetAsync($"/api/Comment/Verify/{foreignComment.Id}");

        denied.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Easy_LearnDbContext>();

        (await db.Comments.SingleAsync(c => c.Id == ownComment.Id)).IsSuccess.Should().BeTrue(
            "the course's teacher may moderate its comments");
        (await db.Comments.SingleAsync(c => c.Id == foreignComment.Id)).IsSuccess.Should().BeFalse(
            "a denial must not write the verification");
        (await db.Notifications.CountAsync(n => n.UserId == student.Id)).Should().Be(1,
            "the approved comment notifies its author exactly once");
    }

    // ------------------------------------------------------------ order purchase

    [Fact]
    public async Task Buy_ThroughTheOrderEndpoint_PersistsThePaidOrderAndEveryEnrollment()
    {
        var (buyer, orderId, courseIds) = await SeedPendingOrderAsync();

        using var client = CreateAuthenticatedClient(buyer, RoleNames.User);

        var response = await client.PostAsync("/api/Order/Buy", content: null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<Response>();
        body.Should().NotBeNull();
        body!.SuccessFul.Should().BeTrue();

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Easy_LearnDbContext>();

        var order = await db.Orders.SingleAsync(o => o.Id == orderId);
        order.IsPaid.Should().BeTrue();
        order.BuyTime.Should().NotBeNull();

        var enrollments = await db.CourseEntityUserEntities
            .Where(e => e.UserId == buyer.Id)
            .Select(e => e.CourseId)
            .ToListAsync();
        enrollments.Should().BeEquivalentTo(courseIds);
    }

    // ------------------------------------------------------------------ helpers

    private Task<HttpResponseMessage> LoginAsync(string userName) =>
        _client.PostAsJsonAsync("/api/Authentication/Login", new
        {
            UserName = userName,
            Password = ValidPassword
        });

    private async Task<UserEntity> CreateUserAsync(string userName, string? role = null)
    {
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<UserEntity>>();

        var user = new UserEntity
        {
            UserName = userName,
            Email = $"{userName}@test.local",
            Full_Name = userName,
            EmailConfirmed = true,
            LockoutEnabled = true
        };

        var created = await userManager.CreateAsync(user, ValidPassword);
        created.Succeeded.Should().BeTrue(
            string.Join(" | ", created.Errors.Select(error => error.Description)));

        if (role is not null)
        {
            var added = await userManager.AddToRoleAsync(user, role);
            added.Succeeded.Should().BeTrue(
                string.Join(" | ", added.Errors.Select(error => error.Description)));
        }

        return user;
    }

    [Fact]
    public async Task CreateCourse_WithoutStatus_IsNotReportedAsMissingStatus()
    {
        var teacher = await CreateUserAsync("create-course-teacher", RoleNames.Teacher);
        var client = CreateAuthenticatedClient(teacher, RoleNames.Teacher);

        // Status is optional on the wire: the server decides the initial moderation
        // state. An implicit "Status is required" 400 must never come back.
        var response = await client.PostAsJsonAsync("/api/Course", new CreateCourseDto());

        var body = await response.Content.ReadAsStringAsync();
        body.Should().NotContain("The Status field is required");
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private HttpClient CreateAuthenticatedClient(UserEntity user, params string[] roles)
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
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

    private async Task<(
        UserEntity Teacher,
        UserEntity OtherTeacher,
        UserEntity Student,
        CommentEntity OwnComment,
        CommentEntity ForeignComment)> SeedModeratedCourseAsync()
    {
        var teacher = await CreateUserAsync("course-teacher");
        var otherTeacher = await CreateUserAsync("other-teacher");
        var student = await CreateUserAsync("comment-student");

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Easy_LearnDbContext>();

        var category = new CategoryEntity { Title = "Category", Description = "description" };
        db.Categories.Add(category);
        await db.SaveChangesAsync();

        var teacherRow = new TeacherEntity { UserId = teacher.Id };
        var otherTeacherRow = new TeacherEntity { UserId = otherTeacher.Id };
        db.Teachers.AddRange(teacherRow, otherTeacherRow);
        await db.SaveChangesAsync();

        var ownCourse = NewCourse(teacherRow.Id, category.Id, "Own course");
        db.Courses.Add(ownCourse);
        await db.SaveChangesAsync();

        var ownComment = NewComment(ownCourse.Id, student.Id, "on the teacher's course");
        var foreignComment = NewComment(ownCourse.Id, student.Id, "same course, verified by another teacher");
        db.Comments.AddRange(ownComment, foreignComment);
        await db.SaveChangesAsync();

        return (teacher, otherTeacher, student, ownComment, foreignComment);
    }

    private async Task<(UserEntity Buyer, int OrderId, List<int> CourseIds)> SeedPendingOrderAsync()
    {
        var buyer = await CreateUserAsync("order-buyer");
        var seller = await CreateUserAsync("order-seller");

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Easy_LearnDbContext>();

        var category = new CategoryEntity { Title = "Category", Description = "description" };
        db.Categories.Add(category);
        await db.SaveChangesAsync();

        var sellerRow = new TeacherEntity { UserId = seller.Id };
        db.Teachers.Add(sellerRow);
        await db.SaveChangesAsync();

        var courses = new[]
        {
            NewCourse(sellerRow.Id, category.Id, "Purchased 1"),
            NewCourse(sellerRow.Id, category.Id, "Purchased 2")
        };
        db.Courses.AddRange(courses);
        await db.SaveChangesAsync();

        var order = new OrderEntity { UserId = buyer.Id, TotalPrice = 30m };
        db.Orders.Add(order);
        await db.SaveChangesAsync();

        db.OrderDetails.AddRange(courses.Select(course => new OrderDetailEntity
        {
            OrderId = order.Id,
            CourseId = course.Id
        }));
        await db.SaveChangesAsync();

        return (buyer, order.Id, courses.Select(course => course.Id).ToList());
    }

    private static CourseEntity NewCourse(int teacherId, int categoryId, string name) => new()
    {
        Name = name,
        ShortDescription = "short",
        Description = "description",
        Price = 10m,
        CreateTime = DateTime.UtcNow,
        UpdateTime = DateTime.UtcNow,
        TeacherId = teacherId,
        CategoryId = categoryId,
        CourseLevel = "Beginner",
        Image = "image.png",
        RejectReason = string.Empty,
        Status = CourseStatus.Approved
    };

    private static CommentEntity NewComment(int courseId, string userId, string title) => new()
    {
        Title = title,
        CourseId = courseId,
        UserId = userId,
        CreateTime = DateTime.UtcNow
    };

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

    /// <summary>
    /// Swaps the SQL Server DbContext (registered with AddDbContextPool by Program) for
    /// the in-memory SQLite connection the test owns.
    /// </summary>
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

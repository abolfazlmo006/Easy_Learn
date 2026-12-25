using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Easy_Learn.Application.Common;
using Easy_Learn.Application.Contracts.Services;
using Easy_Learn.Application.DTOs.ContactDto;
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

public sealed class ContactApiTests : IDisposable
{
    private const string ValidPassword = "Str0ng!Passw0rd";

    private readonly SqliteConnection _connection;
    private readonly EasyLearnApiFactory _baseFactory;
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;
    private readonly Mock<IMessageSender> _emailSender = new();

    public ContactApiTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        _connection.Open();

        _baseFactory = new EasyLearnApiFactory();
        _factory = _baseFactory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("RateLimiting:Auth:PermitLimit", "1000");
            builder.UseSetting("RateLimiting:Contact:PermitLimit", "100");
            builder.UseSetting("Contact:NotifyEmail", "admin@test.local");

            builder.ConfigureTestServices(services =>
            {
                ReplaceWithSqlite(services, _connection);
                services.RemoveAll<IAuditService>();
                services.AddSingleton(Mock.Of<IAuditService>());
                services.RemoveAll<IMessageSender>();
                services.AddSingleton(_emailSender.Object);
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
    public async Task PostContact_AnonymousValidPayload_Returns201AndPersistsRow()
    {
        var response = await _client.PostAsJsonAsync("/api/Contact", new CreateContactMessageDto
        {
            FullName = "علی محمدی",
            Email = "ali@example.com",
            Phone = "09121234567",
            Subject = "پرسش درباره ثبت‌نام",
            Message = "سلام، چطور می‌توانم در دوره جدید ثبت‌نام کنم؟"
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<Response>();
        body!.SuccessFul.Should().BeTrue();
        int.TryParse(body.Data, out var id).Should().BeTrue();

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Easy_LearnDbContext>();
        var saved = await db.ContactMessages.SingleAsync(c => c.Id == id);
        saved.FullName.Should().Be("علی محمدی");
        saved.Status.Should().Be(ContactMessageStatus.New);
    }

    [Fact]
    public async Task PostContact_InvalidPayload_Returns422()
    {
        var response = await _client.PostAsJsonAsync("/api/Contact", new CreateContactMessageDto
        {
            FullName = "",
            Email = "bad-email",
            Subject = "a",
            Message = "short"
        });

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task PostContact_HoneypotFilled_Returns200AndPersistsZeroRows()
    {
        var response = await _client.PostAsJsonAsync("/api/Contact", new CreateContactMessageDto
        {
            FullName = "Bot",
            Email = "bot@spam.example",
            Subject = "Spam offer",
            Message = "Automated spam message with enough characters.",
            Website = "https://spam.example"
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Easy_LearnDbContext>();
        (await db.ContactMessages.CountAsync()).Should().Be(0);
        _emailSender.Verify(s => s.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task PostContact_ExceedingContactRateLimit_Returns429WithPersianMessage()
    {
        using var conn = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        conn.Open();
        using var baseFactory = new EasyLearnApiFactory();
        using var limitedFactory = baseFactory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("RateLimiting:Contact:PermitLimit", "2");
            builder.UseSetting("RateLimiting:Contact:WindowSeconds", "60");
            builder.ConfigureTestServices(services =>
            {
                ReplaceWithSqlite(services, conn);
                services.RemoveAll<IAuditService>();
                services.AddSingleton(Mock.Of<IAuditService>());
                services.RemoveAll<IMessageSender>();
                services.AddSingleton(Mock.Of<IMessageSender>());
            });
        });

        using (var scope = limitedFactory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<Easy_LearnDbContext>();
            db.Database.EnsureCreated();
        }

        using var client = limitedFactory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

        var payload = new CreateContactMessageDto
        {
            FullName = "Visitor",
            Email = "visitor@example.com",
            Subject = "Rate Limit Test",
            Message = "Testing dedicated contact rate limit policy."
        };

        (await client.PostAsJsonAsync("/api/Contact", payload)).StatusCode.Should().Be(HttpStatusCode.Created);
        (await client.PostAsJsonAsync("/api/Contact", payload)).StatusCode.Should().Be(HttpStatusCode.Created);

        var third = await client.PostAsJsonAsync("/api/Contact", payload);
        third.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        var json = await third.Content.ReadAsStringAsync();
        json.Should().Contain("تعداد درخواست");
    }

    [Fact]
    public async Task AdminContactEndpoints_AnonymousGets401_RegularUserGets403()
    {
        (await _client.GetAsync("/api/Admin/Contacts")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await _client.GetAsync("/api/Admin/Contacts/1")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await _client.PutAsJsonAsync("/api/Admin/Contacts/1/Status", new UpdateContactStatusDto { Status = "Read" })).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await _client.PostAsJsonAsync("/api/Admin/Contacts/1/Reply", new ReplyContactMessageDto { ReplyMessage = "Reply body" })).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await _client.DeleteAsync("/api/Admin/Contacts/1")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var regularUser = await CreateUserAsync("regular-contact-user", RoleNames.User);
        var token = await GetAccessTokenAsync(regularUser.UserName!);

        using (var req = AuthRequest(HttpMethod.Get, "/api/Admin/Contacts", token))
            (await _client.SendAsync(req)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        using (var req = AuthRequest(HttpMethod.Get, "/api/Admin/Contacts/1", token))
            (await _client.SendAsync(req)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        using (var req = AuthRequest(HttpMethod.Put, "/api/Admin/Contacts/1/Status", token, JsonContent.Create(new UpdateContactStatusDto { Status = "Read" })))
            (await _client.SendAsync(req)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        using (var req = AuthRequest(HttpMethod.Post, "/api/Admin/Contacts/1/Reply", token, JsonContent.Create(new ReplyContactMessageDto { ReplyMessage = "Reply body" })))
            (await _client.SendAsync(req)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        using (var req = AuthRequest(HttpMethod.Delete, "/api/Admin/Contacts/1", token))
            (await _client.SendAsync(req)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task AdminContactWorkflow_ListFilterDetailMarksReadReplyAndDelete_WorksEndToEnd()
    {
        var admin = await CreateUserAsync("contact-admin", RoleNames.Admin);
        var token = await GetAccessTokenAsync(admin.UserName!);

        // Anonymous submission
        var submit = await _client.PostAsJsonAsync("/api/Contact", new CreateContactMessageDto
        {
            FullName = "سارا کریمی",
            Email = "sara@example.com",
            Subject = "مشکل در پرداخت",
            Message = "سلام، تراکنش من ناموفق بود اما مبلغ کسر شد."
        });
        submit.StatusCode.Should().Be(HttpStatusCode.Created);
        var id = int.Parse((await submit.Content.ReadFromJsonAsync<Response>())!.Data!);

        // List filtered by New
        using (var listReq = AuthRequest(HttpMethod.Get, "/api/Admin/Contacts?status=New&search=سارا", token))
        {
            var listRes = await _client.SendAsync(listReq);
            listRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var paged = await listRes.Content.ReadFromJsonAsync<PagedDto<ContactMessageListDto>>();
            paged!.TotalCount.Should().Be(1);
            paged.Items[0].Id.Should().Be(id);
            paged.Items[0].Status.Should().Be("New");
        }

        // Detail marks as Read
        using (var detailReq = AuthRequest(HttpMethod.Get, $"/api/Admin/Contacts/{id}", token))
        {
            var detailRes = await _client.SendAsync(detailReq);
            detailRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var detail = await detailRes.Content.ReadFromJsonAsync<ContactMessageDetailDto>();
            detail!.Status.Should().Be("Read");
            detail.ReadAt.Should().NotBeNull();
        }

        // Invalid status returns 422
        using (var badStatusReq = AuthRequest(HttpMethod.Put, $"/api/Admin/Contacts/{id}/Status", token, JsonContent.Create(new UpdateContactStatusDto { Status = "InvalidStatus" })))
        {
            (await _client.SendAsync(badStatusReq)).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        }

        // Reply sends email and marks Replied
        using (var replyReq = AuthRequest(HttpMethod.Post, $"/api/Admin/Contacts/{id}/Reply", token, JsonContent.Create(new ReplyContactMessageDto { ReplyMessage = "مبلغ ظرف ۲۴ ساعت برگشت داده می‌شود." })))
        {
            var replyRes = await _client.SendAsync(replyReq);
            replyRes.StatusCode.Should().Be(HttpStatusCode.OK);
            _emailSender.Verify(s => s.SendEmailAsync("sara@example.com", It.IsAny<string>(), It.IsAny<string>(), true, It.IsAny<CancellationToken>()), Times.Once);
        }

        // Delete removes from normal queries
        using (var deleteReq = AuthRequest(HttpMethod.Delete, $"/api/Admin/Contacts/{id}", token))
        {
            (await _client.SendAsync(deleteReq)).StatusCode.Should().Be(HttpStatusCode.OK);
        }

        using (var afterDeleteReq = AuthRequest(HttpMethod.Get, $"/api/Admin/Contacts/{id}", token))
        {
            (await _client.SendAsync(afterDeleteReq)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        }
    }

    private static HttpRequestMessage AuthRequest(HttpMethod method, string url, string token, HttpContent? content = null)
    {
        var req = new HttpRequestMessage(method, url) { Content = content };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return req;
    }

    private async Task<UserEntity> CreateUserAsync(string userName, string role)
    {
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<UserEntity>>();
        var user = new UserEntity
        {
            UserName = userName,
            Email = $"{userName}@test.local",
            Full_Name = "Test User",
            Age = 25,
            EmailConfirmed = true
        };
        (await userManager.CreateAsync(user, ValidPassword)).Succeeded.Should().BeTrue();
        (await userManager.AddToRoleAsync(user, role)).Succeeded.Should().BeTrue();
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
        return body!.Data!;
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
        var descriptors = services
            .Where(d => d.ServiceType == typeof(Easy_LearnDbContext)
                        || (d.ServiceType.IsGenericType && d.ServiceType.GetGenericArguments().Contains(typeof(Easy_LearnDbContext))))
            .ToList();
        foreach (var d in descriptors) services.Remove(d);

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

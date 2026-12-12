using System.Net;
using System.Net.Http.Json;
using Easy_Learn.Application.Common;
using Easy_Learn.Application.Contracts;
using Easy_Learn.Domain.Entities;
using Easy_Learn.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace Easy_Learn.WebApi.Tests;

/// <summary>
/// Identity hardening over the real API pipeline backed by SQLite: repeated wrong
/// passwords lock the account, a weak password is refused on register, an
/// unconfirmed email cannot sign in, and the API no longer registers Identity's
/// cookie schemes now that JWT bearer is the only authentication scheme.
/// </summary>
public sealed class IdentityHardeningTests : IDisposable
{
    private const string ValidPassword = "Str0ng!Passw0rd";
    private const string WrongPassword = "Wr0ng!Passw0rd";

    private readonly SqliteConnection _connection;
    private readonly EasyLearnApiFactory _baseFactory;
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public IdentityHardeningTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        _connection.Open();

        _baseFactory = new EasyLearnApiFactory();
        _factory = _baseFactory.WithWebHostBuilder(builder =>
        {
            // The lockout test makes several auth calls: keep the auth window out of the way.
            builder.UseSetting("RateLimiting:Auth:PermitLimit", "1000");

            builder.ConfigureTestServices(services =>
            {
                ReplaceWithSqlite(services, _connection);

                // Audit writes would race the test's single SQLite connection on a
                // background worker; these tests are about Identity decisions only.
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

        // Register adds new users to this role; without it the role join would fail.
        db.Roles.Add(new IdentityRole
        {
            Name = "User",
            NormalizedName = "USER",
            ConcurrencyStamp = Guid.NewGuid().ToString()
        });
        db.SaveChanges();
    }

    // ------------------------------------------------------------------ lockout

    [Fact]
    public async Task FiveWrongPasswords_LockTheAccount_AndEvenTheCorrectPasswordIsRejected()
    {
        var user = await CreateUserAsync(emailConfirmed: true);

        // Attempts 1-4 are plain failures; the fifth reaches MaxFailedAccessAttempts.
        for (var attempt = 1; attempt < 5; attempt++)
        {
            (await LoginAsync(user.UserName!, WrongPassword)).StatusCode
                .Should().Be(HttpStatusCode.Unauthorized);
        }

        var locked = await LoginAsync(user.UserName!, WrongPassword);

        locked.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        var body = await locked.Content.ReadFromJsonAsync<Response>();
        body.Should().NotBeNull();
        body!.SuccessFul.Should().BeFalse();
        body.Message.Should().Contain("قفل");

        // The lockout, not the password, decides: the right password is refused too.
        (await LoginAsync(user.UserName!, ValidPassword)).StatusCode
            .Should().Be(HttpStatusCode.TooManyRequests);
    }

    // ------------------------------------------------------------------ password

    [Fact]
    public async Task Register_WithATooShortPassword_IsRejectedWith422()
    {
        var response = await _client.PostAsJsonAsync("/api/Authentication/Register", new
        {
            Full_Name = "Weak User",
            UserName = "weak-user",
            Age = 20,
            Email = "weak@test.local",
            Password = "Sh0rt!" // meets complexity but is shorter than the 8-char minimum
        });

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        var body = await response.Content.ReadFromJsonAsync<Response>();
        body.Should().NotBeNull();
        body!.SuccessFul.Should().BeFalse();
        body.errors.Should().NotBeNullOrEmpty();
    }

    // ------------------------------------------------------------------ email

    [Fact]
    public async Task UnconfirmedEmail_CannotSignIn()
    {
        var user = await CreateUserAsync(emailConfirmed: false);

        var response = await LoginAsync(user.UserName!, ValidPassword);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var body = await response.Content.ReadFromJsonAsync<Response>();
        body.Should().NotBeNull();
        body!.SuccessFul.Should().BeFalse();
        body.Message.Should().Contain("ایمیل");
    }

    // ------------------------------------------------------------------ schemes

    [Fact]
    public async Task SchemeProvider_HasNoIdentityCookieSchemes_AndKeepsJwtBearer()
    {
        var provider = _factory.Services.GetRequiredService<IAuthenticationSchemeProvider>();

        var schemes = (await provider.GetAllSchemesAsync()).Select(scheme => scheme.Name).ToList();

        // AddIdentity used to register these cookie handlers next to JWT.
        schemes.Should().NotContain(new[]
        {
            IdentityConstants.ApplicationScheme,
            IdentityConstants.ExternalScheme,
            IdentityConstants.TwoFactorRememberMeScheme,
            IdentityConstants.TwoFactorUserIdScheme
        });

        schemes.Should().Contain(JwtBearerDefaults.AuthenticationScheme);
        (await provider.GetSchemeAsync(IdentityConstants.ApplicationScheme)).Should().BeNull();
        (await provider.GetSchemeAsync(IdentityConstants.ExternalScheme)).Should().BeNull();
        (await provider.GetSchemeAsync(JwtBearerDefaults.AuthenticationScheme)).Should().NotBeNull();
    }

    // ------------------------------------------------------------------ helpers

    private async Task<UserEntity> CreateUserAsync(bool emailConfirmed)
    {
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<UserEntity>>();

        var suffix = Guid.NewGuid().ToString("N");
        var user = new UserEntity
        {
            UserName = $"user-{suffix}",
            Email = $"user-{suffix}@test.local",
            Full_Name = "Test User",
            EmailConfirmed = emailConfirmed,
            LockoutEnabled = true
        };

        var result = await userManager.CreateAsync(user, ValidPassword);

        result.Succeeded.Should().BeTrue(
            string.Join(" | ", result.Errors.Select(error => error.Description)));
        return user;
    }

    private Task<HttpResponseMessage> LoginAsync(string userName, string password) =>
        _client.PostAsJsonAsync("/api/Authentication/Login", new { UserName = userName, Password = password });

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

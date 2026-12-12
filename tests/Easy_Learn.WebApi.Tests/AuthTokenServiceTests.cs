using Easy_Learn.Application.Contracts;
using Easy_Learn.Domain.Entities;
using Easy_Learn.Infrastructure.Persistence;
using Easy_Learn.Infrastructure.Repositories;
using Easy_Learn.Infrastructure.Services;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Moq;

namespace Easy_Learn.WebApi.Tests;

/// <summary>
/// Refresh-token lifecycle on SQLite (the CI database): only hashes are stored, a
/// refresh rotates the pair, replaying a consumed token revokes the whole family, and
/// revoked or expired tokens stop working. Every call gets its own context, like a
/// real request scope, so change tracking cannot hide a database state bug.
/// </summary>
public sealed class AuthTokenServiceTests : IDisposable
{
    private sealed class MutableTimeProvider : TimeProvider
    {
        private DateTimeOffset _now;

        public MutableTimeProvider(DateTimeOffset now) => _now = now;

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan delta) => _now += delta;
    }

    private sealed class CountingTokenFactory : ITokenFactory
    {
        private int _count;

        public string Create(UserEntity user, IEnumerable<string> roles) =>
            $"access-{Interlocked.Increment(ref _count)}";
    }

    private readonly SqliteConnection _connection;
    private readonly MutableTimeProvider _time = new(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
    private readonly CountingTokenFactory _tokenFactory = new();
    private readonly Mock<IUserAccountManager> _userManager = new();
    private readonly IConfiguration _configuration;
    private readonly UserEntity _user;

    public AuthTokenServiceTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        _connection.Open();

        using (var context = NewContext())
        {
            context.Database.EnsureCreated();
            _user = new UserEntity
            {
                UserName = "refresh-user",
                NormalizedUserName = "REFRESH-USER",
                Email = "refresh@example.com",
                NormalizedEmail = "REFRESH@EXAMPLE.COM",
                Full_Name = "Refresh User"
            };
            context.Users.Add(_user);
            context.SaveChanges();
        }

        _userManager.Setup(m => m.FindByIdAsync(_user.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_user);
        _userManager.Setup(m => m.GetRolesAsync(_user, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string> { "User" });

        _configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [AuthTokenService.RefreshTokenDaysKey] = "10"
            })
            .Build();
    }

    public void Dispose()
    {
        _connection.Dispose();
    }

    // ------------------------------------------------------------------ issuing

    [Fact]
    public async Task IssueAsync_StoresOnlyTheHash_AndTheConfiguredExpiry()
    {
        var tokens = await WithService(service => service.IssueAsync(_user, ["User"]));

        tokens.AccessToken.Should().Be("access-1");
        tokens.RefreshToken.Should().NotBeNullOrEmpty();
        tokens.RefreshTokenExpiresAt.Should().Be(_time.GetUtcNow().UtcDateTime.AddDays(10));

        using var verify = NewContext();
        var stored = await verify.RefreshTokens.SingleAsync();
        stored.TokenHash.Should().Be(AuthTokenService.Hash(tokens.RefreshToken));
        stored.TokenHash.Should().NotContain(tokens.RefreshToken,
            "the raw refresh token must never be persisted");
        stored.FamilyId.Should().NotBeNullOrEmpty();
        stored.UserId.Should().Be(_user.Id);
        stored.RevokedAt.Should().BeNull();
        stored.ExpiresAt.Should().Be(tokens.RefreshTokenExpiresAt);
    }

    // ---------------------------------------------------------------- rotation

    [Fact]
    public async Task RefreshAsync_RotatesThePair_AndConsumesThePresentedToken()
    {
        var first = await WithService(service => service.IssueAsync(_user, ["User"]));

        var second = await WithService(service => service.RefreshAsync(first.RefreshToken));

        second.Should().NotBeNull();
        second!.RefreshToken.Should().NotBe(first.RefreshToken);
        second.AccessToken.Should().NotBe(first.AccessToken);

        using var verify = NewContext();
        var rows = await verify.RefreshTokens.OrderBy(t => t.Id).ToListAsync();
        rows.Should().HaveCount(2);

        var consumed = rows[0];
        var successor = rows[1];

        consumed.RevokedAt.Should().Be(_time.GetUtcNow().UtcDateTime);
        consumed.ReplacedByTokenHash.Should().Be(AuthTokenService.Hash(second.RefreshToken));
        successor.TokenHash.Should().Be(AuthTokenService.Hash(second.RefreshToken));
        successor.FamilyId.Should().Be(consumed.FamilyId, "rotation stays inside the login's family");
        successor.RevokedAt.Should().BeNull();
    }

    // ------------------------------------------------------------ reuse detection

    [Fact]
    public async Task RefreshAsync_ReplayingAConsumedToken_RevokesTheWholeFamily()
    {
        var first = await WithService(service => service.IssueAsync(_user, ["User"]));
        var second = await WithService(service => service.RefreshAsync(first.RefreshToken));
        second.Should().NotBeNull();

        var replay = await WithService(service => service.RefreshAsync(first.RefreshToken));
        replay.Should().BeNull("a consumed token can only be a replay");

        // The legitimate descendant is dead too: the family, not just the token, is revoked.
        var descendant = await WithService(service => service.RefreshAsync(second!.RefreshToken));
        descendant.Should().BeNull();

        using var verify = NewContext();
        (await verify.RefreshTokens.AllAsync(t => t.RevokedAt != null)).Should().BeTrue();
    }

    // ------------------------------------------------------------ revoke / expiry

    [Fact]
    public async Task RefreshAsync_AfterRevoke_ReturnsNull()
    {
        var first = await WithService(service => service.IssueAsync(_user, ["User"]));

        await WithService(service => service.RevokeAsync(first.RefreshToken));
        var refreshed = await WithService(service => service.RefreshAsync(first.RefreshToken));

        refreshed.Should().BeNull();

        using var verify = NewContext();
        (await verify.RefreshTokens.SingleAsync()).RevokedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task RefreshAsync_AfterTheRefreshTokenExpires_ReturnsNull()
    {
        var first = await WithService(service => service.IssueAsync(_user, ["User"]));

        _time.Advance(TimeSpan.FromDays(11));

        var refreshed = await WithService(service => service.RefreshAsync(first.RefreshToken));

        refreshed.Should().BeNull();
    }

    [Fact]
    public async Task RefreshAsync_WithAnUnknownToken_ReturnsNull()
    {
        var refreshed = await WithService(service => service.RefreshAsync("not-a-real-token"));

        refreshed.Should().BeNull();
    }

    // -------------------------------------------------------------------- helpers

    private Easy_LearnDbContext NewContext()
    {
        var options = new DbContextOptionsBuilder<Easy_LearnDbContext>()
            .UseSqlite(_connection)
            .Options;
        return new Easy_LearnDbContext(options);
    }

    private async Task<T> WithService<T>(Func<AuthTokenService, Task<T>> action)
    {
        using var context = NewContext();
        var service = new AuthTokenService(
            _tokenFactory,
            new UnitOfWork(context, _time),
            _userManager.Object,
            _configuration,
            _time);
        return await action(service);
    }

    private async Task WithService(Func<AuthTokenService, Task> action)
    {
        using var context = NewContext();
        var service = new AuthTokenService(
            _tokenFactory,
            new UnitOfWork(context, _time),
            _userManager.Object,
            _configuration,
            _time);
        await action(service);
    }
}

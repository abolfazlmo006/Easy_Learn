using Easy_Learn.Application.Common;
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
/// Rotation races on a real SQLite file (separate connections, so the operations can
/// genuinely overlap). A rotation that loses the optimistic-concurrency check must not
/// leave an unrevoked successor behind, and a family revocation must win even against
/// a rotation that already loaded its successor row.
/// </summary>
public sealed class RefreshTokenConcurrencyTests : IDisposable
{
    private readonly string _databasePath;
    private readonly UserEntity _user;
    private readonly Mock<IUserAccountManager> _userManager = new();
    private readonly IConfiguration _configuration;

    public RefreshTokenConcurrencyTests()
    {
        _databasePath = Path.Combine(Path.GetTempPath(), $"easy_learn_refresh_{Guid.NewGuid():N}.db");

        using (var context = NewContext())
        {
            context.Database.EnsureCreated();
            _user = new UserEntity
            {
                UserName = "race-user",
                NormalizedUserName = "RACE-USER",
                Email = "race@example.com",
                NormalizedEmail = "RACE@EXAMPLE.COM",
                Full_Name = "Race User"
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
        SqliteConnection.ClearAllPools();
        if (File.Exists(_databasePath))
        {
            File.Delete(_databasePath);
        }
    }

    [Fact]
    public async Task ConcurrentRotationsOfTheSameToken_OnlyOneSucceeds_AndLeaveNoActiveSuccessor()
    {
        var issued = await IssueAsync();

        var (gatedManager, started, release) = GatedManager();
        using var firstContext = NewContext();
        using var secondContext = NewContext();
        var firstService = CreateService(firstContext, gatedManager.Object);
        var secondService = CreateService(secondContext, _userManager.Object);

        // The first rotation has loaded the token and is held before its UPDATE; the
        // second one rotates and commits in the meantime.
        var first = firstService.RefreshAsync(issued.RefreshToken);
        await started;
        var second = await secondService.RefreshAsync(issued.RefreshToken);

        release();
        var firstResult = await first;

        new[] { firstResult, second }.Count(result => result is not null)
            .Should().Be(1, "a single token can rotate exactly once");

        using var verify = NewContext();
        var rows = await verify.RefreshTokens.ToListAsync();
        rows.Should().HaveCount(2);
        rows.Should().OnlyContain(row => row.RevokedAt != null,
            "the loser must revoke the successor the winner created");
    }

    [Fact]
    public async Task ReuseDetection_RevokesTheFamily_EvenWhenARotationIsInFlight()
    {
        var issued = await IssueAsync();
        var rotated = await RotateAsync(issued.RefreshToken);

        var (gatedManager, started, release) = GatedManager();
        using var inFlightContext = NewContext();
        var inFlight = CreateService(inFlightContext, gatedManager.Object)
            .RefreshAsync(rotated!.RefreshToken);
        await started;

        // Replay the consumed token while the rotation above sits between its read and
        // its write: reuse detection revokes the whole family.
        using (var reuseContext = NewContext())
        {
            var reuse = await CreateService(reuseContext, _userManager.Object)
                .RefreshAsync(issued.RefreshToken);
            reuse.Should().BeNull();
        }

        release();
        var inFlightResult = await inFlight;

        inFlightResult.Should().BeNull(
            "its UPDATE must lose against the Version bumped by the family revocation");

        using var verify = NewContext();
        var rows = await verify.RefreshTokens.ToListAsync();
        rows.Should().OnlyContain(row => row.RevokedAt != null,
            "no rotation may resurrect a revoked family");
        rows.Should().OnlyContain(row => row.Version >= 1);
    }

    // -------------------------------------------------------------------- helpers

    private Easy_LearnDbContext NewContext()
    {
        var options = new DbContextOptionsBuilder<Easy_LearnDbContext>()
            .UseSqlite($"Data Source={_databasePath};Default Timeout=30")
            .Options;
        return new Easy_LearnDbContext(options);
    }

    private AuthTokenService CreateService(Easy_LearnDbContext context, IUserAccountManager userManager)
    {
        return new AuthTokenService(
            new CountingTokenFactory(),
            new UnitOfWork(context, TimeProvider.System),
            userManager,
            _configuration,
            TimeProvider.System);
    }

    private async Task<AuthTokens> IssueAsync()
    {
        using var context = NewContext();
        return await CreateService(context, _userManager.Object).IssueAsync(_user, ["User"]);
    }

    private async Task<AuthTokens?> RotateAsync(string refreshToken)
    {
        using var context = NewContext();
        return await CreateService(context, _userManager.Object).RefreshAsync(refreshToken);
    }

    /// <summary>
    /// A user manager whose role lookup blocks after the refresh token has been loaded,
    /// so a test can interleave another operation before the rotation writes.
    /// </summary>
    private (Mock<IUserAccountManager> Manager, Task Started, Action Release) GatedManager()
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var manager = new Mock<IUserAccountManager>();
        manager.Setup(m => m.FindByIdAsync(_user.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_user);
        manager.Setup(m => m.GetRolesAsync(It.IsAny<UserEntity>(), It.IsAny<CancellationToken>()))
            .Returns(async () =>
            {
                started.TrySetResult();
                await release.Task;
                return (IList<string>)new List<string> { "User" };
            });

        return (manager, started.Task, () => release.TrySetResult());
    }

    private sealed class CountingTokenFactory : ITokenFactory
    {
        private int _count;

        public string Create(UserEntity user, IEnumerable<string> roles) =>
            $"access-{Interlocked.Increment(ref _count)}";
    }
}

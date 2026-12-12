using System.Security.Claims;
using Easy_Learn.Application.Common;
using Easy_Learn.Application.Contracts;
using Easy_Learn.Domain.Entities;
using Easy_Learn.Infrastructure.Persistence;
using Easy_Learn.Infrastructure.Services;
using Easy_learn.WebApi.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace Easy_Learn.WebApi.Tests;

/// <summary>
/// The current caller is resolved once per scope: the second accessor call must not
/// query again, and a lookup of a different user must never be served from that cache.
/// </summary>
public sealed class CurrentUserCachingTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly Easy_LearnDbContext _context;
    private readonly CountingCommandInterceptor _counter = new();
    private readonly UserAccountManager _accountManager;
    private readonly HttpContextAccessor _accessor;

    public CurrentUserCachingTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        _connection.Open();

        var options = new DbContextOptionsBuilder<Easy_LearnDbContext>()
            .UseSqlite(_connection)
            .AddInterceptors(_counter)
            .Options;
        _context = new Easy_LearnDbContext(options);
        _context.Database.EnsureCreated();
        _context.Users.AddRange(NewUser("alice"), NewUser("bob"));
        _context.SaveChanges();

        var store = new UserStore<UserEntity>(_context);
        var userManager = new UserManager<UserEntity>(
            store,
            Options.Create(new IdentityOptions()),
            new PasswordHasher<UserEntity>(),
            Array.Empty<IUserValidator<UserEntity>>(),
            Array.Empty<IPasswordValidator<UserEntity>>(),
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            null!,
            NullLogger<UserManager<UserEntity>>.Instance);
        var signInManager = new SignInManager<UserEntity>(
            userManager,
            Mock.Of<IHttpContextAccessor>(),
            Mock.Of<IUserClaimsPrincipalFactory<UserEntity>>(),
            Options.Create(new IdentityOptions()),
            NullLogger<SignInManager<UserEntity>>.Instance,
            Mock.Of<Microsoft.AspNetCore.Authentication.IAuthenticationSchemeProvider>(),
            new DefaultUserConfirmation<UserEntity>());
        _accountManager = new UserAccountManager(userManager, signInManager);

        _accessor = new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(
                    new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, "alice") }, "Test"))
            }
        };
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public async Task GetUserAsync_TwiceInOneScope_QueriesOnce()
    {
        var currentUser = new CurrentUser(_accessor, _accountManager);

        _counter.Reset();
        var first = await currentUser.GetUserAsync();
        var second = await currentUser.GetUserAsync();

        first.Should().NotBeNull();
        first!.UserName.Should().Be("alice");
        second.Should().BeSameAs(first);
        _counter.SelectCount.Should().Be(1, "the caller is cached for the lifetime of the scope");
    }

    [Fact]
    public async Task ANewScope_ResolvesTheCallerAgain()
    {
        await new CurrentUser(_accessor, _accountManager).GetUserAsync();

        _counter.Reset();
        var fromNewScope = await new CurrentUser(_accessor, _accountManager).GetUserAsync();

        fromNewScope!.UserName.Should().Be("alice");
        _counter.SelectCount.Should().Be(1, "the cache lives and dies with the scope");
    }

    [Fact]
    public async Task DifferentUserLookup_IsNotServedFromTheCache()
    {
        var currentUser = new CurrentUser(_accessor, _accountManager);
        await currentUser.GetUserAsync();

        _counter.Reset();
        var first = await _accountManager.FindByNameAsync("bob");
        var second = await _accountManager.FindByNameAsync("bob");

        first!.UserName.Should().Be("bob");
        second.Should().NotBeNull();
        _counter.SelectCount.Should().Be(2, "only the current caller is cached; an explicit name always queries");
    }

    [Fact]
    public async Task FindUserAsync_ForTheCaller_UsesTheScopedCache()
    {
        var alice = NewUser("alice");
        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(c => c.UserName).Returns("alice");
        currentUser.Setup(c => c.GetUserAsync(It.IsAny<CancellationToken>())).ReturnsAsync(alice);
        var accountManager = new Mock<IUserAccountManager>();

        var resolved = await currentUser.Object.FindUserAsync(accountManager.Object, "alice");

        resolved.Should().BeSameAs(alice);
        accountManager.Verify(
            m => m.FindByNameAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task FindUserAsync_ForAnotherUser_UsesTheExplicitName()
    {
        var bob = NewUser("bob");
        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(c => c.UserName).Returns("alice");
        var accountManager = new Mock<IUserAccountManager>();
        accountManager
            .Setup(m => m.FindByNameAsync("bob", It.IsAny<CancellationToken>()))
            .ReturnsAsync(bob);

        var resolved = await currentUser.Object.FindUserAsync(accountManager.Object, "bob");

        resolved.Should().BeSameAs(bob);
        currentUser.Verify(c => c.GetUserAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    private static UserEntity NewUser(string userName) => new()
    {
        UserName = userName,
        NormalizedUserName = userName.ToUpperInvariant(),
        Email = $"{userName}@example.com",
        NormalizedEmail = $"{userName}@example.com".ToUpperInvariant(),
        Full_Name = userName,
        EmailConfirmed = true
    };
}

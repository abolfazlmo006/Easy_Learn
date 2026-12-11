using Easy_Learn.Application.Contracts;
using Easy_Learn.Application.Services;
using Easy_Learn.Domain.Entities;
using Easy_Learn.Infrastructure.Persistence;
using Easy_Learn.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace Easy_Learn.WebApi.Tests;

/// <summary>
/// Characterization of <see cref="NotificationService.Broadcast"/>: one notification per
/// matching user, the same audience semantics (everyone / one role, soft-deleted users
/// excluded) as the old id-loading implementation, and the same created count returned.
/// </summary>
public sealed class NotificationBroadcastTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly Easy_LearnDbContext _context;
    private readonly UnitOfWork _unitOfWork;

    public NotificationBroadcastTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        _connection.Open();

        var options = new DbContextOptionsBuilder<Easy_LearnDbContext>()
            .UseSqlite(_connection)
            .Options;
        _context = new Easy_LearnDbContext(options);
        _context.Database.EnsureCreated();
        _unitOfWork = new UnitOfWork(_context, TimeProvider.System);
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public async Task Broadcast_ToEveryone_CreatesOneRowPerActiveUserWithTheGivenFields()
    {
        var alice = AddUser("alice");
        var bob = AddUser("bob");
        AddUser("deleted", deleted: true);
        await _context.SaveChangesAsync();

        var before = DateTime.UtcNow;
        var count = await CreateService().Broadcast("Title", "Message", "all");
        var after = DateTime.UtcNow;

        count.Should().Be(2);
        var rows = await _context.Notifications.AsNoTracking().ToListAsync();
        rows.Select(r => r.UserId).Should().BeEquivalentTo(new[] { alice.Id, bob.Id });
        rows.Should().OnlyContain(r =>
            r.Title == "Title" &&
            r.Message == "Message" &&
            r.DateTime >= before && r.DateTime <= after);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("all")]
    public async Task Broadcast_WithBlankOrAllAudience_TargetsEveryone(string audience)
    {
        AddUser("alice");
        AddUser("bob");
        await _context.SaveChangesAsync();

        var count = await CreateService().Broadcast("Title", "Message", audience);

        count.Should().Be(2);
        (await _context.Notifications.CountAsync()).Should().Be(2);
    }

    [Fact]
    public async Task Broadcast_ToRole_CreatesOneRowPerActiveUserInThatRoleOnly()
    {
        var teacher = AddUser("teacher");
        var deletedTeacher = AddUser("deleted-teacher", deleted: true);
        var student = AddUser("student");
        AddUser("no-role");

        var teacherRole = AddRole("Teacher");
        var userRole = AddRole("User");
        Assign(teacher, teacherRole);
        Assign(deletedTeacher, teacherRole);
        Assign(student, userRole);
        await _context.SaveChangesAsync();

        var count = await CreateService().Broadcast("Title", "Message", "Teacher");

        count.Should().Be(1);
        var rows = await _context.Notifications.AsNoTracking().ToListAsync();
        rows.Select(r => r.UserId).Should().Equal(teacher.Id);
    }

    [Fact]
    public async Task Broadcast_ToRole_MatchesRoleNameCaseInsensitively()
    {
        var teacher = AddUser("teacher");
        var teacherRole = AddRole("Teacher");
        Assign(teacher, teacherRole);
        await _context.SaveChangesAsync();

        var count = await CreateService().Broadcast("Title", "Message", "teacher");

        count.Should().Be(1);
        (await _context.Notifications.SingleAsync()).UserId.Should().Be(teacher.Id);
    }

    [Fact]
    public async Task Broadcast_ToRoleWithoutMembers_ReturnsZero()
    {
        AddUser("alice");
        AddRole("Teacher");
        await _context.SaveChangesAsync();

        var count = await CreateService().Broadcast("Title", "Message", "Teacher");

        count.Should().Be(0);
        (await _context.Notifications.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Broadcast_ToUnknownRole_ReturnsZero()
    {
        AddUser("alice");
        await _context.SaveChangesAsync();

        var count = await CreateService().Broadcast("Title", "Message", "Missing");

        count.Should().Be(0);
        (await _context.Notifications.CountAsync()).Should().Be(0);
    }

    private NotificationService CreateService()
        => new(Mock.Of<IUserAccountManager>(), _unitOfWork, Mock.Of<ICurrentUser>());

    private UserEntity AddUser(string userName, bool deleted = false)
    {
        var user = new UserEntity
        {
            UserName = userName,
            NormalizedUserName = userName.ToUpperInvariant(),
            Email = $"{userName}@example.com",
            NormalizedEmail = $"{userName}@example.com".ToUpperInvariant(),
            Full_Name = userName,
            EmailConfirmed = true,
            IsDeleted = deleted
        };
        _context.Users.Add(user);
        return user;
    }

    private IdentityRole AddRole(string name)
    {
        var role = new IdentityRole(name) { NormalizedName = name.ToUpperInvariant() };
        _context.Roles.Add(role);
        return role;
    }

    private void Assign(UserEntity user, IdentityRole role)
        => _context.UserRoles.Add(new IdentityUserRole<string> { UserId = user.Id, RoleId = role.Id });
}

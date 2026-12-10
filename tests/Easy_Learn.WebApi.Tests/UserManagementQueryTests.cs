using Easy_Learn.Infrastructure.Persistence;
using Easy_Learn.Domain.Entities;
using Easy_Learn.Infrastructure.Repositories.Queries;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Easy_Learn.WebApi.Tests;

/// <summary>
/// The user-management list filters moved out of the service into
/// <see cref="UserManagementQuery"/>; these tests pin the behaviour on a real
/// (SQLite) query provider, including the admin screen's soft-delete rule.
/// </summary>
public sealed class UserManagementQueryTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly Easy_LearnDbContext _context;
    private readonly UserManagementQuery _query;

    public UserManagementQueryTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        _connection.Open();

        var options = new DbContextOptionsBuilder<Easy_LearnDbContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new Easy_LearnDbContext(options);
        _context.Database.EnsureCreated();
        _query = new UserManagementQuery(_context);

        _context.Users.AddRange(
            new UserEntity { Id = "u1", UserName = "alice", Full_Name = "Alice A", Email = "alice@test.local", EmailConfirmed = true },
            new UserEntity { Id = "u2", UserName = "bob", Full_Name = "Bob B", Email = "bob@test.local", EmailConfirmed = false },
            new UserEntity { Id = "u3", UserName = "carol", Full_Name = "Carol C", Email = "carol@test.local", IsDeleted = true });
        _context.SaveChanges();
        _context.ChangeTracker.Clear();
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public async Task GetPaged_IncludesSoftDeletedUsers()
    {
        var page = await _query.GetPaged(1, 10, null!, "all", null!);

        page.TotalCount.Should().Be(3);
        page.Items.Should().Contain(u => u.UserName == "carol" && u.IsDeleted);
    }

    [Fact]
    public async Task GetPaged_SearchMatchesUserNameFullNameOrEmail()
    {
        var page = await _query.GetPaged(1, 10, "ali", "all", null!);

        page.Items.Should().ContainSingle(u => u.UserName == "alice");
    }

    [Fact]
    public async Task GetPaged_StatusFilter_KeepsUnconfirmedOnly()
    {
        var page = await _query.GetPaged(1, 10, null!, "all", "unconfirmed");

        page.Items.Should().ContainSingle(u => u.UserName == "bob");
    }
}

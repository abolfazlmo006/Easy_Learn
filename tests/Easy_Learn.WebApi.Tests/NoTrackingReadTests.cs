using Easy_Learn.Infrastructure.Persistence;
using Easy_Learn.Domain.Entities;
using Easy_Learn.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Easy_Learn.WebApi.Tests;

/// <summary>
/// Proves a repository read path returns untracked entities: after the call the
/// context's change tracker is empty, so a later SaveChanges cannot accidentally
/// persist an edit made to a value that was only meant to be displayed.
/// </summary>
public sealed class NoTrackingReadTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly Easy_LearnDbContext _context;

    public NoTrackingReadTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        _connection.Open();

        var options = new DbContextOptionsBuilder<Easy_LearnDbContext>()
            .UseSqlite(_connection)
            .Options;
        _context = new Easy_LearnDbContext(options);
        _context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public async Task CategoryList_ReadPath_DoesNotTrackEntities()
    {
        _context.Categories.Add(new CategoryEntity { Title = "programming", Description = "Courses about code" });
        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();

        var repository = new CategoryRepository(_context);
        var categories = await repository.GetAll();

        categories.Should().ContainSingle(c => c.Title == "programming");
        _context.ChangeTracker.Entries().Should().BeEmpty();
    }
}

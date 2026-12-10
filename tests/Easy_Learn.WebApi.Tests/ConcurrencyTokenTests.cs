using Easy_Learn.Infrastructure.Persistence;
using Easy_Learn.Domain.Entities;
using Easy_learn.WebApi.Middleware;
using Easy_learn.WebApi.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text.Json;

namespace Easy_Learn.WebApi.Tests;

/// <summary>
/// Proves optimistic concurrency on SQLite (there is no SQL Server in CI) and the
/// API's 409 mapping. The token is a plain int concurrency column, so SQLite enforces
/// exactly the same UPDATE ... WHERE Version = @original behaviour as SQL Server.
/// </summary>
public sealed class ConcurrencyTokenTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly Easy_LearnDbContext _context;

    public ConcurrencyTokenTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        _connection.Open();

        _context = NewContext();
        _context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    // ------------------------------------------------------------------ metadata

    [Theory]
    [InlineData(typeof(CourseEntity))]
    [InlineData(typeof(OrderEntity))]
    [InlineData(typeof(UserEntity))]
    public void MutableAggregates_DeclareVersionAsConcurrencyToken(Type entityType)
    {
        var property = _context.Model.FindEntityType(entityType)!
            .FindProperty(nameof(IVersionedEntity.Version));

        property.Should().NotBeNull();
        property!.IsConcurrencyToken.Should().BeTrue();
    }

    // -------------------------------------------------------------- real database

    [Fact]
    public async Task Update_IncrementsVersion()
    {
        var user = await SeedUserAsync();

        _context.ChangeTracker.Clear();
        var tracked = await _context.Users.SingleAsync(u => u.Id == user.Id);
        tracked.Full_Name = "changed";
        await _context.SaveChangesAsync();

        tracked.Version.Should().Be(1);
        (await _context.Users.IgnoreQueryFilters().SingleAsync(u => u.Id == user.Id))
            .Version.Should().Be(1);
    }

    [Fact]
    public async Task StaleUpdate_ThrowsDbUpdateConcurrencyException()
    {
        var user = await SeedUserAsync();

        using var first = NewContext();
        using var second = NewContext();
        var firstCopy = await first.Users.SingleAsync(u => u.Id == user.Id);
        var secondCopy = await second.Users.SingleAsync(u => u.Id == user.Id);

        // First editor wins and bumps the stored version.
        firstCopy.Full_Name = "first editor";
        await first.SaveChangesAsync();

        // Second editor still holds the old version: its UPDATE matches zero rows.
        secondCopy.Full_Name = "second editor";
        var act = () => second.SaveChangesAsync();

        await act.Should().ThrowAsync<DbUpdateConcurrencyException>();

        // The winner's change is preserved: no lost update. (Fresh context: _context
        // still tracks the entity from seeding, so it would return the old value.)
        using var verify = NewContext();
        (await verify.Users.IgnoreQueryFilters().SingleAsync(u => u.Id == user.Id))
            .Full_Name.Should().Be("first editor");
    }

    // -------------------------------------------------------------------- 409 map

    [Fact]
    public async Task ConcurrencyException_IsMappedTo409ProblemDetails_WithoutAuditLog()
    {
        var queue = new AuditQueue();
        var handler = new AuditExceptionHandler(queue, NullLogger<AuditExceptionHandler>.Instance);

        var httpContext = new DefaultHttpContext();
        httpContext.Response.Body = new MemoryStream();

        var handled = await handler.TryHandleAsync(
            httpContext, new DbUpdateConcurrencyException("stale write"), CancellationToken.None);

        handled.Should().BeTrue();
        httpContext.Response.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        httpContext.Response.ContentType.Should().Be("application/problem+json");

        httpContext.Response.Body.Position = 0;
        using var document = JsonDocument.Parse(httpContext.Response.Body);
        var problem = document.RootElement;
        problem.GetProperty("status").GetInt32().Should().Be(409);
        problem.GetProperty("title").GetString().Should().Contain("تغییر کرده");
        problem.GetProperty("detail").GetString().Should().Contain("تغییر کرده");
        problem.GetProperty("traceId").GetString().Should().NotBeNullOrWhiteSpace();

        // The 409 path must not write an AuditLog error entry.
        queue.Reader.TryRead(out _).Should().BeFalse();
    }

    [Fact]
    public async Task UnexpectedException_Returns500ProblemDetails_AndQueuesAudit()
    {
        var queue = new AuditQueue();
        var handler = new AuditExceptionHandler(queue, NullLogger<AuditExceptionHandler>.Instance);

        var httpContext = new DefaultHttpContext();
        httpContext.Response.Body = new MemoryStream();

        var handled = await handler.TryHandleAsync(
            httpContext, new InvalidOperationException("boom password=hunter2"), CancellationToken.None);

        handled.Should().BeTrue();
        httpContext.Response.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
        httpContext.Response.ContentType.Should().Be("application/problem+json");

        httpContext.Response.Body.Position = 0;
        using var document = JsonDocument.Parse(httpContext.Response.Body);
        var problem = document.RootElement;
        problem.GetProperty("status").GetInt32().Should().Be(500);
        problem.GetProperty("detail").GetString().Should().NotContain("boom");

        queue.Reader.TryRead(out var entry).Should().BeTrue();
        entry!.Source.Should().Be("API");
        entry.Description.Should().Contain("500").And.NotContain("hunter2");
        entry.Details.Should().NotContain("hunter2");
    }

    // ------------------------------------------------------------------- helpers

    private Easy_LearnDbContext NewContext()
    {
        var options = new DbContextOptionsBuilder<Easy_LearnDbContext>()
            .UseSqlite(_connection)
            .Options;
        return new Easy_LearnDbContext(options);
    }

    private async Task<UserEntity> SeedUserAsync()
    {
        var user = new UserEntity
        {
            UserName = "concurrent-user",
            NormalizedUserName = "CONCURRENT-USER",
            Email = "concurrent@example.com",
            NormalizedEmail = "CONCURRENT@EXAMPLE.COM",
            Full_Name = "original"
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();
        return user;
    }
}

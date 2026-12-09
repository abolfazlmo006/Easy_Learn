using Easy_Learn.Data;
using Easy_Learn.Domain.Entities;
using Easy_learn.WebApi.Middleware;
using Easy_learn.WebApi.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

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
    public async Task ConcurrencyException_IsMappedTo409_WithoutAuditLog()
    {
        // Strict: the 409 path must not write an AuditLog error entry.
        var audit = new Mock<IAuditService>(MockBehavior.Strict);
        var middleware = new AuditExceptionMiddleware(
            _ => throw new DbUpdateConcurrencyException("stale write"),
            NullLogger<AuditExceptionMiddleware>.Instance);

        var httpContext = new DefaultHttpContext();
        httpContext.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(httpContext, audit.Object);

        httpContext.Response.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        httpContext.Response.ContentType.Should().Be("application/json");

        httpContext.Response.Body.Position = 0;
        var body = await new StreamReader(httpContext.Response.Body).ReadToEndAsync();
        body.Should().Contain("تغییر کرده");
    }

    [Fact]
    public async Task UnexpectedException_StillReturns500_AndIsAudited()
    {
        var audit = new Mock<IAuditService>();
        var middleware = new AuditExceptionMiddleware(
            _ => throw new InvalidOperationException("boom"),
            NullLogger<AuditExceptionMiddleware>.Instance);

        var httpContext = new DefaultHttpContext();
        httpContext.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(httpContext, audit.Object);

        httpContext.Response.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
        audit.Verify(a => a.LogErrorAsync(
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<string>(), It.IsAny<string>()), Times.Once);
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

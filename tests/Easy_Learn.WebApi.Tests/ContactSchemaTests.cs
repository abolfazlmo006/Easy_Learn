using Easy_Learn.Application.Contracts.Repositories;
using Easy_Learn.Domain.Entities;
using Easy_Learn.Domain.Enums;
using Easy_Learn.Infrastructure.Persistence;
using Easy_Learn.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Easy_Learn.WebApi.Tests;

public sealed class ContactSchemaTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<Easy_LearnDbContext> _options;

    public ContactSchemaTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        _connection.Open();

        _options = new DbContextOptionsBuilder<Easy_LearnDbContext>()
            .UseSqlite(_connection)
            .Options;

        using var db = new Easy_LearnDbContext(_options);
        db.Database.EnsureCreated();
    }

    [Fact]
    public async Task ContactMessages_PersistsStringStatus_SoftDeletesAndFiltersPagedResults()
    {
        int aliId;
        using (var db = new Easy_LearnDbContext(_options))
        {
            var ali = new ContactMessageEntity
            {
                FullName = "Ali Rezaei",
                Email = "ali@example.com",
                Phone = "09121234567",
                Subject = "Course Question",
                Message = "Hello, I have a question about the C# course.",
                Status = ContactMessageStatus.New,
                CreatedAt = new DateTime(2026, 12, 20, 10, 0, 0, DateTimeKind.Utc)
            };
            var sara = new ContactMessageEntity
            {
                FullName = "Sara Ahmadi",
                Email = "sara@example.com",
                Subject = "Payment Help",
                Message = "Need help with my recent order payment.",
                Status = ContactMessageStatus.Read,
                CreatedAt = new DateTime(2026, 12, 21, 10, 0, 0, DateTimeKind.Utc),
                ReadAt = new DateTime(2026, 12, 21, 11, 0, 0, DateTimeKind.Utc)
            };
            var reza = new ContactMessageEntity
            {
                FullName = "Reza Karimi",
                Email = "reza@example.com",
                Subject = "Partnership",
                Message = "Interested in collaborating on a workshop.",
                Status = ContactMessageStatus.Replied,
                CreatedAt = new DateTime(2026, 12, 22, 10, 0, 0, DateTimeKind.Utc),
                ReadAt = new DateTime(2026, 12, 22, 11, 0, 0, DateTimeKind.Utc),
                RepliedAt = new DateTime(2026, 12, 22, 12, 0, 0, DateTimeKind.Utc),
                AdminReply = "Thanks for reaching out!",
                RepliedBy = "admin"
            };

            db.ContactMessages.AddRange(ali, sara, reza);
            await db.SaveChangesAsync();
            aliId = ali.Id;
        }

        using (var db = new Easy_LearnDbContext(_options))
        {
            IContactMessageRepository repo = new ContactMessageRepository(db);

            // Filter by status
            var newOnly = await repo.GetPagedAsync(1, 10, search: null, status: ContactMessageStatus.New);
            newOnly.TotalCount.Should().Be(1);
            newOnly.Items.Should().ContainSingle();
            newOnly.Items[0].FullName.Should().Be("Ali Rezaei");
            newOnly.Items[0].Status.Should().Be("New");

            // Filter by search
            var searchSara = await repo.GetPagedAsync(1, 10, search: "Sara", status: null);
            searchSara.TotalCount.Should().Be(1);
            searchSara.Items[0].FullName.Should().Be("Sara Ahmadi");

            // Ordering newest first
            var all = await repo.GetPagedAsync(1, 10, search: null, status: null);
            all.TotalCount.Should().Be(3);
            all.Items.Select(x => x.FullName).Should().ContainInOrder("Reza Karimi", "Sara Ahmadi", "Ali Rezaei");

            // Soft delete via repository + SaveChanges
            var uow = new UnitOfWork(db, TimeProvider.System);
            await uow.ContactMessage.Delete(aliId);
            await uow.SaveChangesAsync();
        }

        using (var db = new Easy_LearnDbContext(_options))
        {
            (await db.ContactMessages.CountAsync()).Should().Be(2);
            var deleted = await db.ContactMessages
                .IgnoreQueryFilters()
                .SingleAsync(c => c.Id == aliId);
            deleted.IsDeleted.Should().BeTrue();
            deleted.DeletedAt.Should().NotBeNull();
        }
    }

    [Theory]
    [InlineData("New", ContactMessageStatus.New)]
    [InlineData("read", ContactMessageStatus.Read)]
    [InlineData("Replied", ContactMessageStatus.Replied)]
    [InlineData("unknown", ContactMessageStatus.New)]
    [InlineData(null, ContactMessageStatus.New)]
    public void ContactMessageStatus_FromString_ParsesSafely(string? raw, ContactMessageStatus expected)
    {
        ContactMessageStatusExtensions.FromString(raw).Should().Be(expected);
    }

    [Theory]
    [InlineData("New", true, ContactMessageStatus.New)]
    [InlineData("read", true, ContactMessageStatus.Read)]
    [InlineData("REPLIED", true, ContactMessageStatus.Replied)]
    [InlineData("invalid", false, ContactMessageStatus.New)]
    [InlineData("", false, ContactMessageStatus.New)]
    [InlineData(null, false, ContactMessageStatus.New)]
    public void ContactMessageStatus_TryParseFilter_IsStrict(string? raw, bool expectedResult, ContactMessageStatus expectedStatus)
    {
        var ok = ContactMessageStatusExtensions.TryParseFilter(raw, out var status);
        ok.Should().Be(expectedResult);
        if (expectedResult)
        {
            status.Should().Be(expectedStatus);
        }
    }

    public void Dispose()
    {
        _connection.Dispose();
    }
}

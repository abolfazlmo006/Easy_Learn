using Easy_Learn.Application.Common;
using Easy_Learn.Application.Contracts;
using Easy_Learn.Domain.Entities;
using Easy_Learn.Domain.Enums;
using Easy_Learn.Infrastructure.Persistence;
using Easy_Learn.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Moq;

namespace Easy_Learn.WebApi.Tests;

/// <summary>
/// Proves the order purchase is one atomic commit: every line is validated before
/// anything is staged, and a single SaveChanges persists the paid state together
/// with all enrollments (or nothing at all).
/// </summary>
public sealed class OrderServicePurchaseTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly SaveChangesCounter _counter = new();
    private readonly Easy_LearnDbContext _context;
    private readonly UnitOfWork _unitOfWork;
    private readonly Mock<IUserAccountManager> _userManager = new();

    public OrderServicePurchaseTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        _connection.Open();

        var options = new DbContextOptionsBuilder<Easy_LearnDbContext>()
            .UseSqlite(_connection)
            .AddInterceptors(_counter)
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
    public async Task Buy_WithOneAlreadyOwnedCourse_PersistsNothing()
    {
        var (user, courses, order) = await SeedOrderAsync(ownedIndex: 1);
        _userManager
            .Setup(m => m.FindByNameAsync(user.UserName!, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        var service = new OrderService(_unitOfWork, _userManager.Object, Mock.Of<ICurrentUser>());

        _counter.Count = 0;
        var response = await service.Buy(user.UserName!);

        response.SuccessFul.Should().BeFalse();
        response.ErrorType.Should().Be(ResponseErrorType.Conflict);
        _counter.Count.Should().Be(0, "validation must fail before anything is written");

        using var verify = NewContext();
        var storedOrder = await verify.Orders.SingleAsync(o => o.Id == order.Id);
        storedOrder.IsPaid.Should().BeFalse();
        storedOrder.BuyTime.Should().BeNull();

        var enrollments = await verify.CourseEntityUserEntities
            .Where(e => e.UserId == user.Id)
            .Select(e => e.CourseId)
            .ToListAsync();
        enrollments.Should().ContainSingle().Which.Should().Be(courses[1].Id,
            "the pre-existing enrollment is the only one, the valid course was not added");
        enrollments.Should().NotContain(courses[0].Id);
    }

    [Fact]
    public async Task Buy_WithAllValidCourses_CommitsEveryEnrollmentAndPaidStateOnce()
    {
        var (user, courses, order) = await SeedOrderAsync(ownedIndex: -1);
        _userManager
            .Setup(m => m.FindByNameAsync(user.UserName!, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        var service = new OrderService(_unitOfWork, _userManager.Object, Mock.Of<ICurrentUser>());

        _counter.Count = 0;
        var response = await service.Buy(user.UserName!);

        response.SuccessFul.Should().BeTrue();
        response.Message.Should().Be("عملیات با موفقیت انجام شد");
        _counter.Count.Should().Be(1, "the whole purchase is a single commit");

        using var verify = NewContext();
        var storedOrder = await verify.Orders.SingleAsync(o => o.Id == order.Id);
        storedOrder.IsPaid.Should().BeTrue();
        storedOrder.BuyTime.Should().NotBeNull();

        var enrollments = await verify.CourseEntityUserEntities
            .Where(e => e.UserId == user.Id)
            .Select(e => e.CourseId)
            .ToListAsync();
        enrollments.Should().BeEquivalentTo(courses.Select(c => c.Id));
    }

    private Easy_LearnDbContext NewContext()
    {
        var options = new DbContextOptionsBuilder<Easy_LearnDbContext>()
            .UseSqlite(_connection)
            .Options;
        return new Easy_LearnDbContext(options);
    }

    /// <summary>
    /// Seeds two purchasable courses, an unpaid order with one line per course, and
    /// (when <paramref name="ownedIndex"/> is set) an enrollment the user already owns.
    /// </summary>
    private async Task<(UserEntity User, List<CourseEntity> Courses, OrderEntity Order)> SeedOrderAsync(int ownedIndex)
    {
        var user = new UserEntity
        {
            UserName = "buyer",
            NormalizedUserName = "BUYER",
            Email = "buyer@example.com",
            NormalizedEmail = "BUYER@EXAMPLE.COM",
            Full_Name = "buyer"
        };
        _context.Users.Add(user);

        var teacher = new TeacherEntity { User = user };
        var category = new CategoryEntity { Title = "Category", Description = "desc" };
        _context.Teachers.Add(teacher);
        _context.Categories.Add(category);
        await _context.SaveChangesAsync();

        var courses = Enumerable.Range(0, 2).Select(i => new CourseEntity
        {
            Name = $"Course {i}",
            ShortDescription = "short",
            Description = "description",
            Price = 10m + i,
            CreateTime = DateTime.UtcNow,
            UpdateTime = DateTime.UtcNow,
            TeacherId = teacher.Id,
            CategoryId = category.Id,
            CourseLevel = "Beginner",
            Image = "image.png",
            RejectReason = string.Empty,
            Status = CourseStatus.Approved
        }).ToList();
        _context.Courses.AddRange(courses);
        await _context.SaveChangesAsync();

        if (ownedIndex >= 0)
        {
            _context.CourseEntityUserEntities.Add(new CourseEntityUserEntity
            {
                CourseId = courses[ownedIndex].Id,
                UserId = user.Id
            });
        }

        var order = new OrderEntity { UserId = user.Id, TotalPrice = 20m, IsPaid = false };
        _context.Orders.Add(order);
        await _context.SaveChangesAsync();

        _context.OrderDetails.AddRange(courses.Select(c => new OrderDetailEntity
        {
            OrderId = order.Id,
            CourseId = c.Id
        }));
        await _context.SaveChangesAsync();

        return (user, courses, order);
    }

    private sealed class SaveChangesCounter : SaveChangesInterceptor
    {
        public int Count { get; set; }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            Count++;
            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }
    }
}

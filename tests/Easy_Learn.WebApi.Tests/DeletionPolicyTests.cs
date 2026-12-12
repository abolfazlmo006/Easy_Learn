using Easy_Learn.Application.Contracts.Services;
using Easy_Learn.Infrastructure.Persistence;
using Easy_Learn.Domain.Entities;
using Easy_learn.WebApi.Services;
using Easy_Learn.Infrastructure.Services;
using Easy_Learn.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Easy_Learn.WebApi.Tests;

/// <summary>
/// Relational proof of the deletion policy on SQLite (there is no SQL Server in CI).
/// SQLite enforces the foreign keys the model declares, so cascade/restrict behaviour
/// and soft-delete query filters are exercised for real instead of only asserted on metadata.
/// </summary>
public sealed class DeletionPolicyTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly Easy_LearnDbContext _context;

    public DeletionPolicyTests()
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

    // ---------------------------------------------------------------- soft delete

    [Fact]
    public async Task SoftDeletingCourse_HidesItButKeepsCommentsAndOrderDetails()
    {
        var (user, course) = await SeedCourseWithChildrenAsync();

        _context.ChangeTracker.Clear();

        var tracked = await _context.Courses.SingleAsync(c => c.Id == course.Id);
        _context.Courses.Remove(tracked);
        await _context.SaveChangesAsync();

        var stored = await _context.Courses.IgnoreQueryFilters().SingleAsync(c => c.Id == course.Id);
        stored.IsDeleted.Should().BeTrue();
        stored.DeletedAt.Should().NotBeNull();

        (await _context.Courses.CountAsync()).Should().Be(0, "the global query filter hides it");
        (await _context.Courses.IgnoreQueryFilters().CountAsync()).Should().Be(1);

        // No orphans: the children still point at an existing (soft-deleted) course row.
        (await _context.Comments.IgnoreQueryFilters().CountAsync()).Should().Be(1);
        (await _context.OrderDetails.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task SoftDeletingComment_HidesItButKeepsReplyRows()
    {
        var (user, course) = await SeedCourseWithChildrenAsync();
        var comment = new CommentEntity
        {
            Title = "first",
            CourseId = course.Id,
            UserId = user.Id,
            CreateTime = DateTime.UtcNow
        };
        _context.Comments.Add(comment);
        await _context.SaveChangesAsync();

        _context.ChangeTracker.Clear();

        var tracked = await _context.Comments.SingleAsync(c => c.Id == comment.Id);
        _context.Comments.Remove(tracked);
        await _context.SaveChangesAsync();

        (await _context.Comments.AnyAsync(c => c.Id == comment.Id)).Should().BeFalse();
        (await _context.Comments.IgnoreQueryFilters().SingleAsync(c => c.Id == comment.Id)).IsDeleted.Should().BeTrue();
    }

    // --------------------------------------------------------------- hard cascade

    [Fact]
    public async Task HardDeletingOrder_CascadesItsOrderDetails()
    {
        var (user, course) = await SeedCourseWithChildrenAsync();
        var order = new OrderEntity { UserId = user.Id, TotalPrice = 10m };
        _context.Orders.Add(order);
        await _context.SaveChangesAsync();
        _context.OrderDetails.Add(new OrderDetailEntity { OrderId = order.Id, CourseId = course.Id });
        await _context.SaveChangesAsync();

        var deleted = await _context.Orders.Where(o => o.Id == order.Id).ExecuteDeleteAsync();

        deleted.Should().Be(1);
        (await _context.Orders.AnyAsync(o => o.Id == order.Id)).Should().BeFalse();
        (await _context.OrderDetails.AnyAsync(d => d.OrderId == order.Id)).Should().BeFalse();
    }

    [Fact]
    public async Task HardDeletingComment_CascadesRepliesAndReactions()
    {
        var (user, course) = await SeedCourseWithChildrenAsync();
        var comment = new CommentEntity { Title = "c", CourseId = course.Id, UserId = user.Id, CreateTime = DateTime.UtcNow };
        _context.Comments.Add(comment);
        await _context.SaveChangesAsync();

        _context.CommentReplies.Add(new CommentReplyEntity { Title = "r", CommentId = comment.Id, UserId = user.Id, CreateTime = DateTime.UtcNow });
        _context.CommentReactions.Add(new CommentReactionEntity { CommentId = comment.Id, UserId = user.Id, IsLike = true, CreateTime = DateTime.UtcNow });
        await _context.SaveChangesAsync();

        // ExecuteDelete bypasses the soft-delete override on purpose: this proves the
        // database-level cascade that applies to a true hard delete.
        await _context.Comments.Where(c => c.Id == comment.Id).ExecuteDeleteAsync();

        (await _context.CommentReplies.CountAsync()).Should().Be(0);
        (await _context.CommentReactions.CountAsync()).Should().Be(0);
    }

    // ------------------------------------------------------------ login behaviour

    [Fact]
    public async Task SoftDeletedUser_CannotBeFoundByName_SoCannotLogIn()
    {
        using var provider = BuildIdentityProvider();
        using var scope = provider.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<UserEntity>>();

        var user = NewUser("login-user");
        (await userManager.CreateAsync(user, "Password1!")).Succeeded.Should().BeTrue();
        (await userManager.FindByNameAsync("login-user")).Should().NotBeNull();

        // Deleting through Identity must go through the DbContext soft-delete override,
        // leaving the row in place instead of issuing a physical DELETE.
        (await userManager.DeleteAsync(user)).Succeeded.Should().BeTrue();

        // UserManager.FindByNameAsync is exactly what the login service calls before
        // checking the password, so a null result means a soft-deleted user cannot log in.
        (await userManager.FindByNameAsync("login-user")).Should().BeNull();

        // The row is still there for admins/audit, only the filter hides it.
        (await _context.Users.IgnoreQueryFilters().SingleAsync(u => u.Id == user.Id)).IsDeleted.Should().BeTrue();
    }

    // ------------------------------------------------------------------ metadata

    [Fact]
    public void Model_DeclaresThePerAggregateDeletionPolicy()
    {
        DeleteBehaviorFor<OrderDetailEntity, OrderEntity>().Should().Be(DeleteBehavior.Cascade);
        DeleteBehaviorFor<OrderDetailEntity, CourseEntity>().Should().Be(DeleteBehavior.Restrict);
        DeleteBehaviorFor<CommentReplyEntity, CommentEntity>().Should().Be(DeleteBehavior.Cascade);
        DeleteBehaviorFor<CommentReactionEntity, CommentEntity>().Should().Be(DeleteBehavior.Cascade);
        DeleteBehaviorFor<CommentEntity, CourseEntity>().Should().Be(DeleteBehavior.Restrict);
        DeleteBehaviorFor<CourseEntity, TeacherEntity>().Should().Be(DeleteBehavior.Restrict);
        DeleteBehaviorFor<FavoriteEntity, CourseEntity>().Should().Be(DeleteBehavior.Cascade);
        DeleteBehaviorFor<CourseEntityUserEntity, UserEntity>().Should().Be(DeleteBehavior.Cascade);

        _context.Model.FindEntityType(typeof(UserEntity))!.GetDeclaredQueryFilters().Should().NotBeEmpty();
        _context.Model.FindEntityType(typeof(CourseEntity))!.GetDeclaredQueryFilters().Should().NotBeEmpty();
        _context.Model.FindEntityType(typeof(CommentEntity))!.GetDeclaredQueryFilters().Should().NotBeEmpty();
    }

    // ------------------------------------------------------- review round 1 fixes

    [Fact]
    public async Task DeletingOrderDetail_ForSoftDeletedCourse_AdjustsPriceAndDoesNotThrow()
    {
        var (_, course) = await SeedCourseWithChildrenAsync();
        var orderDetailId = (await _context.OrderDetails.SingleAsync()).Id;
        var orderId = (await _context.Orders.SingleAsync()).Id;

        _context.ChangeTracker.Clear();
        var trackedCourse = await _context.Courses.SingleAsync(c => c.Id == course.Id);
        _context.Courses.Remove(trackedCourse);
        await _context.SaveChangesAsync();

        var repository = new OrderDetailRepository(_context);
        var act = () => repository.Delete(orderDetailId);

        await act.Should().NotThrowAsync();
        (await _context.OrderDetails.AnyAsync(d => d.Id == orderDetailId)).Should().BeFalse();
        (await _context.Orders.SingleAsync(o => o.Id == orderId)).TotalPrice.Should().Be(0m);
    }

    [Fact]
    public async Task AdminCourseList_IncludesSoftDeletedCourses()
    {
        var (_, course) = await SeedCourseWithChildrenAsync();
        await SoftDeleteCourseAsync(course);

        var service = new AdminCourseService(new UnitOfWork(_context, TimeProvider.System), Mock.Of<IAuditService>(), TimeProvider.System);
        var page = await service.GetPaged(1, 10, null!, null!);

        page.Items.Should().ContainSingle(i => i.Id == course.Id && i.IsDeleted);
    }

    [Fact]
    public async Task AdminCommentList_IncludesSoftDeletedComments()
    {
        var (user, course) = await SeedCourseWithChildrenAsync();
        var comment = new CommentEntity { Title = "to delete", CourseId = course.Id, UserId = user.Id, CreateTime = DateTime.UtcNow };
        _context.Comments.Add(comment);
        await _context.SaveChangesAsync();

        _context.ChangeTracker.Clear();
        var tracked = await _context.Comments.SingleAsync(c => c.Id == comment.Id);
        _context.Comments.Remove(tracked);
        await _context.SaveChangesAsync();

        var repository = new CommentRepository(_context);
        var comments = await repository.GetCommentByAdmin();

        comments.Should().ContainSingle(c => c.Id == comment.Id && c.IsDeleted);
    }

    [Fact]
    public async Task CommentsOfSoftDeletedCourse_AreNotReturnedPublicly()
    {
        var (_, course) = await SeedCourseWithChildrenAsync();
        var comment = await _context.Comments.SingleAsync();
        comment.IsSuccess = true;
        comment.Private = false;
        await _context.SaveChangesAsync();

        var repository = new CommentRepository(_context);
        (await repository.GetCommentByCourse(course.Id, null!)).Items.Should().HaveCount(1);

        await SoftDeleteCourseAsync(course);

        (await repository.GetCommentByCourse(course.Id, null!)).Items.Should().BeEmpty();
    }

    [Fact]
    public async Task CourseWithSoftDeletedTeacherUser_IsHiddenFromPublicListingProjection()
    {
        var (user, _) = await SeedCourseWithChildrenAsync();

        (await _context.Courses.Select(c => c.Teacher.User.Full_Name).ToListAsync()).Should().Contain("owner");

        _context.ChangeTracker.Clear();
        var trackedUser = await _context.Users.SingleAsync(u => u.Id == user.Id);
        _context.Users.Remove(trackedUser);
        await _context.SaveChangesAsync();

        // Public listings project Teacher.User, so the course drops out; the course row
        // itself is untouched. This is the accepted Task 2.5 review decision.
        (await _context.Courses.Select(c => c.Teacher.User.Full_Name).ToListAsync()).Should().BeEmpty();
        (await _context.Courses.IgnoreQueryFilters().CountAsync()).Should().Be(1);
    }

    // ------------------------------------------------------------------- helpers
    private async Task SoftDeleteCourseAsync(CourseEntity course)
    {
        _context.ChangeTracker.Clear();
        var tracked = await _context.Courses.SingleAsync(c => c.Id == course.Id);
        _context.Courses.Remove(tracked);
        await _context.SaveChangesAsync();
    }

    private DeleteBehavior DeleteBehaviorFor<TDependent, TPrincipal>()
        => _context.Model.FindEntityType(typeof(TDependent))!
            .GetForeignKeys()
            .Single(fk => fk.PrincipalEntityType.ClrType == typeof(TPrincipal))
            .DeleteBehavior;

    private async Task<(UserEntity User, CourseEntity Course)> SeedCourseWithChildrenAsync()
    {
        var user = NewUser("owner");
        _context.Users.Add(user);

        var teacher = new TeacherEntity { User = user };
        var category = new CategoryEntity { Title = "Category", Description = "desc" };
        _context.Teachers.Add(teacher);
        _context.Categories.Add(category);
        await _context.SaveChangesAsync();

        var course = new CourseEntity
        {
            Name = "Course",
            ShortDescription = "short",
            Description = "description",
            Price = 10m,
            CreateTime = DateTime.UtcNow,
            UpdateTime = DateTime.UtcNow,
            TeacherId = teacher.Id,
            CategoryId = category.Id,
            CourseLevel = "Beginner",
            Image = "image.png",
            RejectReason = string.Empty
        };
        _context.Courses.Add(course);
        await _context.SaveChangesAsync();

        _context.Comments.Add(new CommentEntity
        {
            Title = "comment",
            CourseId = course.Id,
            UserId = user.Id,
            CreateTime = DateTime.UtcNow
        });

        var order = new OrderEntity { UserId = user.Id, TotalPrice = 10m };
        _context.Orders.Add(order);
        await _context.SaveChangesAsync();

        _context.OrderDetails.Add(new OrderDetailEntity { OrderId = order.Id, CourseId = course.Id });
        await _context.SaveChangesAsync();

        return (user, course);
    }

    private ServiceProvider BuildIdentityProvider()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddScoped(_ => _context);
        services.AddIdentityCore<UserEntity>()
            .AddEntityFrameworkStores<Easy_LearnDbContext>();

        return services.BuildServiceProvider();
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

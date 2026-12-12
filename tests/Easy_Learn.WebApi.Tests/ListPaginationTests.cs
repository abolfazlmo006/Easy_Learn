using Easy_Learn.Application.Common;
using Easy_Learn.Domain.Entities;
using Easy_Learn.Domain.Enums;
using Easy_Learn.Infrastructure.Persistence;
using Easy_Learn.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Easy_Learn.WebApi.Tests;

/// <summary>
/// SQLite proof of the paging contract on the list repositories: page 1 and page 2
/// return disjoint, ordered rows with the full total, and a caller-requested
/// pageSize above 100 is clamped to the hard cap.
/// </summary>
public sealed class ListPaginationTests : IDisposable
{
    private const int Seeded = 5;
    private const int PageSize = 2;

    private readonly SqliteConnection _connection;
    private readonly Easy_LearnDbContext _context;
    private CategoryEntity _category = null!;
    private CourseEntity _course = null!;

    public ListPaginationTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        _connection.Open();

        var options = new DbContextOptionsBuilder<Easy_LearnDbContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new Easy_LearnDbContext(options);
        _context.Database.EnsureCreated();
        Seed();
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public async Task GetList_PagesAreDisjointOrderedAndTotalled()
    {
        var repository = new CourseRepository(_context);

        var first = await repository.GetList(1, PageSize);
        var second = await repository.GetList(2, PageSize);

        AssertPage(first, second, c => c.Id, Seeded);
    }

    [Fact]
    public async Task GetCourseByCategory_PagesAreDisjointOrderedAndTotalled()
    {
        var repository = new CourseRepository(_context);

        var first = await repository.GetCourseByCategory(_category.Id, 1, PageSize);
        var second = await repository.GetCourseByCategory(_category.Id, 2, PageSize);

        AssertPage(first, second, c => c.Id, Seeded);
    }

    [Fact]
    public async Task GetCourseByTeacher_PagesAreDisjointOrderedAndTotalled()
    {
        var repository = new CourseRepository(_context);
        var teacherId = (await _context.Teachers.SingleAsync()).Id;

        var first = await repository.GetCourseByTeacher(teacherId, 1, PageSize);
        var second = await repository.GetCourseByTeacher(teacherId, 2, PageSize);

        AssertPage(first, second, c => c.Id, Seeded);
    }

    [Fact]
    public async Task GetCourseByUser_PagesAreDisjointOrderedAndTotalled()
    {
        var repository = new CourseRepository(_context);
        var userId = (await _context.Users.SingleAsync(u => u.UserName == "student")).Id;

        var first = await repository.GetCourseByUser(userId, 1, PageSize);
        var second = await repository.GetCourseByUser(userId, 2, PageSize);

        AssertPage(first, second, c => c.Id, Seeded);
    }

    [Fact]
    public async Task GetCommentByCourse_PagesAreDisjointOrderedAndTotalled()
    {
        var repository = new CommentRepository(_context);

        var first = await repository.GetCommentByCourse(_course.Id, null!, page: 1, pageSize: PageSize);
        var second = await repository.GetCommentByCourse(_course.Id, null!, page: 2, pageSize: PageSize);

        AssertPage(first, second, c => c.Id, Seeded);
    }

    [Fact]
    public async Task GetQuestionCourseList_PagesAreDisjointOrderedAndTotalled()
    {
        var repository = new QuestionCourseRepository(_context);

        var first = await repository.GetQuestionCourseList(_course.Id, 1, PageSize);
        var second = await repository.GetQuestionCourseList(_course.Id, 2, PageSize);

        AssertPage(first, second, q => q.Id, Seeded);
    }

    [Fact]
    public async Task GetOrdersByUser_PagesAreDisjointOrderedAndTotalled()
    {
        var repository = new OrderRepository(_context, TimeProvider.System);
        var userName = "student";

        var first = await repository.GetOrdersByUser(userName, 1, PageSize);
        var second = await repository.GetOrdersByUser(userName, 2, PageSize);

        AssertPage(first, second, o => o.Id, Seeded);
    }

    [Fact]
    public async Task GetCourseByTeacher_StatusCountsCoverTheWholeFilter_NotJustThePage()
    {
        // The only approved course is the last id, i.e. it is not on page 1.
        var courses = await _context.Courses.OrderBy(c => c.Id).ToListAsync();
        foreach (var course in courses)
        {
            course.Status = CourseStatus.Pending;
        }
        courses[^1].Status = CourseStatus.Approved;
        await _context.SaveChangesAsync();

        var repository = new CourseRepository(_context);
        var teacherId = (await _context.Teachers.SingleAsync()).Id;

        var page = await repository.GetCourseByTeacher(teacherId, 1, 2);

        page.Items.Should().HaveCount(2);
        page.Items.Should().NotContain(c => c.IsSuccess);
        page.ApprovedCount.Should().Be(1);
        page.PendingCount.Should().Be(Seeded - 1);
        page.TotalCount.Should().Be(Seeded);
    }

    [Fact]
    public async Task EveryList_ClampsPageSizeToOneHundred()
    {
        var courseRepository = new CourseRepository(_context);
        var commentRepository = new CommentRepository(_context);
        var questionRepository = new QuestionCourseRepository(_context);
        var orderRepository = new OrderRepository(_context, TimeProvider.System);
        var teacherId = (await _context.Teachers.SingleAsync()).Id;
        var userId = (await _context.Users.SingleAsync(u => u.UserName == "student")).Id;

        static void AssertClamped<T>(PagedDto<T> page)
        {
            page.PageSize.Should().Be(100);
            page.Items.Should().HaveCount(Seeded);
        }

        AssertClamped(await courseRepository.GetList(1, 1000));
        AssertClamped(await courseRepository.GetCourseByCategory(_category.Id, 1, 1000));
        AssertClamped(await courseRepository.GetCourseByTeacher(teacherId, 1, 1000));
        AssertClamped(await courseRepository.GetCourseByUser(userId, 1, 1000));
        AssertClamped(await commentRepository.GetCommentByCourse(_course.Id, null!, page: 1, pageSize: 1000));
        AssertClamped(await questionRepository.GetQuestionCourseList(_course.Id, 1, 1000));
        AssertClamped(await orderRepository.GetOrdersByUser("student", 1, 1000));
    }

    private static void AssertPage<T>(PagedDto<T> first, PagedDto<T> second, Func<T, int> key, int total)
    {
        first.Page.Should().Be(1);
        second.Page.Should().Be(2);
        first.PageSize.Should().Be(PageSize);
        second.PageSize.Should().Be(PageSize);
        first.TotalCount.Should().Be(total);
        second.TotalCount.Should().Be(total);
        first.Items.Should().HaveCount(PageSize);
        second.Items.Should().HaveCount(PageSize);

        first.Items.Select(key).Should().BeInAscendingOrder();
        second.Items.Select(key).Should().BeInAscendingOrder();
        first.Items.Select(key).Intersect(second.Items.Select(key)).Should().BeEmpty();

        first.HasNext.Should().BeTrue();
        second.HasPrevious.Should().BeTrue();
    }

    private void Seed()
    {
        var teacherUser = new UserEntity
        {
            UserName = "teacher",
            NormalizedUserName = "TEACHER",
            Email = "teacher@example.com",
            NormalizedEmail = "TEACHER@EXAMPLE.COM",
            Full_Name = "teacher",
            EmailConfirmed = true
        };
        var student = new UserEntity
        {
            UserName = "student",
            NormalizedUserName = "STUDENT",
            Email = "student@example.com",
            NormalizedEmail = "STUDENT@EXAMPLE.COM",
            Full_Name = "student",
            EmailConfirmed = true
        };
        _context.Users.AddRange(teacherUser, student);

        var teacher = new TeacherEntity { User = teacherUser };
        _category = new CategoryEntity { Title = "Category", Description = "desc" };
        _context.Teachers.Add(teacher);
        _context.Categories.Add(_category);
        _context.SaveChanges();

        var courses = new List<CourseEntity>();
        for (var i = 1; i <= Seeded; i++)
        {
            courses.Add(new CourseEntity
            {
                Name = $"course {i}",
                ShortDescription = "short",
                Description = "description",
                Price = i,
                CreateTime = new DateTime(2026, 1, i, 0, 0, 0, DateTimeKind.Utc),
                UpdateTime = new DateTime(2026, 1, i, 0, 0, 0, DateTimeKind.Utc),
                TeacherId = teacher.Id,
                CategoryId = _category.Id,
                CourseLevel = "Beginner",
                RejectReason = string.Empty,
                Image = "image.png",
                Status = CourseStatus.Approved,
                Length = i,
                IsFree = false
            });
        }
        _context.Courses.AddRange(courses);
        _context.SaveChanges();
        _course = courses[0];

        foreach (var course in courses)
        {
            _context.CourseEntityUserEntities.Add(new CourseEntityUserEntity
            {
                CourseId = course.Id,
                UserId = student.Id
            });
        }

        for (var i = 1; i <= Seeded; i++)
        {
            _context.Comments.Add(new CommentEntity
            {
                Title = $"comment {i}",
                CourseId = _course.Id,
                UserId = student.Id,
                IsSuccess = true,
                Private = false,
                CreateTime = new DateTime(2026, 2, i, 0, 0, 0, DateTimeKind.Utc)
            });

            _context.QuestionsCourse.Add(new QuestionCourseEntity
            {
                Title = $"question {i}",
                Description = "description",
                CreatedTime = new DateTime(2026, 3, i, 0, 0, 0, DateTimeKind.Utc),
                UserId = student.Id,
                CourseId = _course.Id
            });

            _context.Orders.Add(new OrderEntity
            {
                UserId = student.Id,
                TotalPrice = i,
                BuyTime = new DateTime(2026, 4, i, 0, 0, 0, DateTimeKind.Utc)
            });
        }

        _context.SaveChanges();
    }
}

using System.Data.Common;
using Easy_Learn.Domain.Entities;
using Easy_Learn.Domain.Enums;
using Easy_Learn.Infrastructure.Persistence;
using Easy_Learn.Infrastructure.Repositories.Queries;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Easy_Learn.WebApi.Tests;

/// <summary>
/// Characterization tests for the teacher dashboard read model. The dashboard is
/// a summary of many tables, so a small seeded dataset pins every value the panel
/// shows and the number of round trips it costs to produce them.
/// </summary>
public sealed class TeacherDashboardQueryTests : IDisposable
{
    private const string TeacherUserName = "teacher";

    private readonly SqliteConnection _connection;
    private readonly QueryCounter _counter = new();
    private readonly Easy_LearnDbContext _context;
    private readonly TeacherDashboardQuery _query;

    public TeacherDashboardQueryTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        _connection.Open();

        var options = new DbContextOptionsBuilder<Easy_LearnDbContext>()
            .UseSqlite(_connection)
            .AddInterceptors(_counter)
            .Options;

        _context = new Easy_LearnDbContext(options);
        _context.Database.EnsureCreated();
        _query = new TeacherDashboardQuery(_context);
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public async Task GetDashboardAsync_ReturnsEveryDashboardValue()
    {
        var seed = await SeedAsync();

        var dto = await _query.GetDashboardAsync(TeacherUserName);

        dto.CourseCount.Should().Be(3);
        dto.ApprovedCourseCount.Should().Be(2);
        dto.PendingCourseCount.Should().Be(1);
        dto.VideoCount.Should().Be(3);
        dto.StudentCount.Should().Be(2);
        dto.QuestionCount.Should().Be(3);
        dto.UnansweredQuestionCount.Should().Be(2);
        dto.CommentCount.Should().Be(3);
        dto.TotalRevenue.Should().Be(30m);

        dto.RecentCourses.Should().HaveCount(3);
        dto.RecentCourses.Select(c => c.Id).Should().Equal(seed.NewestFirstCourseIds);

        var newest = dto.RecentCourses[0];
        newest.Name.Should().Be("Course 2");
        newest.Image.Should().Be("image-2.png");
        newest.IsSuccess.Should().BeTrue();
        newest.IsFree.Should().BeTrue();
        newest.Price.Should().Be(20m);
        newest.StudentCount.Should().Be(1);
        newest.VideoCount.Should().Be(1);

        var pending = dto.RecentCourses.Single(c => c.Id == seed.PendingCourseId);
        pending.IsSuccess.Should().BeFalse();
        pending.IsFree.Should().BeFalse();
        pending.Price.Should().Be(30m);
        pending.StudentCount.Should().Be(0);
        pending.VideoCount.Should().Be(0);
    }

    [Fact]
    public async Task GetDashboardAsync_ForUnknownTeacher_ReturnsEmptyDashboard()
    {
        await SeedAsync();

        var dto = await _query.GetDashboardAsync("nobody");

        dto.CourseCount.Should().Be(0);
        dto.TotalRevenue.Should().Be(0m);
        dto.RecentCourses.Should().BeEmpty();
    }

    [Fact]
    public async Task GetDashboardAsync_RunsInAtMostThreeQueries()
    {
        await SeedAsync();

        _counter.Count = 0;
        await _query.GetDashboardAsync(TeacherUserName);

        _counter.Count.Should().BeLessThanOrEqualTo(3);
    }

    private async Task<SeedResult> SeedAsync()
    {
        var teacherUser = new UserEntity
        {
            UserName = TeacherUserName,
            NormalizedUserName = TeacherUserName.ToUpperInvariant(),
            Full_Name = "Teacher"
        };
        var studentOne = new UserEntity { UserName = "student1", Full_Name = "Student One" };
        var studentTwo = new UserEntity { UserName = "student2", Full_Name = "Student Two" };
        _context.Users.AddRange(teacherUser, studentOne, studentTwo);
        await _context.SaveChangesAsync();

        var teacher = new TeacherEntity { UserId = teacherUser.Id };
        var category = new CategoryEntity { Title = "Category", Description = "desc" };
        _context.Teachers.Add(teacher);
        _context.Categories.Add(category);
        await _context.SaveChangesAsync();

        var now = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        var approvedOne = NewCourse("Course 1", 10m, CourseStatus.Approved, now.AddMinutes(1));
        var approvedTwo = NewCourse("Course 2", 20m, CourseStatus.Approved, now.AddMinutes(3));
        var pending = NewCourse("Course 3", 30m, CourseStatus.Pending, now.AddMinutes(2));
        _context.Courses.AddRange(approvedOne, approvedTwo, pending);
        await _context.SaveChangesAsync();

        _context.Videos.AddRange(
            NewVideo(approvedOne.Id, "v1"),
            NewVideo(approvedOne.Id, "v2"),
            NewVideo(approvedTwo.Id, "v3"));
        _context.CourseEntityUserEntities.AddRange(
            new CourseEntityUserEntity { CourseId = approvedOne.Id, UserId = studentOne.Id },
            new CourseEntityUserEntity { CourseId = approvedOne.Id, UserId = studentTwo.Id },
            new CourseEntityUserEntity { CourseId = approvedTwo.Id, UserId = studentOne.Id });

        var answered = NewQuestion(approvedOne.Id, studentOne.Id, now);
        _context.QuestionsCourse.AddRange(
            answered,
            NewQuestion(approvedOne.Id, studentTwo.Id, now),
            NewQuestion(approvedTwo.Id, studentOne.Id, now));
        _context.Comments.AddRange(
            NewComment(approvedOne.Id, studentOne.Id, now),
            NewComment(approvedOne.Id, studentTwo.Id, now),
            NewComment(pending.Id, studentOne.Id, now));

        var paidOrder = new OrderEntity { UserId = studentOne.Id, IsPaid = true, BuyTime = now, TotalPrice = 30m };
        var unpaidOrder = new OrderEntity { UserId = studentTwo.Id, IsPaid = false, TotalPrice = 30m };
        _context.Orders.AddRange(paidOrder, unpaidOrder);
        await _context.SaveChangesAsync();

        _context.AnswerQuestions.Add(new AnswerQuestionEntity
        {
            Description = "answer",
            CreatedTime = now,
            QuestionCourseId = answered.Id,
            UserId = teacherUser.Id
        });
        _context.OrderDetails.AddRange(
            new OrderDetailEntity { OrderId = paidOrder.Id, CourseId = approvedOne.Id },
            new OrderDetailEntity { OrderId = paidOrder.Id, CourseId = approvedTwo.Id },
            new OrderDetailEntity { OrderId = unpaidOrder.Id, CourseId = pending.Id });
        await _context.SaveChangesAsync();

        // Seeding is done; only the dashboard read should be counted from here on.
        _counter.Count = 0;

        return new SeedResult(
            pending.Id,
            new[] { approvedTwo.Id, pending.Id, approvedOne.Id });

        CourseEntity NewCourse(string name, decimal price, CourseStatus status, DateTime updateTime) => new()
        {
            Name = name,
            ShortDescription = "short",
            Description = "description",
            Price = price,
            CreateTime = now,
            UpdateTime = updateTime,
            TeacherId = teacher.Id,
            CategoryId = category.Id,
            CourseLevel = "Beginner",
            Image = $"image-{name[^1]}.png",
            RejectReason = string.Empty,
            Status = status,
            IsFree = status == CourseStatus.Approved
        };

        static VideoEntity NewVideo(int courseId, string title) => new()
        {
            CourseId = courseId,
            VideoAddress = $"{title}.mp4",
            VideoTitle = title
        };

        static QuestionCourseEntity NewQuestion(int courseId, string userId, DateTime created) => new()
        {
            Title = "question",
            Description = "description",
            CreatedTime = created,
            UserId = userId,
            CourseId = courseId
        };

        static CommentEntity NewComment(int courseId, string userId, DateTime created) => new()
        {
            Title = "comment",
            CreateTime = created,
            UserId = userId,
            CourseId = courseId
        };
    }

    private sealed record SeedResult(int PendingCourseId, IReadOnlyList<int> NewestFirstCourseIds);

    private sealed class QueryCounter : DbCommandInterceptor
    {
        public int Count { get; set; }

        public override InterceptionResult<DbDataReader> ReaderExecuting(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result)
        {
            Count++;
            return base.ReaderExecuting(command, eventData, result);
        }

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            Count++;
            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }
    }
}

using Easy_Learn.Domain.Entities;
using Easy_Learn.Infrastructure.Persistence;
using Easy_Learn.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Easy_Learn.WebApi.Tests;

/// <summary>
/// <see cref="UserRepository.IsStudent"/> is an existence check: it must ask the
/// database whether the enrollment exists instead of materializing the row.
/// </summary>
public sealed class UserRepositoryExistenceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly Easy_LearnDbContext _context;
    private readonly CountingCommandInterceptor _counter = new();

    public UserRepositoryExistenceTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        _connection.Open();

        var options = new DbContextOptionsBuilder<Easy_LearnDbContext>()
            .UseSqlite(_connection)
            .AddInterceptors(_counter)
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
    public async Task IsStudent_IssuesAnExistenceQuery()
    {
        var (user, enrolledCourse, otherCourse) = await SeedAsync();
        var repository = new UserRepository(_context);

        _counter.Reset();
        var enrolled = await repository.IsStudent(user.Id, enrolledCourse.Id);
        var notEnrolled = await repository.IsStudent(user.Id, otherCourse.Id);

        enrolled.Should().BeTrue();
        notEnrolled.Should().BeFalse();
        _counter.Commands.Should().HaveCount(2);

        var sql = _counter.Commands[0];
        sql.TrimStart().Should().StartWith("SELECT EXISTS",
            "AnyAsync lets the database answer with EXISTS/SELECT 1 instead of returning a row");
        sql.Should().NotContain("LIMIT 1", "an existence check must not fetch a row");
    }

    private async Task<(UserEntity User, CourseEntity EnrolledCourse, CourseEntity OtherCourse)> SeedAsync()
    {
        var user = new UserEntity
        {
            UserName = "student",
            NormalizedUserName = "STUDENT",
            Email = "student@example.com",
            NormalizedEmail = "STUDENT@EXAMPLE.COM",
            Full_Name = "student"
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
            Price = 10m,
            CreateTime = DateTime.UtcNow,
            UpdateTime = DateTime.UtcNow,
            TeacherId = teacher.Id,
            CategoryId = category.Id,
            CourseLevel = "Beginner",
            Image = "image.png",
            RejectReason = string.Empty
        }).ToList();
        _context.Courses.AddRange(courses);
        await _context.SaveChangesAsync();

        _context.CourseEntityUserEntities.Add(new CourseEntityUserEntity
        {
            CourseId = courses[0].Id,
            UserId = user.Id
        });
        await _context.SaveChangesAsync();

        return (user, courses[0], courses[1]);
    }
}

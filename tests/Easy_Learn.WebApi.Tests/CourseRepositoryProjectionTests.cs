using Easy_Learn.Infrastructure.Persistence;
using Easy_Learn.Domain.Entities;
using Easy_Learn.Domain.Enums;
using Easy_Learn.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Easy_Learn.WebApi.Tests;

/// <summary>
/// Characterization tests for the course-detail read projection. Get and
/// GetByAdmin share one expression now; these assertions pin every field so a
/// future change to the projection cannot silently alter the API contract.
/// </summary>
public sealed class CourseRepositoryProjectionTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly Easy_LearnDbContext _context;
    private readonly CourseRepository _repository;

    public CourseRepositoryProjectionTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        _connection.Open();

        var options = new DbContextOptionsBuilder<Easy_LearnDbContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new Easy_LearnDbContext(options);
        _context.Database.EnsureCreated();
        _repository = new CourseRepository(_context);
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public async Task Get_And_GetByAdmin_ProjectEveryCourseDetailField()
    {
        var course = await SeedCourseAsync(CourseStatus.Approved, videos: 2);

        var detail = await _repository.Get(course.Id);
        var adminRow = (await _repository.GetByAdmin()).Single();

        detail.Should().NotBeNull();
        detail!.Id.Should().Be(course.Id);
        detail.Name.Should().Be("Course");
        detail.ShortDescription.Should().Be("short");
        detail.Description.Should().Be("description");
        detail.Price.Should().Be(10m);
        detail.IsFree.Should().BeTrue();
        detail.CourseLevel.Should().Be("Beginner");
        detail.Number_Video.Should().Be(2);
        detail.Status.Should().Be(nameof(CourseStatus.Approved));
        detail.Teacher_Name.Should().Be("teacher");
        detail.IsSuccess.Should().BeTrue();
        detail.Image.Should().Be("image.png");
        detail.CreateTime.Should().Be(course.CreateTime);
        detail.UpdateTime.Should().Be(course.UpdateTime);
        detail.Category.Id.Should().Be(course.CategoryId);
        detail.Category.Title.Should().Be("Category");

        // The two read paths must stay identical: that was the point of the consolidation.
        adminRow.Should().BeEquivalentTo(detail);
    }

    [Fact]
    public async Task Get_NonApprovedCourse_IsNotMarkedSuccessful()
    {
        var course = await SeedCourseAsync(CourseStatus.Pending, videos: 0);

        var detail = await _repository.Get(course.Id);

        detail.Should().NotBeNull();
        detail!.Status.Should().Be(nameof(CourseStatus.Pending));
        detail.IsSuccess.Should().BeFalse();
        detail.Number_Video.Should().Be(0);
    }

    private async Task<CourseEntity> SeedCourseAsync(CourseStatus status, int videos)
    {
        var user = new UserEntity
        {
            UserName = "teacher",
            NormalizedUserName = "TEACHER",
            Email = "teacher@example.com",
            NormalizedEmail = "TEACHER@EXAMPLE.COM",
            Full_Name = "teacher",
            EmailConfirmed = true
        };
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
            IsFree = true,
            CreateTime = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc),
            UpdateTime = new DateTime(2026, 2, 3, 4, 5, 6, DateTimeKind.Utc),
            TeacherId = teacher.Id,
            CategoryId = category.Id,
            CourseLevel = "Beginner",
            Image = "image.png",
            RejectReason = string.Empty,
            Status = status
        };
        _context.Courses.Add(course);
        await _context.SaveChangesAsync();

        for (var i = 0; i < videos; i++)
        {
            _context.Videos.Add(new VideoEntity
            {
                CourseId = course.Id,
                VideoAddress = $"https://video/{i}",
                VideoTitle = $"video {i}"
            });
        }

        await _context.SaveChangesAsync();
        return course;
    }
}

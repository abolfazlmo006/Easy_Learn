using AutoMapper;
using Easy_Learn.Application.Contracts;
using Easy_Learn.Domain.Entities;
using Easy_Learn.Infrastructure.Persistence;
using Easy_Learn.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace Easy_Learn.WebApi.Tests;

/// <summary>
/// Characterization of <see cref="Easy_Learn.Application.Services.UserService.GetProfile"/>:
/// the four lists hold the newest 3 rows (newest first) and the same counts the old
/// full-collection <c>TakeLast(3)</c>/<c>Count()</c> produced, but read with
/// ordered, projected, limited SQL queries instead of materializing every row.
/// </summary>
public sealed class UserProfilePagingTests : IDisposable
{
    private const int Seeded = 5;
    private const int Take = 3;

    private readonly SqliteConnection _connection;
    private readonly Easy_LearnDbContext _context;
    private readonly UnitOfWork _unitOfWork;
    private readonly UserEntity _user;
    private readonly UserEntity _emptyUser;

    public UserProfilePagingTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        _connection.Open();

        var options = new DbContextOptionsBuilder<Easy_LearnDbContext>()
            .UseSqlite(_connection)
            .Options;
        _context = new Easy_LearnDbContext(options);
        _context.Database.EnsureCreated();
        _unitOfWork = new UnitOfWork(_context, TimeProvider.System);
        (_user, _emptyUser) = Seed();
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public async Task GetProfile_ReturnsTheSameNewestThreeAndCountsAsTheInMemoryVersion()
    {
        var profile = await CreateService(_user).GetProfile(_user.UserName!);

        // The legacy path: load everything, then TakeLast(3)/Count() in memory.
        var legacyComments = await _unitOfWork.Comment.GetCommentByUser(_user.UserName!);
        var legacyCourses = (await _unitOfWork.Course.GetCourseByUser(_user.Id)).Items;
        var legacyQuestions = await _unitOfWork.QuestionCourse.GetQuestionCourseListForUser(_user.Id);
        var legacyAnswers = await _unitOfWork.AnswerQuestion.GetForUser(_user.Id);

        profile.Email.Should().Be(_user.Email);
        profile.CommentCount.Should().Be(legacyComments.Count);
        profile.CourseCount.Should().Be(legacyCourses.Count);
        profile.QuestionCount.Should().Be(legacyQuestions.Count);
        profile.AnswerCount.Should().Be(legacyAnswers.Count);

        // Same three rows as the in-memory TakeLast(3), but presented newest first.
        profile.comments.Should().BeEquivalentTo(
            legacyComments.TakeLast(Take).OrderByDescending(c => c.DateTime).ThenByDescending(c => c.Id),
            o => o.WithStrictOrdering());
        profile.courses.Should().BeEquivalentTo(
            legacyCourses.TakeLast(Take).OrderByDescending(c => c.Id),
            o => o.WithStrictOrdering());
        profile.questions.Should().BeEquivalentTo(
            legacyQuestions.TakeLast(Take).OrderByDescending(q => q.CreatedTime).ThenByDescending(q => q.Id),
            o => o.WithStrictOrdering());
        profile.answers.Should().BeEquivalentTo(
            legacyAnswers.TakeLast(Take).OrderByDescending(a => a.CreatedTime).ThenByDescending(a => a.Id),
            o => o.WithStrictOrdering());
    }

    [Fact]
    public async Task GetProfile_ReturnsTheNewestThree_NewestFirst()
    {
        var profile = await CreateService(_user).GetProfile(_user.UserName!);

        profile.CommentCount.Should().Be(Seeded);
        profile.comments!.Select(c => c.Id).Should().Equal(5, 4, 3);
        profile.courses!.Select(c => c.Id).Should().Equal(5, 4, 3);
        profile.questions!.Select(q => q.Id).Should().Equal(5, 4, 3);
        profile.answers!.Select(a => a.Id).Should().Equal(5, 4, 3);
    }

    [Fact]
    public async Task GetProfile_OrdersByDate_NotByKey()
    {
        // Give the oldest question the newest date: date ordering must win over id ordering.
        var oldest = await _context.QuestionsCourse.OrderBy(q => q.Id).FirstAsync();
        oldest.CreatedTime = DateTime.UtcNow.AddDays(1);
        await _context.SaveChangesAsync();

        var profile = await CreateService(_user).GetProfile(_user.UserName!);

        profile.questions!.Select(q => q.Id).Should().Equal(1, 5, 4);
    }

    [Fact]
    public async Task GetProfile_WithoutRows_ReturnsEmptyListsAndZeroCounts()
    {
        var profile = await CreateService(_emptyUser).GetProfile(_emptyUser.UserName!);

        profile.CommentCount.Should().Be(0);
        profile.CourseCount.Should().Be(0);
        profile.QuestionCount.Should().Be(0);
        profile.AnswerCount.Should().Be(0);
        profile.comments.Should().BeEmpty();
        profile.courses.Should().BeEmpty();
        profile.questions.Should().BeEmpty();
        profile.answers.Should().BeEmpty();
    }

    private UserService CreateService(UserEntity user)
    {
        var userManager = new Mock<IUserAccountManager>();
        userManager
            .Setup(m => m.FindByNameAsync(user.UserName!, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        return new UserService(
            userManager.Object,
            Mock.Of<IMapper>(),
            Mock.Of<ITokenService>(),
            Mock.Of<IMessageSender>(),
            _unitOfWork,
            Mock.Of<IAuditService>(),
            Mock.Of<ICurrentUser>());
    }

    private (UserEntity User, UserEntity EmptyUser) Seed()
    {
        var user = NewUser("alice");
        var other = NewUser("bob");
        var empty = NewUser("carol");
        _context.Users.AddRange(user, other, empty);

        var teacher = new TeacherEntity { User = user };
        var category = new CategoryEntity { Title = "Category", Description = "desc" };
        _context.Teachers.Add(teacher);
        _context.Categories.Add(category);
        _context.SaveChanges();

        var courses = Enumerable.Range(0, Seeded)
            .Select(_ => Course(teacher.Id, category.Id))
            .ToList();
        _context.Courses.AddRange(courses);
        _context.SaveChanges();

        // Enrolled in ascending course order, so insertion order and key order agree.
        foreach (var course in courses)
        {
            _context.CourseEntityUserEntities.Add(new CourseEntityUserEntity { CourseId = course.Id, UserId = user.Id });
        }
        _context.CourseEntityUserEntities.Add(new CourseEntityUserEntity { CourseId = courses[0].Id, UserId = other.Id });
        _context.SaveChanges();

        var questions = Enumerable.Range(0, Seeded)
            .Select(i => new QuestionCourseEntity
            {
                Title = $"question {i}",
                Description = "q",
                CreatedTime = DateTime.UtcNow.AddMinutes(i),
                UserId = user.Id,
                CourseId = courses[i].Id
            })
            .ToList();
        _context.QuestionsCourse.AddRange(questions);
        _context.SaveChanges();

        for (var i = 0; i < Seeded; i++)
        {
            _context.Comments.Add(new CommentEntity
            {
                Title = $"comment {i}",
                CourseId = courses[i].Id,
                UserId = user.Id,
                IsSuccess = true,
                CreateTime = DateTime.UtcNow.AddMinutes(i)
            });
            _context.AnswerQuestions.Add(new AnswerQuestionEntity
            {
                Description = $"answer {i}",
                CreatedTime = DateTime.UtcNow.AddMinutes(i),
                QuestionCourseId = questions[i].Id,
                UserId = user.Id
            });
        }

        _context.Comments.Add(new CommentEntity
        {
            Title = "not approved",
            CourseId = courses[0].Id,
            UserId = user.Id,
            IsSuccess = false,
            CreateTime = DateTime.UtcNow
        });
        _context.Comments.Add(new CommentEntity
        {
            Title = "someone else",
            CourseId = courses[0].Id,
            UserId = other.Id,
            CreateTime = DateTime.UtcNow
        });
        _context.QuestionsCourse.Add(new QuestionCourseEntity
        {
            Title = "someone else",
            Description = "q",
            CreatedTime = DateTime.UtcNow,
            UserId = other.Id,
            CourseId = courses[0].Id
        });
        _context.SaveChanges();

        return (user, empty);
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

    private static CourseEntity Course(int teacherId, int categoryId) => new()
    {
        Name = "Course",
        ShortDescription = "short",
        Description = "description",
        Price = 10m,
        CreateTime = DateTime.UtcNow,
        UpdateTime = DateTime.UtcNow,
        TeacherId = teacherId,
        CategoryId = categoryId,
        CourseLevel = "Beginner",
        Image = "image.png",
        RejectReason = string.Empty
    };
}

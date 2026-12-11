using AutoMapper;
using Easy_Learn.Application.Contracts;
using Easy_Learn.Application.Contracts.Repositories;
using Easy_Learn.Application.Contracts.Services;
using Easy_Learn.Application.DTOs.Category;
using Easy_Learn.Application.DTOs.CourseDto;
using Easy_Learn.Infrastructure.Persistence;
using Easy_Learn.Domain.Entities;
using Easy_learn.WebApi.Services;
using Easy_Learn.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Moq;

namespace Easy_Learn.WebApi.Tests;

/// <summary>
/// Proves the write path has a single commit point: repositories only stage
/// changes, and a service use case calls UnitOfWork.SaveChangesAsync exactly once.
/// </summary>
public sealed class UnitOfWorkSaveCountTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly SaveChangesCounter _counter;
    private readonly Easy_LearnDbContext _context;
    private readonly UnitOfWork _unitOfWork;

    public UnitOfWorkSaveCountTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        _connection.Open();

        _counter = new SaveChangesCounter();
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
    public async Task RepositoryAdd_StagesButDoesNotCommit()
    {
        _counter.Count = 0;

        await _unitOfWork.Category.Add(new CategoryEntity { Title = "staged", Description = new string('d', 30) });

        _counter.Count.Should().Be(0);
        (await _context.Categories.AsNoTracking().CountAsync()).Should().Be(0);

        await _unitOfWork.SaveChangesAsync();

        _counter.Count.Should().Be(1);
        (await _context.Categories.AsNoTracking().CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task RepositoryAddRange_StagesAllRows_ThenOneSave()
    {
        _counter.Count = 0;

        await _unitOfWork.Category.AddRange(new[]
        {
            new CategoryEntity { Title = "one", Description = new string('d', 30) },
            new CategoryEntity { Title = "two", Description = new string('d', 30) },
            new CategoryEntity { Title = "three", Description = new string('d', 30) }
        });

        _counter.Count.Should().Be(0);
        (await _context.Categories.AsNoTracking().CountAsync()).Should().Be(0);

        await _unitOfWork.SaveChangesAsync();

        _counter.Count.Should().Be(1);
        (await _context.Categories.AsNoTracking().CountAsync()).Should().Be(3);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    public async Task CourseAddService_SavesTheWholePrerequisiteBatchOnce(int prerequisiteCount)
    {
        // Only the course/prerequisite write path matters in this test: seeding
        // Identity, teacher and category rows would add noise without testing batching.
        await _context.Database.ExecuteSqlRawAsync("PRAGMA foreign_keys = OFF");

        var uow = new Mock<IUnitOfWork>();
        var users = new Mock<IUserRepository>();
        users.Setup(u => u.GetWithIncludeId("teacher", "Teacher", It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var courses = new Mock<ICourseRepository>();
        courses.Setup(c => c.Add(It.IsAny<CourseEntity>(), It.IsAny<CancellationToken>()))
            .Callback<CourseEntity, CancellationToken>((entity, _) => entity.Id = 42)
            .ReturnsAsync((CourseEntity entity, CancellationToken _) => entity);

        uow.SetupGet(u => u.User).Returns(users.Object);
        uow.SetupGet(u => u.Course).Returns(courses.Object);
        uow.SetupGet(u => u.Prerequisite).Returns(new PrerequisiteRepository(_context));
        uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns((CancellationToken ct) => _context.SaveChangesAsync(ct));

        var mapper = new Mock<IMapper>();
        mapper.Setup(m => m.Map<CourseEntity>(It.IsAny<CreateCourseDto>()))
            .Returns(new CourseEntity
            {
                Name = "course",
                ShortDescription = new string('s', 20),
                Description = new string('d', 100),
                CourseLevel = "Beginner",
                RejectReason = "none",
                Image = "image.png"
            });

        var service = new CourseService(uow.Object, mapper.Object, null!, Mock.Of<ICurrentUser>(), TimeProvider.System);
        var dto = StatusEnumTests.ValidCourseDto();
        dto.Prerequisite = Enumerable.Range(1, prerequisiteCount).Select(i => $"prerequisite-{i}").ToList();

        _counter.Count = 0;

        var response = await service.Add(dto, "teacher");

        response.SuccessFul.Should().BeTrue();
        // One save generates the course id, the other commits the whole prerequisite
        // batch: the count does not grow with the number of prerequisites.
        _counter.Count.Should().Be(2);
        var rows = await _context.Prerequisites.AsNoTracking().ToListAsync();
        rows.Should().HaveCount(prerequisiteCount);
        rows.Should().OnlyContain(p => p.CourseId == 42);
    }

    [Fact]
    public async Task CategoryAddService_CommitsExactlyOnce()
    {
        var mapper = new Mock<IMapper>();
        mapper.Setup(m => m.Map<CategoryEntity>(It.IsAny<CreateCategoryDto>()))
            .Returns(new CategoryEntity { Title = "programming", Description = new string('d', 30) });
        var service = new CategoryService(
            _unitOfWork, mapper.Object, Mock.Of<IMessageSender>(), new MemoryCache(new MemoryCacheOptions()));

        _counter.Count = 0;

        var response = await service.Add(new CreateCategoryDto
        {
            Title = "programming",
            Description = new string('d', 30)
        });

        response.SuccessFul.Should().BeTrue();
        _counter.Count.Should().Be(1);
        (await _context.Categories.AsNoTracking().CountAsync()).Should().Be(1);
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

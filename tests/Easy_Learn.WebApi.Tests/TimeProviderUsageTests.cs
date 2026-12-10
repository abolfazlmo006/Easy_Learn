using AutoMapper;
using Easy_Learn.Application.Contracts;
using Easy_Learn.Application.Contracts.Repositories;
using Easy_Learn.Application.DTOs.CourseDto;
using Easy_Learn.Domain.Entities;
using Easy_learn.WebApi.Services;
using FluentAssertions;
using Moq;

namespace Easy_Learn.WebApi.Tests;

/// <summary>
/// Services must take their clock from TimeProvider and store UTC, so the
/// timestamp can be controlled (and tested) instead of coming from the machine.
/// </summary>
public class TimeProviderUsageTests
{
    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _now;

        public FixedTimeProvider(DateTimeOffset now) => _now = now;

        public override DateTimeOffset GetUtcNow() => _now;
    }

    [Fact]
    public async Task CourseService_Add_StampsCreateAndUpdateTimeFromTimeProviderInUtc()
    {
        var now = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);
        CourseEntity? captured = null;

        var uow = new Mock<IUnitOfWork>();
        var users = new Mock<IUserRepository>();
        users.Setup(u => u.GetWithIncludeId("teacher", "Teacher", It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var courses = new Mock<ICourseRepository>();
        courses.Setup(c => c.Add(It.IsAny<CourseEntity>(), It.IsAny<CancellationToken>()))
            .Callback<CourseEntity, CancellationToken>((entity, _) => captured = entity)
            .ReturnsAsync((CourseEntity entity, CancellationToken _) => entity);

        uow.SetupGet(u => u.User).Returns(users.Object);
        uow.SetupGet(u => u.Course).Returns(courses.Object);
        uow.SetupGet(u => u.Prerequisite).Returns(new Mock<IPrerequisiteRepository>().Object);

        var mapper = new Mock<IMapper>();
        mapper.Setup(m => m.Map<CourseEntity>(It.IsAny<CreateCourseDto>()))
            .Returns(new CourseEntity());

        var service = new CourseService(uow.Object, mapper.Object, null!, Mock.Of<ICurrentUser>(), new FixedTimeProvider(now));

        var response = await service.Add(StatusEnumTests.ValidCourseDto(), "teacher");

        response.SuccessFul.Should().BeTrue();
        captured.Should().NotBeNull();
        captured!.CreateTime.Should().Be(now.UtcDateTime);
        captured.UpdateTime.Should().Be(now.UtcDateTime);
        captured.CreateTime.Kind.Should().Be(DateTimeKind.Utc);
    }
}

using AutoMapper;
using Easy_Learn.Application.Mapping_Profile;
using Easy_Learn.Domain.Entities;
using Easy_Learn.Domain.Enums;
using Easy_Learn.Application.Contracts;
using Easy_Learn.Application.Contracts.Repositories;
using Easy_Learn.Application.DTOs.CourseDto;
using Easy_learn.WebApi.Services;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Easy_Learn.WebApi.Tests;

/// <summary>
/// Regression tests for the moderation bypass: a teacher must not be able to
/// publish a course by sending Status = "Approved".
/// </summary>
public class CourseServiceStatusTests
{
    [Fact]
    public async Task Add_TeacherSendsApproved_ResultIsPending()
    {
        CourseEntity? captured = null;

        var uow = new Mock<IUnitOfWork>();
        var users = new Mock<IUserRepository>();
        users.Setup(u => u.GetWithIncludeId("teacher", "Teacher", It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var courses = new Mock<ICourseRepository>();
        courses.Setup(c => c.Add(It.IsAny<CourseEntity>(), It.IsAny<CancellationToken>()))
            .Callback<CourseEntity, CancellationToken>((e, _) => captured = e)
            .ReturnsAsync((CourseEntity e, CancellationToken _) => e);

        uow.SetupGet(u => u.User).Returns(users.Object);
        uow.SetupGet(u => u.Course).Returns(courses.Object);

        // Simulate a mapper that (wrongly) copies the client status into the entity.
        var mapper = new Mock<IMapper>();
        mapper.Setup(m => m.Map<CourseEntity>(It.IsAny<CreateCourseDto>()))
            .Returns(new CourseEntity { Status = CourseStatus.Approved });

        var service = new CourseService(uow.Object, mapper.Object, null!, Mock.Of<ICurrentUser>(), TimeProvider.System);
        var dto = StatusEnumTests.ValidCourseDto();
        dto.Status = "Approved";

        var response = await service.Add(dto, "teacher");

        response.SuccessFul.Should().BeTrue();
        captured.Should().NotBeNull();
        captured!.Status.Should().Be(CourseStatus.Pending);
        captured.IsSuccess.Should().BeFalse();
    }

    [Theory]
    [InlineData("Approved")]
    [InlineData("Rejected")]
    [InlineData("Draft")]
    public async Task Update_NonAdmin_IgnoresClientStatus(string clientStatus)
    {
        var (service, entity) = CreateUpdateService(CourseStatus.Pending);
        var dto = ValidUpdateDto(clientStatus);

        var response = await service.Update(dto, 7, canChangeStatus: false);

        response.SuccessFul.Should().BeTrue();
        entity.Status.Should().Be(CourseStatus.Pending);
    }

    [Fact]
    public async Task Update_Admin_CanTransitionStatus()
    {
        var (service, entity) = CreateUpdateService(CourseStatus.Pending);
        var dto = ValidUpdateDto("Approved");

        var response = await service.Update(dto, 7, canChangeStatus: true);

        response.SuccessFul.Should().BeTrue();
        entity.Status.Should().Be(CourseStatus.Approved);
    }

    [Fact]
    public async Task Update_PriceOmitted_KeepsStoredPrice()
    {
        var (service, entity) = CreateUpdateService(CourseStatus.Pending);
        entity.Price = 500m;
        var dto = ValidUpdateDto("Pending");
        dto.Price = null;

        var response = await service.Update(dto, 7, canChangeStatus: false);

        response.SuccessFul.Should().BeTrue();
        entity.Price.Should().Be(500m);
    }

    private static (CourseService Service, CourseEntity Entity) CreateUpdateService(CourseStatus stored)
    {
        var uow = new Mock<IUnitOfWork>();
        var courses = new Mock<ICourseRepository>();
        var prerequisites = new Mock<IPrerequisiteRepository>();
        var users = new Mock<IUserRepository>();

        var entity = new CourseEntity { Id = 7, Status = stored, TeacherId = 1 };
        courses.Setup(c => c.GetById(7, It.IsAny<CancellationToken>())).ReturnsAsync(entity);
        courses.Setup(c => c.Update(It.IsAny<CourseEntity>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        prerequisites.Setup(p => p.DeleteByCourse(7, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        users.Setup(u => u.GetWithIncludeId("teacher", "Teacher", It.IsAny<CancellationToken>())).ReturnsAsync(1);

        uow.SetupGet(u => u.Course).Returns(courses.Object);
        uow.SetupGet(u => u.Prerequisite).Returns(prerequisites.Object);
        uow.SetupGet(u => u.User).Returns(users.Object);

        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(c => c.UserName).Returns("teacher");

        return (new CourseService(uow.Object, CreateMapper(), null!, currentUser.Object, TimeProvider.System), entity);
    }

    /// <summary>Real profile so the update path is exercised through the actual map, not a mock.</summary>
    private static IMapper CreateMapper() =>
        new MapperConfiguration(cfg => cfg.AddProfile<AutoMapperProfile>(), NullLoggerFactory.Instance)
            .CreateMapper();

    private static UpdateCourseDto ValidUpdateDto(string status) => new()
    {
        Name = "Valid course name",
        ShortDescription = new string('a', 20),
        Description = new string('a', 100),
        Price = 1000,
        Status = status,
        CourseLevel = "Beginner",
        Image = "image.png",
        CategoryId = 1,
        Prerequisite = new List<string>()
    };
}

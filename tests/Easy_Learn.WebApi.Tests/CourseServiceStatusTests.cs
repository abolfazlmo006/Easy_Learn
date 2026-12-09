using AutoMapper;
using Easy_Learn.Domain.Entities;
using Easy_Learn.Domain.Enums;
using Easy_Learn.Application.Contracts;
using Easy_Learn.Application.Contracts.Repositories;
using Easy_Learn.Application.DTOs.CourseDto;
using Easy_learn.WebApi.Services;
using FluentAssertions;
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
        users.Setup(u => u.GetWithIncludeId("teacher", "Teacher")).ReturnsAsync(1);

        var courses = new Mock<ICourseRepository>();
        courses.Setup(c => c.Add(It.IsAny<CourseEntity>()))
            .Callback<CourseEntity>(e => captured = e)
            .ReturnsAsync((CourseEntity e) => e);

        uow.SetupGet(u => u.User).Returns(users.Object);
        uow.SetupGet(u => u.Course).Returns(courses.Object);

        // Simulate a mapper that (wrongly) copies the client status into the entity.
        var mapper = new Mock<IMapper>();
        mapper.Setup(m => m.Map<CourseEntity>(It.IsAny<CreateCourseDto>()))
            .Returns(new CourseEntity { Status = CourseStatus.Approved });

        var service = new CourseService(uow.Object, mapper.Object, null!);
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

        var entity = new CourseEntity { Id = 7, Status = stored };
        courses.Setup(c => c.GetById(7)).ReturnsAsync(entity);
        courses.Setup(c => c.Update(It.IsAny<CourseEntity>())).Returns(Task.CompletedTask);
        prerequisites.Setup(p => p.DeleteByCourse(7)).Returns(Task.CompletedTask);

        uow.SetupGet(u => u.Course).Returns(courses.Object);
        uow.SetupGet(u => u.Prerequisite).Returns(prerequisites.Object);

        return (new CourseService(uow.Object, Mock.Of<IMapper>(), null!), entity);
    }

    private static UpdateCourseDto ValidUpdateDto(string status) => new()
    {
        Name = "Valid course name",
        Short_Description = new string('a', 20),
        Description = new string('a', 100),
        Price = 1000,
        Status = status,
        Level_Course = "Beginner",
        Image = "image.png",
        CategoryId = 1,
        Prerequisite = new List<string>()
    };
}

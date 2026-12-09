using Easy_Learn.Domain.Enums;
using Easy_learn.WebApi.DTOs.CourseDto;
using Easy_learn.WebApi.DTOs.CourseDto.Validators;
using FluentAssertions;

namespace Easy_Learn.WebApi.Tests;

public class StatusEnumTests
{
    [Theory]
    [InlineData("Draft")]
    [InlineData("Pending")]
    [InlineData("Approved")]
    [InlineData("Rejected")]
    [InlineData("approved")]
    public void CreateCourseValidator_AcceptsEnumNames(string status)
    {
        var dto = ValidCourseDto();
        dto.Status = status;

        var result = new CreateCourseDtoValidator().Validate(dto);

        result.IsValid.Should().BeTrue(
            string.Join("; ", result.Errors.Select(e => e.ErrorMessage)));
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("در حال برگزاری")]
    [InlineData("2")]
    public void CreateCourseValidator_RejectsNonEnumStatus(string? status)
    {
        var dto = ValidCourseDto();
        dto.Status = status!;

        var result = new CreateCourseDtoValidator().Validate(dto);

        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateCourseDto.Status));
    }

    [Theory]
    [InlineData(null, CourseStatus.Pending)]
    [InlineData("", CourseStatus.Pending)]
    [InlineData("   ", CourseStatus.Pending)]
    [InlineData("Pending", CourseStatus.Pending)]
    [InlineData("approved", CourseStatus.Approved)]
    [InlineData("REJECTED", CourseStatus.Rejected)]
    [InlineData("unknown", CourseStatus.Pending)]
    [InlineData("99", CourseStatus.Pending)]
    public void CourseStatus_FromString_IsSafe(string? value, CourseStatus expected)
    {
        CourseStatusExtensions.FromString(value).Should().Be(expected);
    }

    [Fact]
    public void CourseStatus_FromString_UsesFallbackForUnknownText()
    {
        CourseStatusExtensions.FromString("legacy label", CourseStatus.Approved)
            .Should().Be(CourseStatus.Approved);
    }

    [Theory]
    [InlineData(null, RequestStatus.Pending)]
    [InlineData("", RequestStatus.Pending)]
    [InlineData("Pending", RequestStatus.Pending)]
    [InlineData("approved", RequestStatus.Approved)]
    [InlineData("REJECTED", RequestStatus.Rejected)]
    [InlineData("unknown", RequestStatus.Pending)]
    [InlineData("42", RequestStatus.Pending)]
    public void RequestStatus_FromString_IsSafe(string? value, RequestStatus expected)
    {
        RequestStatusExtensions.FromString(value).Should().Be(expected);
    }

    private static CreateCourseDto ValidCourseDto() => new()
    {
        Name = "Valid course name",
        Short_Description = new string('a', 20),
        Description = new string('a', 100),
        Price = 1000,
        Status = "Draft",
        Level_Course = "Beginner",
        Image = "image.png",
        CategoryId = 1
    };
}

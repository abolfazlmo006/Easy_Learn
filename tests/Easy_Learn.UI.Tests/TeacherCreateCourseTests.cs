using AutoMapper;
using Easy_Learn.UI.Controllers;
using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;
using Easy_Learn.UI.ViewModels.CategoryVM;
using Easy_Learn.UI.ViewModels.CourseVM;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Easy_Learn.UI.Tests;

[Collection(UiSerialCollection.Name)]
public sealed class TeacherCreateCourseTests
{
    // Teacher create-course POST used to fetch the category list before saving
    // even though it is only needed to render the form again. The list is now
    // fetched lazily, once, and only on the re-render paths.
    private static (TeacherController Controller, Mock<IClient> Client) CreateController()
    {
        var client = new Mock<IClient>();
        var mapper = new Mock<IMapper>();
        mapper
            .Setup(m => m.Map<List<GetCategoryVM>>(It.IsAny<object>()))
            .Returns(new List<GetCategoryVM> { new() { Id = 1, Title = "Backend" } });
        mapper
            .Setup(m => m.Map<CreateCourseDto>(It.IsAny<object>()))
            .Returns(new CreateCourseDto());

        var controller = new TeacherController(client.Object, mapper.Object, new Mock<IUiErrorReporter>().Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
        return (controller, client);
    }

    private static CreateCourseVM ValidModel()
    {
        var image = new Mock<IFormFile>();
        image.SetupGet(f => f.FileName).Returns("course.png");
        return new CreateCourseVM
        {
            Name = "Course",
            ShortDescription = "Short",
            Description = "Long",
            CourseLevel = "Beginner",
            Image = image.Object,
            CategoryId = 1
        };
    }

    private static void SetupCategories(Mock<IClient> client)
    {
        client
            .Setup(c => c.GetAsync(It.IsAny<CancellationToken>()))
            .Returns(() => Task.FromResult<ICollection<GetCategoryDto>>(new List<GetCategoryDto>()));
    }

    [Fact]
    public async Task Post_WhenSaveSucceeds_DoesNotFetchCategories()
    {
        var (controller, client) = CreateController();
        SetupCategories(client);
        client
            .Setup(c => c.CoursePOSTAsync(It.IsAny<CreateCourseDto>(), It.IsAny<CancellationToken>()))
            .Returns(() => Task.FromResult(new Response { SuccessFul = true }));

        var imageDirectory = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Images", "course");
        Directory.CreateDirectory(imageDirectory);
        var writtenImage = Path.Combine(imageDirectory, "course.png");
        try
        {
            var result = await controller.CreateCourse(ValidModel());

            Assert.IsType<RedirectToActionResult>(result);
            client.Verify(c => c.GetAsync(It.IsAny<CancellationToken>()), Times.Never);
        }
        finally
        {
            if (File.Exists(writtenImage))
            {
                File.Delete(writtenImage);
            }
        }
    }

    [Fact]
    public async Task Post_WhenSaveFails_FetchesCategoriesOnceForTheForm()
    {
        var (controller, client) = CreateController();
        SetupCategories(client);
        client
            .Setup(c => c.CoursePOSTAsync(It.IsAny<CreateCourseDto>(), It.IsAny<CancellationToken>()))
            .Returns(() => Task.FromResult(new Response { SuccessFul = false, Message = "rejected" }));

        var result = await controller.CreateCourse(ValidModel());

        var view = Assert.IsType<ViewResult>(result);
        Assert.Equal("Create", view.ViewName);
        Assert.NotNull(controller.ViewBag.category);
        Assert.Equal("rejected", controller.ViewBag.Message);
        client.Verify(c => c.GetAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Post_WhenModelInvalid_FetchesCategoriesOnceForTheForm()
    {
        var (controller, client) = CreateController();
        SetupCategories(client);
        controller.ModelState.AddModelError("Name", "required");

        var result = await controller.CreateCourse(new CreateCourseVM());

        var view = Assert.IsType<ViewResult>(result);
        Assert.Equal("Create", view.ViewName);
        Assert.NotNull(controller.ViewBag.category);
        client.Verify(c => c.GetAsync(It.IsAny<CancellationToken>()), Times.Once);
        client.Verify(
            c => c.CoursePOSTAsync(It.IsAny<CreateCourseDto>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}

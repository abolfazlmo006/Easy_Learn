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

    private static IFormFile PngImage(string fileName = "course.png")
    {
        // 1x1 transparent PNG: the upload service sniffs the magic bytes.
        var content = Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");
        return new FormFile(new MemoryStream(content), 0, content.Length, "Image", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = "image/png"
        };
    }

    private static CreateCourseVM ValidModel()
    {
        return new CreateCourseVM
        {
            Name = "Course",
            ShortDescription = "Short",
            Description = "Long",
            CourseLevel = "Beginner",
            Image = PngImage(),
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
        var existingFiles = Directory.GetFiles(imageDirectory).ToHashSet(StringComparer.Ordinal);
        try
        {
            var result = await controller.CreateCourse(ValidModel());

            Assert.IsType<RedirectToActionResult>(result);
            client.Verify(c => c.GetAsync(It.IsAny<CancellationToken>()), Times.Never);
            // The stored name is generated on the server, so exactly one new file appears.
            Assert.Single(Directory.GetFiles(imageDirectory), f => !existingFiles.Contains(f));
        }
        finally
        {
            foreach (var writtenImage in Directory.GetFiles(imageDirectory).Where(f => !existingFiles.Contains(f)))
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

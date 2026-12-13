using AutoMapper;
using Easy_Learn.UI.Controllers;
using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;
using Easy_Learn.UI.Services.FileUpload;
using Easy_Learn.UI.ViewModels.CategoryVM;
using Easy_Learn.UI.ViewModels.CourseVM;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;

namespace Easy_Learn.UI.Tests;

[Collection(UiSerialCollection.Name)]
public sealed class TeacherCreateCourseTests
{
    // Teacher create-course POST used to fetch the category list before saving
    // even though it is only needed to render the form again. The list is now
    // fetched lazily, once, and only on the re-render paths.
    private static (TeacherController Controller, Mock<IClient> Client, string WebRoot) CreateController()
    {
        var client = new Mock<IClient>();
        var mapper = new Mock<IMapper>();
        mapper
            .Setup(m => m.Map<List<GetCategoryVM>>(It.IsAny<object>()))
            .Returns(new List<GetCategoryVM> { new() { Id = 1, Title = "Backend" } });
        mapper
            .Setup(m => m.Map<CreateCourseDto>(It.IsAny<object>()))
            .Returns(new CreateCourseDto());

        var webRoot = Path.Combine(Path.GetTempPath(), "easylearn-ui-tests", Guid.NewGuid().ToString("N"));
        var environment = new Mock<IWebHostEnvironment>();
        environment.SetupGet(e => e.WebRootPath).Returns(webRoot);
        environment.SetupGet(e => e.ContentRootPath).Returns(webRoot);
        var uploads = new FileUploadService(environment.Object);

        var controller = new TeacherController(
            client.Object, mapper.Object, new Mock<IUiErrorReporter>().Object, uploads)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
        controller.TempData = new TempDataDictionary(
            controller.ControllerContext.HttpContext, Mock.Of<ITempDataProvider>());
        // The success path builds links with Url.Action; a bare ActionContext has
        // no routing services, so provide a minimal IUrlHelper.
        controller.Url = Mock.Of<IUrlHelper>(u => u.Action(It.IsAny<UrlActionContext>()) == "/");
        return (controller, client, webRoot);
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
        var (controller, client, webRoot) = CreateController();
        SetupCategories(client);
        client
            .Setup(c => c.CoursePOSTAsync(It.IsAny<CreateCourseDto>(), It.IsAny<CancellationToken>()))
            .Returns(() => Task.FromResult(new Response { SuccessFul = true }));

        var imageDirectory = Path.Combine(webRoot, "Images", "course");
        try
        {
            var result = await controller.CreateCourse(ValidModel());

            var view = Assert.IsType<ViewResult>(result);
            Assert.Equal("CourseSubmitted", view.ViewName);
            client.Verify(c => c.GetAsync(It.IsAny<CancellationToken>()), Times.Never);
            // The stored name is generated on the server and lands under the host's web root.
            Assert.Single(Directory.GetFiles(imageDirectory));
        }
        finally
        {
            if (Directory.Exists(webRoot))
            {
                Directory.Delete(webRoot, recursive: true);
            }
        }
    }

    [Fact]
    public async Task Post_WhenSaveFails_FetchesCategoriesOnceForTheForm()
    {
        var (controller, client, _) = CreateController();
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
        var (controller, client, _) = CreateController();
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

using AutoMapper;
using Easy_Learn.UI.Controllers;
using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;
using Easy_Learn.UI.ViewModels.CategoryVM;
using Easy_Learn.UI.ViewModels.CourseVM;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using System.Text.Json;

namespace Easy_Learn.UI.Tests;

public sealed class UiInteractivityControllerTests
{
    private static ControllerContext CreateFetchContext()
    {
        var http = new DefaultHttpContext();
        http.Request.Headers["X-Requested-With"] = "fetch";
        return new ControllerContext { HttpContext = http };
    }

    [Fact]
    public async Task CourseQuickSearch_WithShortQuery_ReturnsEmptyAndDoesNotCallApi()
    {
        var client = new Mock<IClient>();
        var controller = new CourseController(client.Object, new Mock<IMapper>().Object, new Mock<IUiErrorReporter>().Object)
        {
            ControllerContext = CreateFetchContext()
        };

        var result = await controller.QuickSearch("a");
        var json = Assert.IsType<JsonResult>(result);
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(json.Value));
        Assert.Equal(0, doc.RootElement.GetProperty("total").GetInt32());
        Assert.Equal(0, doc.RootElement.GetProperty("items").GetArrayLength());
        client.Verify(
            c => c.CourseFilteredAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task CourseQuickSearch_WithValidQuery_ReturnsOnlyPublishedCourses()
    {
        var client = new Mock<IClient>();
        client.Setup(c => c.CourseFilteredAsync(1, 5, "python", null, null!, null!, null!))
            .ReturnsAsync(new PagedVM<CourseListVM>
            {
                Page = 1,
                PageSize = 5,
                TotalCount = 2,
                Items =
                [
                    new CourseListVM { Id = 1, Name = "Python Basics", Teacher_Name = "Ali", Price = 100000, IsFree = false, IsSuccess = true, Image = "p.jpg" },
                    new CourseListVM { Id = 2, Name = "Draft Course", Teacher_Name = "Ali", Price = 0, IsFree = true, IsSuccess = false, Image = "d.jpg" }
                ]
            });

        var urlHelper = new Mock<IUrlHelper>();
        urlHelper.Setup(u => u.Action(It.IsAny<UrlActionContext>())).Returns("/Details/1");

        var controller = new CourseController(client.Object, new Mock<IMapper>().Object, new Mock<IUiErrorReporter>().Object)
        {
            ControllerContext = CreateFetchContext(),
            Url = urlHelper.Object
        };

        var result = await controller.QuickSearch("python");
        var json = Assert.IsType<JsonResult>(result);
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(json.Value));
        Assert.Equal(2, doc.RootElement.GetProperty("total").GetInt32());
        Assert.Equal(1, doc.RootElement.GetProperty("items").GetArrayLength());
        Assert.Equal("Python Basics", doc.RootElement.GetProperty("items")[0].GetProperty("name").GetString());
    }

    [Fact]
    public async Task CourseIndex_WithFetchHeader_ReturnsCatalogPartialAndTotalCountHeader()
    {
        var client = new Mock<IClient>();
        client.Setup(c => c.CourseFilteredAsync(1, 8, null!, null, null!, null!, null!))
            .ReturnsAsync(new PagedVM<CourseListVM> { Page = 1, PageSize = 8, TotalCount = 12, Items = [] });
        client.Setup(c => c.GetAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<GetCategoryDto>());

        var mapper = new Mock<IMapper>();
        mapper.Setup(m => m.Map<List<GetCategoryVM>>(It.IsAny<object>())).Returns([]);

        var controller = new CourseController(client.Object, mapper.Object, new Mock<IUiErrorReporter>().Object)
        {
            ControllerContext = CreateFetchContext()
        };

        var result = await controller.Index();
        var partial = Assert.IsType<PartialViewResult>(result);
        Assert.Equal("_CourseCatalogResults", partial.ViewName);
        Assert.Equal("12", controller.Response.Headers["X-Course-TotalCount"].ToString());
    }

    [Fact]
    public async Task FavoriteToggle_WithFetchHeader_ReturnsJsonSuccess()
    {
        var client = new Mock<IClient>();
        client.Setup(c => c.FavoritePOSTAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Response { SuccessFul = true, Message = "ok" });

        var controller = new FavoriteController(client.Object, new Mock<IMapper>().Object, new Mock<IUiErrorReporter>().Object)
        {
            ControllerContext = CreateFetchContext()
        };

        var result = await controller.Toggle(7);
        var json = Assert.IsType<JsonResult>(result);
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(json.Value));
        Assert.True(doc.RootElement.GetProperty("success").GetBoolean());
    }

    [Fact]
    public async Task HomeIndex_PopulatesRealStatsFromApi()
    {
        var client = new Mock<IClient>();
        client.Setup(c => c.CourseAllAsync(1, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedVM<CourseListDto> { Page = 1, PageSize = 20, TotalCount = 14, Items = [] });
        client.Setup(c => c.GetAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<GetCategoryDto> { new(), new(), new() });
        client.Setup(c => c.CourseFilteredAsync(1, 1, null!, null, null!, "free", null!))
            .ReturnsAsync(new PagedVM<CourseListVM> { Page = 1, PageSize = 1, TotalCount = 5, Items = [] });

        var mapper = new Mock<IMapper>();
        mapper.Setup(m => m.Map<List<CourseListVM>>(It.IsAny<object>())).Returns([]);

        var controller = new HomeController(
            NullLogger<HomeController>.Instance,
            mapper.Object,
            client.Object,
            new Mock<IUiErrorReporter>().Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

        var result = await controller.Index();
        var view = Assert.IsType<ViewResult>(result);
        Assert.Equal(14, controller.ViewData["TotalCourseCount"]);
        Assert.Equal(3, controller.ViewData["CategoryCount"]);
        Assert.Equal(5, controller.ViewData["FreeCourseCount"]);
    }

    [Fact]
    public async Task HomeIndex_WhenAuxiliaryStatsFail_StillRendersWithTotalCourseCount()
    {
        var client = new Mock<IClient>();
        client.Setup(c => c.CourseAllAsync(1, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedVM<CourseListDto> { Page = 1, PageSize = 20, TotalCount = 9, Items = [] });
        client.Setup(c => c.GetAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("offline"));
        client.Setup(c => c.CourseFilteredAsync(1, 1, null!, null, null!, "free", null!))
            .ThrowsAsync(new HttpRequestException("offline"));

        var mapper = new Mock<IMapper>();
        mapper.Setup(m => m.Map<List<CourseListVM>>(It.IsAny<object>())).Returns([]);

        var controller = new HomeController(
            NullLogger<HomeController>.Instance,
            mapper.Object,
            client.Object,
            new Mock<IUiErrorReporter>().Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

        var result = await controller.Index();
        Assert.IsType<ViewResult>(result);
        Assert.Equal(9, controller.ViewData["TotalCourseCount"]);
        Assert.Null(controller.ViewData["CategoryCount"]);
        Assert.Null(controller.ViewData["FreeCourseCount"]);
    }
}

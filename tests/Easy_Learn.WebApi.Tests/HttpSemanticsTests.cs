using System.Net;
using System.Net.Http.Json;
using Easy_Learn.Application.Common;
using Easy_Learn.Application.Contracts;
using Easy_Learn.Domain.Entities;
using Easy_learn.WebApi.Services;
using Easy_Learn.Infrastructure.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace Easy_Learn.WebApi.Tests;

/// <summary>
/// End-to-end HTTP semantics: a failed service result must reach the caller with a
/// real status code instead of a 200 carrying <c>SuccessFul = false</c>.
/// </summary>
public class HttpSemanticsTests : IClassFixture<EasyLearnApiFactory>
{
    private readonly EasyLearnApiFactory _factory;

    public HttpSemanticsTests(EasyLearnApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401()
    {
        // Real UserService.Login runs; only the Identity store and the audit sink are
        // replaced, so this exercises the actual wrong-password classification.
        var userManager = new Mock<UserManager<UserEntity>>(
            Mock.Of<IUserStore<UserEntity>>(), null!, null!, null!, null!, null!, null!, null!, null!);
        userManager.Setup(m => m.FindByNameAsync("wrong-user"))
            .ReturnsAsync(new UserEntity { UserName = "wrong-user" });
        userManager.Setup(m => m.CheckPasswordAsync(It.IsAny<UserEntity>(), "wrong-pass"))
            .ReturnsAsync(false);

        using var factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<UserManager<UserEntity>>();
                services.AddSingleton(userManager.Object);
                services.RemoveAll<IAuditService>();
                services.AddSingleton(Mock.Of<IAuditService>());
            });
        });

        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

        var response = await client.PostAsJsonAsync(
            "/api/Authentication/Login",
            new { UserName = "wrong-user", Password = "wrong-pass" });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var body = await response.Content.ReadFromJsonAsync<Response>();
        body.Should().NotBeNull();
        body!.SuccessFul.Should().BeFalse();
        body.Message.Should().NotBeNullOrWhiteSpace();
    }
}

using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using AutoMapper;
using Easy_Learn.Application.DTOs.Category;
using Easy_Learn.Application.DTOs.CommentDto;
using Easy_Learn.Domain.Entities;
using FluentAssertions;
using FluentValidation;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Easy_Learn.WebApi.Tests;

/// <summary>
/// Guards the assembly-scan wiring in Program.cs: validators and AutoMapper
/// profiles now live in Easy_Learn.Application, so these tests fail if the
/// scans are ever pointed back at the WebApi assembly.
/// </summary>
public class ApplicationAssemblyWiringTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public ApplicationAssemblyWiringTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public void ValidatorsFromApplicationAssembly_AreRegistered()
    {
        using var scope = _factory.Services.CreateScope();
        var validator = scope.ServiceProvider.GetService<IValidator<CreateCategoryDto>>();

        validator.Should().NotBeNull("AddValidatorsFromAssembly must scan Easy_Learn.Application");
    }

    [Fact]
    public void AutoMapperProfileFromApplicationAssembly_IsRegistered()
    {
        var mapper = _factory.Services.GetRequiredService<IMapper>();

        // Throws AutoMapperMappingException when the Application profile is not loaded.
        var entity = mapper.Map<CommentEntity>(new CreateCommentDto { Title = "hello" });

        entity.Should().NotBeNull("AddAutoMapper must scan Easy_Learn.Application");
    }

    [Fact]
    public async Task InvalidDto_Returns400_Not200()
    {
        // CategoryController's POST is [Authorize(Roles = "Admin")]; authenticate a
        // fake admin so the request reaches the ValidationFilter instead of a 401.
        var client = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                    options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
                    options.DefaultScheme = TestAuthHandler.SchemeName;
                }).AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(
                    TestAuthHandler.SchemeName, _ => { });
            });
        }).CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

        // Empty Title/Description violate CreateCategoryDtoValidator.
        var response = await client.PostAsJsonAsync("/api/Category", new { Title = "", Description = "" });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private sealed class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public const string SchemeName = "Test";

        public TestAuthHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder)
            : base(options, logger, encoder)
        {
        }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var claims = new[]
            {
                new Claim(ClaimTypes.Name, "test-admin"),
                new Claim(ClaimTypes.Role, "Admin")
            };
            var identity = new ClaimsIdentity(claims, SchemeName);
            var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName);

            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }
}

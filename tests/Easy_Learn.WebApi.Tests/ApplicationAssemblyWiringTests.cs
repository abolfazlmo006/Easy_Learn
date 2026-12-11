using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using AutoMapper;
using Easy_Learn.Application.Common;
using Easy_Learn.Application.Contracts.Services;
using Easy_Learn.Application.DTOs.Category;
using Easy_Learn.Application.DTOs.CommentDto;
using Easy_Learn.Domain.Entities;
using FluentAssertions;
using FluentValidation;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Easy_Learn.WebApi.Tests;

/// <summary>
/// Guards the assembly-scan wiring in Program.cs: validators and AutoMapper
/// profiles now live in Easy_Learn.Application, so these tests fail if the
/// scans are ever pointed back at the WebApi assembly.
/// </summary>
public class ApplicationAssemblyWiringTests : IClassFixture<EasyLearnApiFactory>
{
    private readonly EasyLearnApiFactory _factory;

    public ApplicationAssemblyWiringTests(EasyLearnApiFactory factory)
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
    public void AutoMapperConfiguration_IsValid()
    {
        var mapper = _factory.Services.GetRequiredService<IMapper>();

        // Every map in AutoMapperProfile must be fully resolved: no unmapped
        // destination member, no broken ReverseMap, no entity -> DTO read map.
        mapper.ConfigurationProvider.AssertConfigurationIsValid();
    }

    [Fact]
    public void CategoryService_Resolves_BecauseMemoryCacheIsRegistered()
    {
        using var scope = _factory.Services.CreateScope();

        scope.ServiceProvider.GetService<IMemoryCache>().Should().NotBeNull(
            "Program.cs must register the memory cache the reference-data service depends on");
        scope.ServiceProvider.GetRequiredService<ICategoryService>().Should().NotBeNull();
    }

    [Fact]
    public async Task InvalidDto_Returns422_FromFilterWithoutReachingService()
    {
        var spy = new SpyCategoryService();
        var client = CreateAdminClient(services =>
        {
            services.RemoveAll<ICategoryService>();
            services.AddSingleton<ICategoryService>(spy);
        });

        // Empty Title/Description violate CreateCategoryDtoValidator.
        var response = await client.PostAsJsonAsync("/api/Category", new { Title = "", Description = "" });

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);

        // Exactly one validation path: the global ValidationFilter rejects the
        // request, so the service never sees the invalid DTO and the caller gets a
        // single error response in the filter's standard shape.
        spy.AddCalled.Should().BeFalse();
        var body = await response.Content.ReadFromJsonAsync<Response>();
        body.Should().NotBeNull();
        body!.SuccessFul.Should().BeFalse();
        body.Message.Should().Be("اطلاعات ورودی معتبر نیست");
        body.errors.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task ValidDto_PassesFilter_AndReachesService()
    {
        var spy = new SpyCategoryService();
        var client = CreateAdminClient(services =>
        {
            services.RemoveAll<ICategoryService>();
            services.AddSingleton<ICategoryService>(spy);
        });

        var response = await client.PostAsJsonAsync("/api/Category",
            new { Title = "valid title", Description = new string('d', 30) });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        spy.AddCalled.Should().BeTrue();
    }

    private HttpClient CreateAdminClient(Action<IServiceCollection>? configureServices = null)
    {
        // CategoryController requires the AdminOnly policy; authenticate a fake
        // admin so the request reaches the ValidationFilter instead of a 401.
        return _factory.WithWebHostBuilder(builder =>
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

                configureServices?.Invoke(services);
            });
        }).CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
    }

    private sealed class SpyCategoryService : ICategoryService
    {
        public bool AddCalled { get; private set; }

        public Task<Response> Add(CreateCategoryDto dto, CancellationToken cancellationToken = default)
        {
            AddCalled = true;
            return Task.FromResult(new Response { SuccessFul = true, Message = "ok" });
        }

        public Task<Response> Update(UpdateCategoryDto dto, int Id, CancellationToken cancellationToken = default)
            => Task.FromResult(new Response { SuccessFul = true });

        public Task Delete(int Id, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<List<GetCategoryDto>> GetAll(CancellationToken cancellationToken = default) => Task.FromResult(new List<GetCategoryDto>());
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

using System.IdentityModel.Tokens.Jwt;
using Easy_Learn.Domain.Entities;
using Easy_Learn.Infrastructure.Services;
using Easy_learn.WebApi;
using Easy_learn.WebApi.Services;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using Moq;

namespace Easy_Learn.WebApi.Tests;

/// <summary>
/// The access token is short-lived and is validated with the exact parameters the API
/// installs: issuer, audience, lifetime and signing key. A token minted for another
/// issuer/audience, or one that already expired, must be rejected.
/// </summary>
public sealed class JwtHardeningTests
{
    private const string Secret = "jwt-hardening-test-key-0123456789abcdef";
    private const string Issuer = "https://issuer.test";
    private const string Audience = "https://audience.test";

    private static IConfiguration Configuration(
        string issuer = Issuer,
        string audience = Audience,
        int? accessMinutes = null)
    {
        var values = new Dictionary<string, string?>
        {
            ["JWT:Secret"] = Secret,
            ["JWT:ValidIssuer"] = issuer,
            ["JWT:ValidAudience"] = audience
        };

        if (accessMinutes is not null)
        {
            values[JwtTokenFactory.AccessTokenMinutesKey] = accessMinutes.Value.ToString();
        }

        return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }

    private static string CreateToken(IConfiguration configuration) =>
        JwtTokenFactory.Create(
            new UserEntity { Id = "user-id", UserName = "user" },
            ["User"],
            configuration);

    // ----------------------------------------------------------------- lifetime

    [Fact]
    public void AccessToken_ExpiresAfterTheConfiguredMinutes()
    {
        var token = CreateToken(Configuration(accessMinutes: 30));

        var parsed = new JwtSecurityTokenHandler().ReadJwtToken(token);

        parsed.ValidTo.Should().BeCloseTo(DateTime.UtcNow.AddMinutes(30), TimeSpan.FromMinutes(1));
    }

    [Fact]
    public void AccessToken_WithoutConfiguration_UsesTheShortDefault()
    {
        var token = CreateToken(Configuration());

        var parsed = new JwtSecurityTokenHandler().ReadJwtToken(token);

        parsed.ValidTo.Should().BeCloseTo(
            DateTime.UtcNow.AddMinutes(JwtTokenFactory.DefaultAccessTokenMinutes),
            TimeSpan.FromMinutes(1));
        (parsed.ValidTo - DateTime.UtcNow).Should().BeLessThanOrEqualTo(TimeSpan.FromHours(1));
    }

    // --------------------------------------------------------------- validation

    [Fact]
    public void AccessToken_WithMatchingIssuerAudienceAndLifetime_Validates()
    {
        var configuration = Configuration();
        var token = CreateToken(configuration);

        var principal = new JwtSecurityTokenHandler()
            .ValidateToken(token, JwtValidationParameters.Create(configuration), out _);

        principal.Identity!.IsAuthenticated.Should().BeTrue();
    }

    [Fact]
    public void AccessToken_WithWrongIssuer_IsRejected()
    {
        var token = CreateToken(Configuration(issuer: "https://attacker.test"));
        var parameters = JwtValidationParameters.Create(Configuration());

        var act = () => new JwtSecurityTokenHandler().ValidateToken(token, parameters, out _);

        act.Should().Throw<SecurityTokenInvalidIssuerException>();
    }

    [Fact]
    public void AccessToken_WithWrongAudience_IsRejected()
    {
        var token = CreateToken(Configuration(audience: "https://other-app.test"));
        var parameters = JwtValidationParameters.Create(Configuration());

        var act = () => new JwtSecurityTokenHandler().ValidateToken(token, parameters, out _);

        act.Should().Throw<SecurityTokenInvalidAudienceException>();
    }

    [Fact]
    public void ExpiredAccessToken_IsRejected()
    {
        // One minute in the past is already outside the 30 second clock skew.
        var configuration = Configuration(accessMinutes: -1);
        var token = CreateToken(configuration);

        var act = () => new JwtSecurityTokenHandler()
            .ValidateToken(token, JwtValidationParameters.Create(configuration), out _);

        act.Should().Throw<SecurityTokenExpiredException>();
    }

    // ------------------------------------------------------------ startup guard

    [Fact]
    public void Startup_WithAShortSigningKey_Fails()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "Server=localhost;Database=test;",
                ["JWT:Secret"] = "too-short",
                ["JWT:ValidIssuer"] = Issuer,
                ["JWT:ValidAudience"] = Audience
            })
            .Build();
        var environment = new Mock<IHostEnvironment>();
        environment.SetupGet(e => e.EnvironmentName).Returns("Production");

        var act = () => StartupConfigurationValidator.Validate(configuration, environment.Object);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage($"*at least {JwtTokenFactory.MinimumSigningKeyBytes} bytes*");
    }

    [Theory]
    [InlineData("JWT:AccessTokenMinutes", "5")]
    [InlineData("JWT:AccessTokenMinutes", "15")]
    [InlineData("JWT:AccessTokenMinutes", "120")]
    [InlineData("JWT:RefreshTokenDays", "1")]
    [InlineData("JWT:RefreshTokenDays", "30")]
    public void Startup_WithALifetimeOutsideTheHardenedWindow_Fails(string key, string value)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "Server=localhost;Database=test;",
                ["JWT:Secret"] = Secret,
                ["JWT:ValidIssuer"] = Issuer,
                ["JWT:ValidAudience"] = Audience,
                [key] = value
            })
            .Build();
        var environment = new Mock<IHostEnvironment>();
        environment.SetupGet(e => e.EnvironmentName).Returns("Production");

        var act = () => StartupConfigurationValidator.Validate(configuration, environment.Object);

        act.Should().Throw<InvalidOperationException>().WithMessage($"*{key}*");
    }
}

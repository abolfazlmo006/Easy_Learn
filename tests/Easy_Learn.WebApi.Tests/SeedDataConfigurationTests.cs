using Easy_Learn.Infrastructure.Persistence;
using FluentAssertions;

namespace Easy_Learn.WebApi.Tests;

public class SeedDataConfigurationTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Production_WithoutSeedPassword_DoesNotFailStartup(string? password)
    {
        var act = () => EasyLearnSeeder.ValidateProductionConfiguration("Production", password);

        act.Should().NotThrow("a missing seed password only skips the user seed");
    }

    [Fact]
    public void Production_WithLegacyDefaultPassword_FailsFast()
    {
        var act = () => EasyLearnSeeder.ValidateProductionConfiguration(
            "Production", EasyLearnSeeder.LegacyDefaultPassword);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*legacy default*");
    }

    [Fact]
    public void Production_WithRotatedPassword_Starts()
    {
        var act = () => EasyLearnSeeder.ValidateProductionConfiguration(
            "Production", "a-rotated-strong-password");

        act.Should().NotThrow();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateSeedUser_WithEmptyUserName_FallsBackToEmail(string? userName)
    {
        var user = EasyLearnSeeder.CreateSeedUser("admin@example.com", userName, null);

        user.UserName.Should().Be("admin@example.com");
        user.Email.Should().Be("admin@example.com");
        user.EmailConfirmed.Should().BeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateSeedUser_WithEmptyFullName_FallsBackToDefault(string? fullName)
    {
        var user = EasyLearnSeeder.CreateSeedUser("admin@example.com", null, fullName);

        user.Full_Name.Should().Be("Administrator");
    }

    [Fact]
    public void CreateSeedUser_PreservesConfiguredValues()
    {
        var user = EasyLearnSeeder.CreateSeedUser("admin@example.com", "@ConfiguredAdmin", "Configured Name");

        user.UserName.Should().Be("@ConfiguredAdmin");
        user.Full_Name.Should().Be("Configured Name");
    }

    [Theory]
    [InlineData("Development")]
    [InlineData("Staging")]
    public void NonProduction_DoesNotGuard(string environmentName)
    {
        var act = () => EasyLearnSeeder.ValidateProductionConfiguration(
            environmentName, EasyLearnSeeder.LegacyDefaultPassword);

        act.Should().NotThrow();
    }
}

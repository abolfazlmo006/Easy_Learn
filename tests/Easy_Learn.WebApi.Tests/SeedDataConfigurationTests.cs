using Easy_Learn.Data.Persistence;
using FluentAssertions;

namespace Easy_Learn.WebApi.Tests;

public class SeedDataConfigurationTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Production_WithoutSeedPassword_FailsFast(string? password)
    {
        var act = () => EasyLearnSeeder.ValidateProductionConfiguration("Production", password);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*SeedData:AdminPassword*");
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
    [InlineData("Development")]
    [InlineData("Staging")]
    public void NonProduction_DoesNotGuard(string environmentName)
    {
        var act = () => EasyLearnSeeder.ValidateProductionConfiguration(
            environmentName, EasyLearnSeeder.LegacyDefaultPassword);

        act.Should().NotThrow();
    }
}

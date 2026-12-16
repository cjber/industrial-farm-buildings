using System.Collections.Generic;
using System.Linq;
using IndustrialFarmBuildings.Core;
using Xunit;

namespace IndustrialFarmBuildings.Tests;

public class PlanTests
{
    [Fact]
    public void DefaultsBuildEverythingWithRobinInTwoDays()
    {
        var plans = BuildingCatalog.Plan(new ModConfig());
        Assert.Equal(4, plans.Count);
        Assert.All(plans, p =>
        {
            Assert.True(p.Buildable);
            Assert.Equal("Robin", p.Builder);
            Assert.Equal(2, p.BuildDays);
            Assert.Equal(p.Spec.BaseCost, p.Cost);
            Assert.Same(p.Spec.Materials, p.Materials);
            Assert.Equal(p.Spec.SpriteWidth, p.SeasonOffsetX);
            Assert.Equal($"Mods/cjber.IndustrialFarmBuildings/{p.Spec.Key}", p.TextureAsset);
        });
        Assert.Equal(new[] { "Factory", "Smokestack" }, plans.Where(p => p.AnimatedSmoke).Select(p => p.Spec.Key));
    }

    [Theory]
    [InlineData("wizard", "Wizard")]
    [InlineData(" Robin ", "Robin")]
    [InlineData("Clint", "Robin")]
    [InlineData("", "Robin")]
    [InlineData(null, "Robin")]
    public void BuilderIsNormalisedToRobinOrWizard(string? input, string expected)
    {
        var plans = BuildingCatalog.Plan(new ModConfig { Builder = input! });
        Assert.All(plans, p => Assert.Equal(expected, p.Builder));
    }

    [Theory]
    [InlineData(-3, 0)]
    [InlineData(0, 0)]
    [InlineData(5, 5)]
    [InlineData(99, 28)]
    public void BuildDaysAreClamped(int input, int expected)
    {
        Assert.All(BuildingCatalog.Plan(new ModConfig { BuildDays = input }), p => Assert.Equal(expected, p.BuildDays));
    }

    [Theory]
    [InlineData(15000, 1.0, 15000)]
    [InlineData(15000, 0.5, 7500)]
    [InlineData(6000, 1.333, 8000)]
    [InlineData(4000, 0.0, 0)]
    [InlineData(4005, 1.0, 4010)]
    public void CostScalesAndRoundsToTenGold(int baseCost, double multiplier, int expected)
    {
        Assert.Equal(expected, BuildingCatalog.ScaleCost(baseCost, multiplier));
    }

    [Theory]
    [InlineData(-2.0, 0)]
    [InlineData(double.NaN, 15000)]
    [InlineData(double.PositiveInfinity, 15000)]
    [InlineData(1000.0, 1500000)]
    public void PriceMultiplierIsSanitised(double multiplier, int expectedWarehouseCost)
    {
        var warehouse = BuildingCatalog.Plan(new ModConfig { PriceMultiplier = multiplier }).Single(p => p.Spec.Key == "Warehouse");
        Assert.Equal(expectedWarehouseCost, warehouse.Cost);
    }

    [Fact]
    public void MaterialsCanBeTurnedOff()
    {
        Assert.All(BuildingCatalog.Plan(new ModConfig { RequireMaterials = false }), p => Assert.Empty(p.Materials));
    }

    [Fact]
    public void WinterSnowOffKeepsOneTextureAllYear()
    {
        Assert.All(BuildingCatalog.Plan(new ModConfig { WinterSnow = false }), p => Assert.Equal(0, p.SeasonOffsetX));
    }

    [Fact]
    public void SmokeCanBeTurnedOff()
    {
        Assert.All(BuildingCatalog.Plan(new ModConfig { AnimatedSmoke = false }), p => Assert.False(p.AnimatedSmoke));
    }

    [Fact]
    public void SwitchedOffBuildingsStayInDataButAreNotBuildable()
    {
        var config = new ModConfig { Buildings = new Dictionary<string, bool> { ["Factory"] = false } };
        var plans = BuildingCatalog.Plan(config);
        Assert.Equal(4, plans.Count);
        Assert.False(plans.Single(p => p.Spec.Key == "Factory").Buildable);
        Assert.All(plans.Where(p => p.Spec.Key != "Factory"), p => Assert.True(p.Buildable));
    }

    [Fact]
    public void MissingBuildingsMapMeansAllOn()
    {
        Assert.All(BuildingCatalog.Plan(new ModConfig { Buildings = null! }), p => Assert.True(p.Buildable));
    }
}

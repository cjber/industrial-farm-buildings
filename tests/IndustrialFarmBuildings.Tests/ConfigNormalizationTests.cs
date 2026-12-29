using System.Collections.Generic;
using System.Linq;
using IndustrialFarmBuildings.Core;
using Xunit;

namespace IndustrialFarmBuildings.Tests;

public class ConfigNormalizationTests
{
    [Fact]
    public void NormalizeReturnsAFreshConfigWithoutMutatingTheInput()
    {
        var input = new ModConfig
        {
            Builder = " wizard ",
            BuildDays = 99,
            PriceMultiplier = -5,
            Buildings = new Dictionary<string, bool> { ["factory"] = false, ["Unknown"] = false },
        };

        ModConfig normalized = ConfigRules.Normalize(input);

        Assert.NotSame(input, normalized);
        Assert.Equal(" wizard ", input.Builder);
        Assert.Equal(99, input.BuildDays);
        Assert.Equal(-5, input.PriceMultiplier);
        Assert.Equal("Wizard", normalized.Builder);
        Assert.Equal(28, normalized.BuildDays);
        Assert.Equal(0, normalized.PriceMultiplier);
    }

    [Theory]
    [InlineData(null, "Robin")]
    [InlineData("", "Robin")]
    [InlineData("Clint", "Robin")]
    [InlineData("robin", "Robin")]
    [InlineData("  WIZARD  ", "Wizard")]
    public void BuilderChoiceIsCanonical(string? input, string expected)
    {
        Assert.Equal(expected, ConfigRules.Normalize(new ModConfig { Builder = input! }).Builder);
    }

    [Theory]
    [InlineData(double.NaN, 1.0)]
    [InlineData(double.PositiveInfinity, 1.0)]
    [InlineData(double.NegativeInfinity, 1.0)]
    [InlineData(-2.0, 0.0)]
    [InlineData(1000.0, 100.0)]
    [InlineData(1.25, 1.25)]
    public void PriceMultiplierIsFiniteAndClamped(double input, double expected)
    {
        Assert.Equal(expected, ConfigRules.Normalize(new ModConfig { PriceMultiplier = input }).PriceMultiplier);
    }

    [Fact]
    public void BuildingsMapUsesCatalogKeysAndDefaultsMissingToOn()
    {
        var input = new ModConfig
        {
            Buildings = new Dictionary<string, bool>
            {
                ["factory"] = false,
                [" StorageTank "] = false,
                ["Castle"] = false,
            },
        };

        ModConfig normalized = ConfigRules.Normalize(input);

        Assert.Equal(new[] { "Warehouse", "Factory", "StorageTank", "Smokestack" }, normalized.Buildings.Keys);
        Assert.True(normalized.Buildings["Warehouse"]);
        Assert.False(normalized.Buildings["Factory"]);
        Assert.False(normalized.Buildings["StorageTank"]);
        Assert.True(normalized.Buildings["Smokestack"]);
        Assert.DoesNotContain("Castle", normalized.Buildings.Keys);
    }

    [Fact]
    public void DuplicateBuildingKeysLastOneWins()
    {
        var input = new ModConfig
        {
            Buildings = new Dictionary<string, bool>
            {
                ["Factory"] = false,
                ["factory"] = true,
            },
        };

        Assert.True(ConfigRules.Normalize(input).Buildings["Factory"]);
    }

    [Fact]
    public void NullBuildingsMapNormalizesToEveryBuildingOn()
    {
        ModConfig normalized = ConfigRules.Normalize(new ModConfig { Buildings = null! });
        Assert.All(normalized.Buildings.Values, Assert.True);
        Assert.Equal(BuildingCatalog.All.Count, normalized.Buildings.Count);
    }

    [Fact]
    public void NormalizeIsIdempotent()
    {
        var config = new ModConfig
        {
            Builder = "wizard",
            BuildDays = -4,
            PriceMultiplier = 500,
            Buildings = new Dictionary<string, bool> { ["smokestack"] = false },
        };

        ModConfig once = ConfigRules.Normalize(config);
        ModConfig twice = ConfigRules.Normalize(once);

        Assert.Equal(once.Builder, twice.Builder);
        Assert.Equal(once.BuildDays, twice.BuildDays);
        Assert.Equal(once.PriceMultiplier, twice.PriceMultiplier);
        Assert.Equal(once.Buildings, twice.Buildings);
    }

    [Fact]
    public void ValidConfigHasNoWarnings()
    {
        Assert.Empty(ConfigRules.Warnings(new ModConfig()));
        Assert.Empty(ConfigRules.Warnings(null));
    }

    [Fact]
    public void WarningsNameEveryCorrectedField()
    {
        var config = new ModConfig
        {
            Builder = "Clint",
            BuildDays = 50,
            PriceMultiplier = double.NaN,
            Buildings = new Dictionary<string, bool> { ["Castle"] = false },
        };

        var fields = ConfigRules.Warnings(config).Select(w => w.Field).ToList();

        Assert.Contains(nameof(ModConfig.Builder), fields);
        Assert.Contains(nameof(ModConfig.BuildDays), fields);
        Assert.Contains(nameof(ModConfig.PriceMultiplier), fields);
        Assert.Contains(nameof(ModConfig.Buildings), fields);
        Assert.All(ConfigRules.Warnings(config), w => Assert.True(TestTranslations.Default.Has(w.ProblemKey)));
    }

    [Fact]
    public void CaseInsensitiveBuildingKeysControlPlanBuildability()
    {
        var config = new ModConfig { Buildings = new Dictionary<string, bool> { ["smokestack"] = false } };
        var plans = BuildingCatalog.Plan(config);
        Assert.False(plans.Single(p => p.Spec.Key == "Smokestack").Buildable);
        Assert.True(plans.Single(p => p.Spec.Key == "Factory").Buildable);
    }

    [Fact]
    public void PlanAcceptsRawConfigValuesThroughNormalization()
    {
        var config = new ModConfig
        {
            Builder = "wizard",
            BuildDays = 12,
            PriceMultiplier = double.PositiveInfinity,
            Buildings = new Dictionary<string, bool> { ["factory"] = false },
        };

        var plans = BuildingCatalog.Plan(config);

        Assert.All(plans, p =>
        {
            Assert.Equal("Wizard", p.Builder);
            Assert.Equal(0, p.BuildDays);
            Assert.True(p.MagicalConstruction);
        });
        Assert.False(plans.Single(p => p.Spec.Key == "Factory").Buildable);
        Assert.Equal(15000, plans.Single(p => p.Spec.Key == "Warehouse").Cost);
    }

    [Fact]
    public void NormalizedConfigDrivesTheSamePlanAsTheRawConfig()
    {
        var raw = new ModConfig
        {
            Builder = " WIZARD ",
            BuildDays = 99,
            PriceMultiplier = 0.5,
            Buildings = new Dictionary<string, bool> { ["storageTank"] = false },
        };

        var fromRaw = BuildingCatalog.Plan(raw);
        var fromNormalized = BuildingCatalog.Plan(ConfigRules.Normalize(raw));

        Assert.Equal(fromRaw.Count, fromNormalized.Count);
        for (int i = 0; i < fromRaw.Count; i++)
        {
            Assert.Equal(fromRaw[i].Builder, fromNormalized[i].Builder);
            Assert.Equal(fromRaw[i].BuildDays, fromNormalized[i].BuildDays);
            Assert.Equal(fromRaw[i].Cost, fromNormalized[i].Cost);
            Assert.Equal(fromRaw[i].Buildable, fromNormalized[i].Buildable);
            Assert.Equal(fromRaw[i].Materials, fromNormalized[i].Materials);
        }
    }
}

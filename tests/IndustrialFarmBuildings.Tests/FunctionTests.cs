using System.Linq;
using IndustrialFarmBuildings.Core;
using Xunit;

namespace IndustrialFarmBuildings.Tests;

public class FunctionTests
{
    [Theory]
    [InlineData("(O)378", "id_o_378")]
    [InlineData("(O)386", "id_o_386")]
    [InlineData("(BC)12", "id_bc_12")]
    public void ContextTagFollowsTheGamesItemTagFormat(string itemId, string tag)
    {
        Assert.Equal(tag, FactoryRecipe.ContextTag(itemId));
    }

    [Fact]
    public void FactoryRefinesEachOreIntoItsBarAtTheFurnaceRate()
    {
        Assert.Equal(
            new[] { ("(O)378", "(O)334"), ("(O)380", "(O)335"), ("(O)384", "(O)336"), ("(O)386", "(O)337") },
            FactoryRecipes.All.Select(r => (r.InputItemId, r.OutputItemId)));
        Assert.All(FactoryRecipes.All, r => Assert.Equal(5, r.InputCount));
    }

    [Fact]
    public void EveryRecipeInputIsUnique()
    {
        Assert.Equal(FactoryRecipes.All.Count, FactoryRecipes.All.Select(r => r.InputTag).Distinct().Count());
    }

    [Fact]
    public void OnlyTheTankHoldsHayAndOnlyTheFactoryConverts()
    {
        var plans = BuildingCatalog.Plan(new ModConfig());
        Assert.Equal(new[] { "StorageTank" }, plans.Where(p => p.HayCapacity > 0).Select(p => p.Spec.Key));
        Assert.Equal(new[] { "Factory" }, plans.Where(p => p.DailyConversions > 0).Select(p => p.Spec.Key));
        Assert.Equal(480, plans.Single(p => p.Spec.Key == "StorageTank").HayCapacity);
        Assert.Equal(25, plans.Single(p => p.Spec.Key == "Factory").DailyConversions);
    }

    [Theory]
    [InlineData(-10, 0)]
    [InlineData(0, 0)]
    [InlineData(960, 960)]
    [InlineData(50000, 9999)]
    public void TankHayCapacityIsClamped(int input, int expected)
    {
        var tank = BuildingCatalog.Plan(new ModConfig { TankHayCapacity = input }).Single(p => p.Spec.Key == "StorageTank");
        Assert.Equal(expected, tank.HayCapacity);
    }

    [Theory]
    [InlineData(-4, 1)]
    [InlineData(0, 1)]
    [InlineData(100, 100)]
    [InlineData(5000, 999)]
    public void FactoryDailyLimitIsClamped(int input, int expected)
    {
        var factory = BuildingCatalog.Plan(new ModConfig { FactoryDailyLimit = input }).Single(p => p.Spec.Key == "Factory");
        Assert.Equal(expected, factory.DailyConversions);
    }

    [Fact]
    public void OutOfRangeFunctionSettingsAreReportedAsWarnings()
    {
        var warnings = ConfigRules.Warnings(new ModConfig { TankHayCapacity = -1, FactoryDailyLimit = 0 });
        Assert.Contains(warnings, w => w.Field == nameof(ModConfig.TankHayCapacity));
        Assert.Contains(warnings, w => w.Field == nameof(ModConfig.FactoryDailyLimit));
        Assert.Empty(ConfigRules.Warnings(new ModConfig()));
    }

    [Fact]
    public void FunctionSettingsSurviveTheMultiplayerSync()
    {
        Assert.True(ConfigSync.TryRead(ConfigSync.Prepare(new ModConfig { TankHayCapacity = 900, FactoryDailyLimit = 60 }), out ModConfig synced));
        Assert.Equal(900, synced.TankHayCapacity);
        Assert.Equal(60, synced.FactoryDailyLimit);
    }

    [Fact]
    public void FactoryMessagesHaveText()
    {
        TestTranslations translations = TestTranslations.Default;
        foreach (string key in new[] { "factory.invalid_item", "factory.invalid_count", "factory.full", "gmcm.tank_hay.name", "gmcm.factory_limit.name" })
        {
            Assert.True(translations.Has(key), key);
            Assert.False(string.IsNullOrWhiteSpace(translations.Get(key)), key);
        }
    }
}

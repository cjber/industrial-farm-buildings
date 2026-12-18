using System.Collections.Generic;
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
        var ore = FactoryRecipes.All.Where(r => r.Inputs.Count == 1).ToList();
        Assert.Equal(
            new[] { ("(O)378", "(O)334"), ("(O)380", "(O)335"), ("(O)384", "(O)336"), ("(O)386", "(O)337") },
            ore.Select(r => (r.Inputs[0].ItemId, r.OutputItemId)));
        Assert.All(ore, r => Assert.Equal(5, r.Inputs[0].Count));
    }

    [Fact]
    public void SteelTakesTwoIronBarsAndOneCoal()
    {
        FactoryRecipe steel = FactoryRecipes.All.Single(r => r.OutputItemId == FactoryRecipes.SteelBarId);
        Assert.Equal(new[] { new Ingredient("(O)335", 2), new Ingredient("(O)382", 1) }, steel.Inputs);
        Assert.Equal("(O)cjber.IndustrialFarmBuildings_SteelBar", FactoryRecipes.SteelBarId);
    }

    [Fact]
    public void NoTwoRecipesShareAnIngredient()
    {
        var ids = FactoryRecipes.Ingredients.Select(i => i.ItemId).ToList();
        Assert.Equal(ids.Count, ids.Distinct().Count());
    }

    [Fact]
    public void NightPlanMakesWhatTheStockCoversUpToTheLimit()
    {
        var stock = new Dictionary<string, int>
        {
            ["(O)378"] = 43,
            ["(O)386"] = 4,
            ["(O)335"] = 9,
            ["(O)382"] = 3,
            ["(O)388"] = 50,
        };
        var runs = FactoryRecipes.Plan(stock, limit: 25).ToDictionary(r => r.Recipe.OutputItemId, r => r.Count);
        Assert.Equal(new Dictionary<string, int> { ["(O)334"] = 8, [FactoryRecipes.SteelBarId] = 3 }, runs);
    }

    [Fact]
    public void NightPlanStopsAtTheLimitAndLeavesTheRest()
    {
        var stock = new Dictionary<string, int> { ["(O)380"] = 500, ["(O)335"] = 200, ["(O)382"] = 200 };
        var runs = FactoryRecipes.Plan(stock, limit: 25);
        Assert.All(runs, r => Assert.Equal(25, r.Count));
        Assert.Equal(2, runs.Count);
    }

    [Fact]
    public void SteelNeedsCoal()
    {
        Assert.Empty(FactoryRecipes.Plan(new Dictionary<string, int> { ["(O)335"] = 40 }, limit: 25));
    }

    [Theory]
    [InlineData(6, 0, true)]   // touching the factory's right wall
    [InlineData(8, 2, true)]   // two empty tiles away, diagonally
    [InlineData(9, 0, false)]  // three empty tiles away
    [InlineData(0, -5, false)] // three empty tiles behind
    [InlineData(-4, 1, true)]  // two empty tiles to the left
    public void SmokestackWithinTwoTilesPowersTheFactory(int x, int y, bool powered)
    {
        var factory = new TileRect(0, 0, 6, 4);
        Assert.Equal(powered, FactoryPower.IsPowered(factory, new[] { new TileRect(x, y, 2, 2) }));
    }

    [Fact]
    public void PoweredFactoryRefinesTwiceAsMuch()
    {
        Assert.Equal(25, FactoryPower.NightlyLimit(25, powered: false));
        Assert.Equal(50, FactoryPower.NightlyLimit(25, powered: true));
        Assert.False(FactoryPower.IsPowered(new TileRect(0, 0, 6, 4), new TileRect[0]));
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

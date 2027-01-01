using System.Collections.Generic;
using System.Linq;
using IndustrialFarmBuildings.Core;
using Xunit;

namespace IndustrialFarmBuildings.Tests;

public class ConfigStateTests
{
    [Fact]
    public void WithoutHostEffectiveFollowsOwn()
    {
        var state = new ConfigState();
        state.SetOwn(new ModConfig { Builder = " wizard ", BuildDays = 99, PriceMultiplier = 0.5, RequireMaterials = false });

        Assert.Equal("Wizard", state.Own.Builder);
        Assert.Equal(28, state.Own.BuildDays);
        Assert.Same(state.Own, state.Effective);
    }

    [Fact]
    public void SavingOwnWhileJoinedKeepsHostPlanAndOwnValues()
    {
        var state = new ConfigState();
        var host = new ModConfig
        {
            Builder = "Wizard",
            PriceMultiplier = 2.5,
            RequireMaterials = true,
            Buildings = new Dictionary<string, bool> { ["Factory"] = false },
        };
        state.JoinHost(host);

        state.Own.PriceMultiplier = 0.2;
        state.Own.RequireMaterials = false;
        state.Own.BuildDays = 99;
        state.SetOwn(state.Own);

        Assert.Equal(BuildingCatalog.Plan(host), BuildingCatalog.Plan(state.Effective));
        Assert.Equal(0.2, state.Own.PriceMultiplier);
        Assert.False(state.Own.RequireMaterials);
        Assert.Equal(28, state.Own.BuildDays);
    }

    [Fact]
    public void LaterHostPushReplacesEarlierOne()
    {
        var state = new ConfigState();
        var first = new ModConfig { PriceMultiplier = 2.0, RequireMaterials = true };
        var second = new ModConfig { Builder = "Wizard", PriceMultiplier = 0.5, RequireMaterials = false };

        state.JoinHost(first);
        state.JoinHost(second);

        Assert.Equal(BuildingCatalog.Plan(second), BuildingCatalog.Plan(state.Effective));
    }

    [Fact]
    public void LeavingHostRestoresOwnPrices()
    {
        var state = new ConfigState();
        state.SetOwn(new ModConfig { PriceMultiplier = 2.0 });
        state.JoinHost(new ModConfig { PriceMultiplier = 0.5 });
        Assert.Equal(10000, FactoryCost(state));

        state.LeaveHost();

        Assert.Equal(40000, FactoryCost(state));
    }

    private static int FactoryCost(ConfigState state) =>
        BuildingCatalog.Plan(state.Effective).Single(p => p.Spec.Key == BuildingCatalog.FactoryKey).Cost;
}

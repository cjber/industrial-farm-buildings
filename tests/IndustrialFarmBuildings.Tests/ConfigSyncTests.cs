using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using IndustrialFarmBuildings.Core;
using Xunit;

namespace IndustrialFarmBuildings.Tests;

public class ConfigSyncTests
{
    [Fact]
    public void PrepareNormalizesTheHostConfig()
    {
        var host = new ModConfig
        {
            Builder = " wizard ",
            BuildDays = 99,
            PriceMultiplier = double.NaN,
            RequireMaterials = false,
            Buildings = new Dictionary<string, bool> { ["factory"] = false },
        };

        ConfigSyncMessage message = ConfigSync.Prepare(host);

        Assert.Equal(ConfigSyncMessage.CurrentVersion, message.Version);
        Assert.NotNull(message.Config);
        Assert.Equal("Wizard", message.Config!.Builder);
        Assert.Equal(28, message.Config.BuildDays);
        Assert.Equal(1.0, message.Config.PriceMultiplier);
        Assert.False(message.Config.RequireMaterials);
        Assert.False(message.Config.Buildings["Factory"]);
        Assert.True(message.Config.Buildings["Warehouse"]);
    }

    [Fact]
    public void TryReadAcceptsCurrentVersionAndNormalizesPayload()
    {
        var incoming = new ConfigSyncMessage
        {
            Version = ConfigSyncMessage.CurrentVersion,
            Config = new ModConfig
            {
                Builder = "clint",
                BuildDays = -5,
                PriceMultiplier = 500,
                Buildings = new Dictionary<string, bool> { ["SMOKESTACK"] = false, ["Castle"] = true },
            },
        };

        bool ok = ConfigSync.TryRead(incoming, out ModConfig config);

        Assert.True(ok);
        Assert.Equal("Robin", config.Builder);
        Assert.Equal(0, config.BuildDays);
        Assert.Equal(100.0, config.PriceMultiplier);
        Assert.False(config.Buildings["Smokestack"]);
        Assert.DoesNotContain("Castle", config.Buildings.Keys);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(-1)]
    public void TryReadRejectsOtherProtocolVersions(int version)
    {
        var message = new ConfigSyncMessage { Version = version, Config = new ModConfig() };
        Assert.False(ConfigSync.TryRead(message, out ModConfig config));
        Assert.NotNull(config);
    }

    [Fact]
    public void TryReadRejectsNullMessageAndRequestWithoutConfig()
    {
        Assert.False(ConfigSync.TryRead(null, out _));

        ConfigSyncMessage request = ConfigSync.Request();
        Assert.Equal(ConfigSyncMessage.CurrentVersion, request.Version);
        Assert.Null(request.Config);
        Assert.False(ConfigSync.TryRead(request, out _));
    }

    [Fact]
    public void MessageSurvivesJsonRoundTrip()
    {
        var host = new ModConfig
        {
            Builder = "Wizard",
            BuildDays = 4,
            PriceMultiplier = 2.5,
            WinterSnow = false,
            Buildings = new Dictionary<string, bool> { ["Smokestack"] = false },
        };

        string json = JsonSerializer.Serialize(ConfigSync.Prepare(host));
        ConfigSyncMessage? parsed = JsonSerializer.Deserialize<ConfigSyncMessage>(json);

        Assert.True(ConfigSync.TryRead(parsed, out ModConfig config));
        Assert.Equal("Wizard", config.Builder);
        Assert.Equal(4, config.BuildDays);
        Assert.Equal(2.5, config.PriceMultiplier);
        Assert.False(config.WinterSnow);
        Assert.False(config.Buildings["Smokestack"]);
        Assert.True(config.Buildings["Factory"]);
    }

    [Fact]
    public void SyncedConfigProducesTheHostsBuildingPlan()
    {
        var host = new ModConfig
        {
            Builder = "Wizard",
            PriceMultiplier = 0.5,
            Buildings = new Dictionary<string, bool> { ["Factory"] = false },
        };
        ConfigSync.TryRead(ConfigSync.Prepare(host), out ModConfig synced);

        var hostPlans = BuildingCatalog.Plan(host);
        var syncedPlans = BuildingCatalog.Plan(synced);

        Assert.Equal(hostPlans.Select(p => p.Cost), syncedPlans.Select(p => p.Cost));
        Assert.Equal(hostPlans.Select(p => p.Buildable), syncedPlans.Select(p => p.Buildable));
        Assert.Equal(hostPlans.Select(p => p.Builder), syncedPlans.Select(p => p.Builder));
        Assert.Equal(hostPlans.Select(p => p.BuildDays), syncedPlans.Select(p => p.BuildDays));
    }
}

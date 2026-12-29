using System;
using System.Collections.Generic;
using System.Linq;

namespace IndustrialFarmBuildings.Core;

/// <summary>A config value that was corrected or ignored on load.</summary>
/// <param name="Field">The config field name.</param>
/// <param name="ProblemKey">Translation key for the correction.</param>
/// <param name="Tokens">Values used in the message.</param>
public sealed record ConfigWarning(string Field, string ProblemKey, object Tokens);

/// <summary>Validates and normalises raw config values before they reach the game data.</summary>
public static class ConfigRules
{
    public const int MinBuildDays = 0;
    public const int MaxBuildDays = 28;
    public const int MinTankHayCapacity = 0;
    public const int MaxTankHayCapacity = 9999;
    public const int MinFactoryDailyLimit = 1;
    public const int MaxFactoryDailyLimit = 999;
    public const double MinPriceMultiplier = 0;
    public const double MaxPriceMultiplier = 100;

    public static string NormalizeBuilder(string? value) =>
        BuildingCatalog.Builders.FirstOrDefault(b => string.Equals(b, value?.Trim(), StringComparison.OrdinalIgnoreCase))
        ?? "Robin";

    public static int NormalizeBuildDays(int value) => Math.Clamp(value, MinBuildDays, MaxBuildDays);

    public static int NormalizeTankHayCapacity(int value) => Math.Clamp(value, MinTankHayCapacity, MaxTankHayCapacity);

    public static int NormalizeFactoryDailyLimit(int value) => Math.Clamp(value, MinFactoryDailyLimit, MaxFactoryDailyLimit);

    public static double NormalizePriceMultiplier(double value)
    {
        if (!double.IsFinite(value))
            return 1;
        return Math.Clamp(value, MinPriceMultiplier, MaxPriceMultiplier);
    }

    /// <summary>Return a fresh config with every value made valid and every building key canonical.</summary>
    public static ModConfig Normalize(ModConfig? config)
    {
        config ??= new ModConfig();

        var buildings = new Dictionary<string, bool>(StringComparer.Ordinal);
        foreach (BuildingSpec spec in BuildingCatalog.All)
            buildings[spec.Key] = true;
        if (config.Buildings is not null)
        {
            foreach ((string key, bool on) in config.Buildings)
            {
                BuildingSpec? spec = BuildingCatalog.All.FirstOrDefault(s =>
                    string.Equals(s.Key, key?.Trim(), StringComparison.OrdinalIgnoreCase));
                if (spec is not null)
                    buildings[spec.Key] = on;
            }
        }

        return new ModConfig
        {
            Builder = NormalizeBuilder(config.Builder),
            BuildDays = NormalizeBuildDays(config.BuildDays),
            PriceMultiplier = NormalizePriceMultiplier(config.PriceMultiplier),
            RequireMaterials = config.RequireMaterials,
            WinterSnow = config.WinterSnow,
            AnimatedSmoke = config.AnimatedSmoke,
            TankHayCapacity = NormalizeTankHayCapacity(config.TankHayCapacity),
            FactoryDailyLimit = NormalizeFactoryDailyLimit(config.FactoryDailyLimit),
            Buildings = buildings,
        };
    }

    /// <summary>List the raw values that normalisation corrects, for logging when a config is loaded.</summary>
    public static IReadOnlyList<ConfigWarning> Warnings(ModConfig? config)
    {
        if (config is null)
            return Array.Empty<ConfigWarning>();

        var warnings = new List<ConfigWarning>();
        string? builder = config.Builder?.Trim();
        if (!BuildingCatalog.Builders.Any(b => string.Equals(b, builder, StringComparison.OrdinalIgnoreCase)))
            warnings.Add(new ConfigWarning(
                nameof(ModConfig.Builder),
                "warning.builder",
                new { value = config.Builder, builders = string.Join(", ", BuildingCatalog.Builders) }));

        if (config.BuildDays != NormalizeBuildDays(config.BuildDays))
            warnings.Add(new ConfigWarning(
                nameof(ModConfig.BuildDays),
                "warning.range",
                new { value = config.BuildDays, min = MinBuildDays, max = MaxBuildDays, adjusted = NormalizeBuildDays(config.BuildDays) }));

        if (config.PriceMultiplier != NormalizePriceMultiplier(config.PriceMultiplier))
            warnings.Add(new ConfigWarning(
                nameof(ModConfig.PriceMultiplier),
                "warning.range",
                new { value = config.PriceMultiplier, min = MinPriceMultiplier, max = MaxPriceMultiplier, adjusted = NormalizePriceMultiplier(config.PriceMultiplier) }));

        if (config.TankHayCapacity != NormalizeTankHayCapacity(config.TankHayCapacity))
            warnings.Add(new ConfigWarning(
                nameof(ModConfig.TankHayCapacity),
                "warning.range",
                new { value = config.TankHayCapacity, min = MinTankHayCapacity, max = MaxTankHayCapacity, adjusted = NormalizeTankHayCapacity(config.TankHayCapacity) }));

        if (config.FactoryDailyLimit != NormalizeFactoryDailyLimit(config.FactoryDailyLimit))
            warnings.Add(new ConfigWarning(
                nameof(ModConfig.FactoryDailyLimit),
                "warning.range",
                new { value = config.FactoryDailyLimit, min = MinFactoryDailyLimit, max = MaxFactoryDailyLimit, adjusted = NormalizeFactoryDailyLimit(config.FactoryDailyLimit) }));

        if (config.Buildings is not null)
        {
            foreach (string key in config.Buildings.Keys)
            {
                if (!BuildingCatalog.All.Any(s => string.Equals(s.Key, key?.Trim(), StringComparison.OrdinalIgnoreCase)))
                    warnings.Add(new ConfigWarning(nameof(ModConfig.Buildings), "warning.building", new { key }));
            }
        }

        return warnings;
    }
}

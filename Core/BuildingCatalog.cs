using System;
using System.Collections.Generic;
using System.Linq;

namespace IndustrialFarmBuildings.Core;

/// <summary>One item needed to build, with a qualified item ID like <c>(O)388</c>.</summary>
public sealed record Material(string ItemId, string Name, int Amount);

/// <summary>An animated smoke plume drawn from a smokestack top.</summary>
/// <param name="X">Sprite pixel X of the plume frame's left edge, relative to the sprite's top-left corner.</param>
/// <param name="Y">Sprite pixel Y of the plume frame's top edge, relative to the sprite's top-left corner (negative is above the sprite).</param>
public sealed record SmokeSpec(int X, int Y);

/// <summary>A building's fixed art and footprint.</summary>
/// <param name="Key">Short key, also the texture file name in <c>assets/</c>.</param>
/// <param name="TilesWide">Footprint width in tiles.</param>
/// <param name="TilesHigh">Footprint height in tiles.</param>
/// <param name="SpriteHeight">Sprite height in pixels; the sprite is <c>TilesWide * 16</c> pixels wide.</param>
/// <param name="DoorTile">Clickable door tile into a shed interior, relative to the footprint, or null for a purely decorative building.</param>
public sealed record BuildingSpec(
    string Key,
    string DisplayName,
    string Description,
    int TilesWide,
    int TilesHigh,
    int SpriteHeight,
    int BaseCost,
    IReadOnlyList<Material> Materials,
    SmokeSpec? Smoke = null,
    (int X, int Y)? DoorTile = null)
{
    public const int TileSize = 16;
    public const int SmokeFrameWidth = 16;
    public const int SmokeFrameHeight = 32;
    public const int SmokeFrames = 4;

    public int SpriteWidth => TilesWide * TileSize;

    /// <summary>
    /// Texture sheet size: four season columns, each with a column of smoke frames underneath when the building smokes.
    /// The game applies the season offset to draw layers too, so each season needs its own smoke frames.
    /// </summary>
    public (int Width, int Height) SheetSize => (SpriteWidth * 4, SpriteHeight + (Smoke is null ? 0 : SmokeFrames * SmokeFrameHeight));
}

/// <summary>A building resolved against the player's config, ready to become game data.</summary>
public sealed record BuildingPlan(
    string Id,
    string TextureAsset,
    BuildingSpec Spec,
    bool Buildable,
    string Builder,
    int BuildDays,
    int Cost,
    IReadOnlyList<Material> Materials,
    int SeasonOffsetX,
    bool AnimatedSmoke)
{
    public bool MagicalConstruction => Builder == "Wizard";
}

public static class BuildingCatalog
{
    public const string ModId = "cjber.IndustrialFarmBuildings";

    private const string Wood = "(O)388";
    private const string Stone = "(O)390";
    private const string Clay = "(O)330";
    private const string IronBar = "(O)335";
    private const string RefinedQuartz = "(O)338";
    private const string Hardwood = "(O)709";

    public static readonly IReadOnlyList<BuildingSpec> All = new[]
    {
        new BuildingSpec(
            "Warehouse", "Industrial Warehouse",
            "A corrugated steel warehouse with a roller door. Step inside for a roomy shed interior.",
            TilesWide: 7, TilesHigh: 4, SpriteHeight: 96, BaseCost: 15000,
            Materials: new[] { new Material(Wood, "Wood", 350), new Material(Stone, "Stone", 150), new Material(IronBar, "Iron Bar", 10) },
            DoorTile: (3, 3)),
        new BuildingSpec(
            "Factory", "Brick Factory",
            "A red brick factory with a sawtooth roof and a smoking chimney. Purely decorative.",
            TilesWide: 6, TilesHigh: 4, SpriteHeight: 128, BaseCost: 20000,
            Materials: new[] { new Material(Stone, "Stone", 400), new Material(Clay, "Clay", 50), new Material(IronBar, "Iron Bar", 20), new Material(RefinedQuartz, "Refined Quartz", 10) },
            Smoke: new SmokeSpec(X: 71, Y: -29)),
        new BuildingSpec(
            "StorageTank", "Storage Tank",
            "A steel storage tank on legs with a domed top and a service ladder. Purely decorative.",
            TilesWide: 3, TilesHigh: 3, SpriteHeight: 64, BaseCost: 6000,
            Materials: new[] { new Material(IronBar, "Iron Bar", 15), new Material(Stone, "Stone", 100) }),
        new BuildingSpec(
            "Smokestack", "Smokestack",
            "A tall brick smokestack with a glowing furnace door. Purely decorative.",
            TilesWide: 2, TilesHigh: 2, SpriteHeight: 96, BaseCost: 4000,
            Materials: new[] { new Material(Stone, "Stone", 200), new Material(Clay, "Clay", 40), new Material(Hardwood, "Hardwood", 10) },
            Smoke: new SmokeSpec(X: 8, Y: -28)),
    };

    public static readonly IReadOnlyList<string> Builders = new[] { "Robin", "Wizard" };

    public static string IdFor(BuildingSpec spec) => $"{ModId}_{spec.Key}";

    public static string TextureFor(BuildingSpec spec) => $"Mods/{ModId}/{spec.Key}";

    /// <summary>Whether a building is switched on in the config; unknown keys default to on.</summary>
    public static bool IsEnabled(ModConfig config, BuildingSpec spec) =>
        config.Buildings is null || !config.Buildings.TryGetValue(spec.Key, out bool on) || on;

    /// <summary>Resolve every building against the config. Switched-off buildings stay in the plan, unbuildable, so ones already on the farm keep their data.</summary>
    public static IReadOnlyList<BuildingPlan> Plan(ModConfig config)
    {
        string builder = Builders.FirstOrDefault(b => string.Equals(b, config.Builder?.Trim(), StringComparison.OrdinalIgnoreCase)) ?? "Robin";
        int days = builder == "Wizard" ? 0 : Math.Clamp(config.BuildDays, 0, 28);
        double multiplier = double.IsFinite(config.PriceMultiplier) ? Math.Clamp(config.PriceMultiplier, 0, 100) : 1;

        return All
            .Select(spec => new BuildingPlan(
                Id: IdFor(spec),
                TextureAsset: TextureFor(spec),
                Spec: spec,
                Buildable: IsEnabled(config, spec),
                Builder: builder,
                BuildDays: days,
                Cost: ScaleCost(spec.BaseCost, multiplier),
                Materials: config.RequireMaterials ? spec.Materials : Array.Empty<Material>(),
                SeasonOffsetX: config.WinterSnow ? spec.SpriteWidth : 0,
                AnimatedSmoke: config.AnimatedSmoke && spec.Smoke is not null))
            .ToList();
    }

    /// <summary>One line for the console command listing builder, cost and materials.</summary>
    public static string Describe(BuildingPlan plan)
    {
        string materials = plan.Materials.Count == 0
            ? "no materials"
            : string.Join(", ", plan.Materials.Select(m => $"{m.Amount} {m.Name}"));
        string state = plan.Buildable ? $"built by {plan.Builder}" : "switched off";
        return $"{plan.Spec.DisplayName} ({plan.Spec.TilesWide}x{plan.Spec.TilesHigh}): {state}, {plan.Cost}g, {materials}.";
    }

    /// <summary>Scale a gold cost, rounded to the nearest 10g like vanilla prices.</summary>
    public static int ScaleCost(int baseCost, double multiplier) =>
        (int)(Math.Round(baseCost * multiplier / 10.0, MidpointRounding.AwayFromZero) * 10);
}

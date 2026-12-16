using System.Collections.Generic;
using System.Linq;
using IndustrialFarmBuildings.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley.GameData.Buildings;

namespace IndustrialFarmBuildings;

public sealed class ModEntry : Mod
{
    private ModConfig config = new();
    private IReadOnlyList<BuildingPlan> plans = new List<BuildingPlan>();

    public override void Entry(IModHelper helper)
    {
        config = helper.ReadConfig<ModConfig>();
        plans = BuildingCatalog.Plan(config);
        helper.Events.Content.AssetRequested += OnAssetRequested;
        helper.ConsoleCommands.Add("industrial_buildings", "Lists the industrial buildings, their builder and cost.", (_, _) => LogPlans());
        LogPlans();
    }

    private void LogPlans()
    {
        foreach (BuildingPlan plan in plans)
        {
            string materials = plan.Materials.Count == 0 ? "no materials" : string.Join(", ", plan.Materials.Select(m => $"{m.Amount}x {m.ItemId}"));
            string state = plan.Buildable ? $"built by {plan.Builder}" : "switched off";
            Monitor.Log($"{plan.Spec.DisplayName} ({plan.Spec.TilesWide}x{plan.Spec.TilesHigh}): {state}, {plan.Cost}g, {materials}.", LogLevel.Info);
        }
    }

    private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        foreach (BuildingPlan plan in plans)
        {
            if (e.NameWithoutLocale.IsEquivalentTo(plan.TextureAsset))
            {
                e.LoadFromModFile<Texture2D>($"assets/{plan.Spec.Key}.png", AssetLoadPriority.Exclusive);
                return;
            }
        }

        if (e.NameWithoutLocale.IsEquivalentTo("Data/Buildings"))
            e.Edit(asset => AddBuildings(asset.AsDictionary<string, BuildingData>().Data), AssetEditPriority.Default);
    }

    private void AddBuildings(IDictionary<string, BuildingData> data)
    {
        // The warehouse reuses the vanilla Big Shed interior so it works like one.
        data.TryGetValue("Big Shed", out BuildingData? bigShed);

        foreach (BuildingPlan plan in plans)
        {
            BuildingSpec spec = plan.Spec;
            bool magical = plan.Builder == "Wizard";
            var building = new BuildingData
            {
                Name = spec.DisplayName,
                Description = spec.Description,
                Texture = plan.TextureAsset,
                Size = new Point(spec.TilesWide, spec.TilesHigh),
                SourceRect = new Rectangle(0, 0, spec.SpriteWidth, spec.SpriteHeight),
                SeasonOffset = new Point(plan.SeasonOffsetX, 0),
                DrawShadow = true,
                FadeWhenBehind = true,
                Builder = plan.Builder,
                BuildCondition = plan.Buildable ? null : "FALSE",
                BuildDays = magical ? 0 : plan.BuildDays,
                MagicalConstruction = magical,
                BuildCost = plan.Cost,
                BuildMaterials = plan.Materials.Select(m => new BuildingMaterial { ItemId = m.ItemId, Amount = m.Amount }).ToList(),
            };

            if (spec.DoorTile is { } door && bigShed is not null)
            {
                building.HumanDoor = new Point(door.X, door.Y);
                building.IndoorMap = bigShed.IndoorMap;
                building.IndoorMapType = bigShed.IndoorMapType;
            }

            if (plan.AnimatedSmoke && spec.Smoke is { } smoke)
            {
                building.DrawLayers = new List<BuildingDrawLayer>
                {
                    new()
                    {
                        Id = $"{plan.Id}_Smoke",
                        SourceRect = new Rectangle(0, spec.SpriteHeight, BuildingSpec.SmokeFrameWidth, BuildingSpec.SmokeFrameHeight),
                        DrawPosition = new Vector2(smoke.X, smoke.Y),
                        FrameCount = BuildingSpec.SmokeFrames,
                        FramesPerRow = 1,
                        FrameDuration = 180,
                        SortTileOffset = 0.1f,
                    },
                };
            }

            data[plan.Id] = building;
        }
    }
}

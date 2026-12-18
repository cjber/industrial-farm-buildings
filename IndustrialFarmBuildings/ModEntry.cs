using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using IndustrialFarmBuildings.Core;
using IndustrialFarmBuildings.Integrations;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley.GameData;
using StardewValley.GameData.Buildings;

namespace IndustrialFarmBuildings;

public sealed class ModEntry : Mod
{
    private const string GmcmModId = "spacechase0.GenericModConfigMenu";
    private const string StringsAsset = "Mods/" + BuildingCatalog.ModId + "/Strings";
    private const string InputChest = "Input";
    private const string OutputChest = "Output";

    private ModConfig config = new();
    private IReadOnlyList<BuildingPlan> plans = new List<BuildingPlan>();

    public override void Entry(IModHelper helper)
    {
        config = LoadConfig();
        plans = BuildingCatalog.Plan(config);
        helper.Events.Content.AssetRequested += OnAssetRequested;
        helper.Events.Content.LocaleChanged += (_, _) =>
        {
            helper.GameContent.InvalidateCache("Data/Buildings");
            helper.GameContent.InvalidateCache(StringsAsset);
        };
        helper.Events.GameLoop.GameLaunched += OnGameLaunched;
        helper.Events.GameLoop.SaveLoaded += OnSaveLoaded;
        helper.Events.Multiplayer.ModMessageReceived += OnModMessageReceived;
        helper.ConsoleCommands.Add("industrial_buildings", "Lists each industrial building, or use 'reload' to reload config.json.", OnCommand);
        LogPlans();
    }

    private string GetText(string key, object? tokens = null) =>
        tokens is null ? Helper.Translation.Get(key) : Helper.Translation.Get(key, tokens);

    private ModConfig LoadConfig()
    {
        ModConfig raw = Helper.ReadConfig<ModConfig>();
        foreach (ConfigWarning warning in ConfigRules.Warnings(raw))
            Monitor.Log($"Config {warning.Field}: {warning.Problem}", LogLevel.Warn);
        return ConfigRules.Normalize(raw);
    }

    private void ApplyConfig(ModConfig newConfig, bool write)
    {
        config = ConfigRules.Normalize(newConfig);
        if (write)
            Helper.WriteConfig(config);
        plans = BuildingCatalog.Plan(config);
        Helper.GameContent.InvalidateCache("Data/Buildings");
        BroadcastConfig();
    }

    private void BroadcastConfig()
    {
        if (Context.IsMainPlayer && Context.IsMultiplayer)
        {
            Helper.Multiplayer.SendMessage(
                ConfigSync.Prepare(config),
                ConfigSync.PushType,
                modIDs: new[] { ModManifest.UniqueID });
        }
    }

    private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
    {
        if (!Context.IsMultiplayer)
            return;

        if (Context.IsMainPlayer)
            BroadcastConfig();
        else
            Helper.Multiplayer.SendMessage(
                ConfigSync.Request(),
                ConfigSync.RequestType,
                modIDs: new[] { ModManifest.UniqueID });
    }

    private void OnModMessageReceived(object? sender, ModMessageReceivedEventArgs e)
    {
        if (e.FromModID != ModManifest.UniqueID)
            return;

        if (e.Type == ConfigSync.RequestType)
        {
            if (!Context.IsMainPlayer)
                return;

            Helper.Multiplayer.SendMessage(
                ConfigSync.Prepare(config),
                ConfigSync.PushType,
                modIDs: new[] { ModManifest.UniqueID },
                playerIDs: new[] { e.FromPlayerID });
        }
        else if (e.Type == ConfigSync.PushType)
        {
            if (Context.IsMainPlayer)
                return;

            if (ConfigSync.TryRead(e.ReadAs<ConfigSyncMessage>(), out ModConfig synced))
            {
                ApplyConfig(synced, write: false);
                Monitor.Log(GetText("multiplayer.config_synced"), LogLevel.Debug);
            }
        }
    }

    private void OnCommand(string command, string[] args)
    {
        switch (args.FirstOrDefault()?.ToLowerInvariant())
        {
            case null:
            case "list":
                LogPlans();
                break;
            case "reload":
                config = LoadConfig();
                ApplyConfig(config, write: false);
                Monitor.Log(GetText("command.reloaded", new { count = plans.Count }), LogLevel.Info);
                break;
            default:
                Monitor.Log(GetText("command.usage"), LogLevel.Info);
                break;
        }
    }

    private void LogPlans()
    {
        foreach (BuildingPlan plan in plans)
            Monitor.Log(ModText.Describe(plan, GetText), LogLevel.Info);
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        var api = Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>(GmcmModId);
        if (api is null)
            return;

        api.Register(
            mod: ModManifest,
            reset: () => config = new ModConfig(),
            save: () => ApplyConfig(config, write: true));

        void AddBoolOption(string nameKey, string tooltipKey, System.Func<bool> getValue, System.Action<bool> setValue, string fieldId)
        {
            api.AddBoolOption(
                mod: ModManifest,
                getValue: getValue,
                setValue: setValue,
                name: () => GetText(nameKey),
                tooltip: () => GetText(tooltipKey),
                fieldId: fieldId);
        }

        api.AddSectionTitle(ModManifest, () => GetText("gmcm.section.construction"));
        api.AddTextOption(
            mod: ModManifest,
            getValue: () => config.Builder,
            setValue: value => config.Builder = value,
            name: () => GetText("gmcm.builder.name"),
            tooltip: () => GetText("gmcm.builder.tooltip"),
            allowedValues: BuildingCatalog.Builders.ToArray(),
            fieldId: nameof(ModConfig.Builder));
        api.AddNumberOption(
            mod: ModManifest,
            getValue: () => config.BuildDays,
            setValue: value => config.BuildDays = value,
            name: () => GetText("gmcm.build_days.name"),
            tooltip: () => GetText("gmcm.build_days.tooltip"),
            min: ConfigRules.MinBuildDays,
            max: ConfigRules.MaxBuildDays,
            interval: 1,
            fieldId: nameof(ModConfig.BuildDays));
        api.AddNumberOption(
            mod: ModManifest,
            getValue: () => (float)config.PriceMultiplier,
            setValue: value => config.PriceMultiplier = value,
            name: () => GetText("gmcm.price_multiplier.name"),
            tooltip: () => GetText("gmcm.price_multiplier.tooltip"),
            min: (float)ConfigRules.MinPriceMultiplier,
            max: (float)ConfigRules.MaxPriceMultiplier,
            interval: 0.1f,
            formatValue: value => value.ToString("0.##", CultureInfo.InvariantCulture),
            fieldId: nameof(ModConfig.PriceMultiplier));
        AddBoolOption(
            "gmcm.require_materials.name",
            "gmcm.require_materials.tooltip",
            () => config.RequireMaterials,
            value => config.RequireMaterials = value,
            nameof(ModConfig.RequireMaterials));
        AddBoolOption(
            "gmcm.winter_snow.name",
            "gmcm.winter_snow.tooltip",
            () => config.WinterSnow,
            value => config.WinterSnow = value,
            nameof(ModConfig.WinterSnow));
        AddBoolOption(
            "gmcm.animated_smoke.name",
            "gmcm.animated_smoke.tooltip",
            () => config.AnimatedSmoke,
            value => config.AnimatedSmoke = value,
            nameof(ModConfig.AnimatedSmoke));

        api.AddSectionTitle(ModManifest, () => GetText("gmcm.section.function"));
        api.AddNumberOption(
            mod: ModManifest,
            getValue: () => config.TankHayCapacity,
            setValue: value => config.TankHayCapacity = value,
            name: () => GetText("gmcm.tank_hay.name"),
            tooltip: () => GetText("gmcm.tank_hay.tooltip"),
            min: ConfigRules.MinTankHayCapacity,
            max: ConfigRules.MaxTankHayCapacity,
            interval: 40,
            fieldId: nameof(ModConfig.TankHayCapacity));
        api.AddNumberOption(
            mod: ModManifest,
            getValue: () => config.FactoryDailyLimit,
            setValue: value => config.FactoryDailyLimit = value,
            name: () => GetText("gmcm.factory_limit.name"),
            tooltip: () => GetText("gmcm.factory_limit.tooltip"),
            min: ConfigRules.MinFactoryDailyLimit,
            max: ConfigRules.MaxFactoryDailyLimit,
            interval: 5,
            fieldId: nameof(ModConfig.FactoryDailyLimit));

        api.AddSectionTitle(ModManifest, () => GetText("gmcm.section.buildings"));
        foreach (BuildingSpec spec in BuildingCatalog.All)
        {
            BuildingSpec captured = spec;
            api.AddBoolOption(
                mod: ModManifest,
                getValue: () => BuildingCatalog.IsEnabled(config, captured),
                setValue: value =>
                {
                    config.Buildings ??= new Dictionary<string, bool>();
                    config.Buildings[captured.Key] = value;
                },
                name: () => GetText(ModText.BuildingNameKey(captured)),
                tooltip: () => GetText("gmcm.building.tooltip", new { name = GetText(ModText.BuildingNameKey(captured)) }),
                fieldId: $"{nameof(ModConfig.Buildings)}.{captured.Key}");
        }
    }

    private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        foreach (BuildingPlan plan in plans)
        {
            if (e.NameWithoutLocale.IsEquivalentTo(plan.TextureAsset))
            {
                // Low priority lets a reskin mod replace the texture.
                e.LoadFromModFile<Texture2D>($"assets/{plan.Spec.Key}.png", AssetLoadPriority.Low);
                return;
            }
        }

        if (e.NameWithoutLocale.IsEquivalentTo(StringsAsset))
        {
            e.LoadFrom(
                () => new Dictionary<string, string>
                {
                    ["FactoryInvalidItem"] = GetText("factory.invalid_item"),
                    ["FactoryInvalidCount"] = GetText("factory.invalid_count"),
                    ["FactoryFull"] = GetText("factory.full"),
                },
                AssetLoadPriority.Exclusive);
            return;
        }

        if (e.NameWithoutLocale.IsEquivalentTo("Data/Buildings"))
            e.Edit(asset => AddBuildings(asset.AsDictionary<string, BuildingData>().Data), AssetEditPriority.Default);
    }

    private void AddBuildings(IDictionary<string, BuildingData> data)
    {
        foreach (BuildingPlan plan in plans)
        {
            BuildingSpec spec = plan.Spec;
            var building = new BuildingData
            {
                Name = GetText(ModText.BuildingNameKey(spec)),
                Description = GetText(ModText.BuildingDescriptionKey(spec)),
                Texture = plan.TextureAsset,
                Size = new Point(spec.TilesWide, spec.TilesHigh),
                SourceRect = new Rectangle(0, 0, spec.SpriteWidth, spec.SpriteHeight),
                SeasonOffset = new Point(plan.SeasonOffsetX, 0),
                DrawShadow = true,
                FadeWhenBehind = true,
                Builder = plan.Builder,
                BuildCondition = plan.Buildable ? null : "FALSE",
                BuildDays = plan.BuildDays,
                MagicalConstruction = plan.MagicalConstruction,
                BuildCost = plan.Cost,
                BuildMaterials = plan.Materials.Select(m => new BuildingMaterial { ItemId = m.ItemId, Amount = m.Amount }).ToList(),
            };

            string? interiorSource = InteriorRules.ResolveSource(spec, key => data.ContainsKey(key));
            if (spec.DoorTile is { } door
                && interiorSource is not null
                && data.TryGetValue(interiorSource, out BuildingData? interior)
                && !string.IsNullOrEmpty(interior.IndoorMap))
            {
                building.HumanDoor = new Point(door.X, door.Y);
                building.IndoorMap = interior.IndoorMap;
                building.IndoorMapType = interior.IndoorMapType;
            }

            building.HayCapacity = plan.HayCapacity;
            if (spec.Key == BuildingCatalog.StorageTankKey && plan.HayCapacity > 0)
            {
                // Like a vanilla silo: click any tile to read the farm's hay, or hold hay to add it.
                building.DefaultAction = "BuildingSilo";
            }
            if (spec.Key == BuildingCatalog.FactoryKey)
                AddFactoryFunction(building, plan);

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

    /// <summary>Give the factory an input chest and an output chest at its two door tiles, and one rule per ore.</summary>
    private static void AddFactoryFunction(BuildingData building, BuildingPlan plan)
    {
        building.Chests = new List<BuildingChest>
        {
            new()
            {
                Id = InputChest,
                Type = BuildingChestType.Load,
                Sound = "doorCreak",
                InvalidItemMessage = $"[LocalizedText {StringsAsset}:FactoryInvalidItem]",
                InvalidCountMessage = $"[LocalizedText {StringsAsset}:FactoryInvalidCount]",
                ChestFullMessage = $"[LocalizedText {StringsAsset}:FactoryFull]",
            },
            new()
            {
                Id = OutputChest,
                Type = BuildingChestType.Collect,
                Sound = "doorCreak",
            },
        };
        building.ActionTiles = new List<BuildingActionTile>
        {
            new() { Id = "Default_Input", Tile = new Point(2, 3), Action = $"BuildingChest {InputChest}" },
            new() { Id = "Default_Output", Tile = new Point(3, 3), Action = $"BuildingChest {OutputChest}" },
        };
        building.ItemConversions = FactoryRecipes.All
            .Select(recipe => new BuildingItemConversion
            {
                Id = $"{plan.Id}_{recipe.InputItemId}",
                RequiredTags = new List<string> { recipe.InputTag },
                RequiredCount = recipe.InputCount,
                MaxDailyConversions = plan.DailyConversions,
                SourceChest = InputChest,
                DestinationChest = OutputChest,
                ProducedItems = new List<GenericSpawnItemDataWithCondition>
                {
                    new() { Id = "Bar", ItemId = recipe.OutputItemId },
                },
            })
            .ToList();
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using IndustrialFarmBuildings.Core;
using IndustrialFarmBuildings.Integrations;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.GameData;
using StardewValley.GameData.Buildings;
using StardewValley.GameData.Objects;
using StardewValley.Objects;

namespace IndustrialFarmBuildings;

public sealed class ModEntry : Mod
{
    private const string GmcmModId = "spacechase0.GenericModConfigMenu";
    private const string StringsAsset = "Mods/" + BuildingCatalog.ModId + "/Strings";
    private const string ItemsAsset = "Mods/" + BuildingCatalog.ModId + "/Items";
    private const string FactoryInfoAction = BuildingCatalog.ModId + "_FactoryInfo";
    private const string SmokestackInfoAction = BuildingCatalog.ModId + "_SmokestackInfo";
    private const int MaxStack = 999;

    private static readonly BuildingSpec FactorySpec = BuildingCatalog.All.Single(s => s.Key == BuildingCatalog.FactoryKey);
    private static readonly string FactoryId = BuildingCatalog.IdFor(FactorySpec);
    private static readonly string SmokestackId = BuildingCatalog.IdFor(BuildingCatalog.All.Single(s => s.Key == BuildingCatalog.SmokestackKey));

    private readonly ConfigState config = new();
    private IReadOnlyList<BuildingPlan> plans = new List<BuildingPlan>();
    private readonly List<string> litWindows = new();

    public override void Entry(IModHelper helper)
    {
        if (LoadConfig() is ModConfig loaded)
            config.SetOwn(loaded);
        plans = BuildingCatalog.Plan(config.Effective);
        helper.Events.Content.AssetRequested += OnAssetRequested;
        helper.Events.Content.LocaleChanged += (_, _) =>
        {
            helper.GameContent.InvalidateCache("Data/Buildings");
            helper.GameContent.InvalidateCache(StringsAsset);
            helper.GameContent.InvalidateCache("Data/Objects");
        };
        helper.Events.GameLoop.GameLaunched += OnGameLaunched;
        helper.Events.GameLoop.SaveLoaded += OnSaveLoaded;
        helper.Events.GameLoop.ReturnedToTitle += OnReturnedToTitle;
        helper.Events.GameLoop.DayStarted += OnDayStarted;
        helper.Events.GameLoop.TimeChanged += (_, _) => RefreshFactoryLights();
        helper.Events.Display.MenuChanged += (_, e) =>
        {
            if (e.NewMenu is null)
                RefreshFactoryLights();
        };
        helper.Events.Player.Warped += (_, e) =>
        {
            if (e.IsLocalPlayer)
                RefreshFactoryLights();
        };
        GameLocation.RegisterTileAction(FactoryInfoAction, OnFactoryInfo);
        GameLocation.RegisterTileAction(SmokestackInfoAction, OnSmokestackInfo);
        helper.Events.Multiplayer.ModMessageReceived += OnModMessageReceived;
        helper.ConsoleCommands.Add("industrial_buildings", GetText("command.description"), OnCommand);
        LogPlans();
    }

    private string GetText(string key, object? tokens = null) =>
        tokens is null ? Helper.Translation.Get(key) : Helper.Translation.Get(key, tokens);

    private ModConfig? LoadConfig()
    {
        // SMAPI ReadConfig rewrites every file, including valid and read-only settings.
        ModConfig? raw;
        try
        {
            raw = Helper.Data.ReadJsonFile<ModConfig>("config.json");
        }
        catch (Exception ex) when (ex is JsonException or System.IO.IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            Monitor.Log(GetText("command.read_failed", new { error = ex.Message }), LogLevel.Warn);
            return null;
        }

        ModConfig normalized = ConfigRules.Normalize(raw);
        var warnings = ConfigRules.Warnings(raw);
        foreach (ConfigWarning warning in warnings)
            Monitor.Log(GetText("command.warning", new { field = warning.Field, problem = GetText(warning.ProblemKey, warning.Tokens) }), LogLevel.Warn);

        // Unknown building keys may belong to another version. Only repair invalid scalar fields.
        var corrections = warnings.Where(w => w.Field != nameof(ModConfig.Buildings)).ToArray();
        try
        {
            if (raw is null)
                Helper.WriteConfig(normalized);
            else if (corrections.Length > 0)
            {
                var file = Helper.Data.ReadJsonFile<JObject>("config.json");
                if (file is null)
                    return normalized;
                var values = JObject.FromObject(normalized);
                foreach (var correction in corrections)
                {
                    // JSON settings bind case-insensitively, with the last occurrence taking effect.
                    var field = file.Properties().LastOrDefault(p =>
                        p.Name.Equals(correction.Field, StringComparison.OrdinalIgnoreCase));
                    file[field?.Name ?? correction.Field] = values[correction.Field];
                }
                Helper.WriteConfig(file);
            }
        }
        catch (Exception ex) when (ex is JsonException or System.IO.IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            Monitor.Log(GetText("command.write_failed", new { error = ex.Message }), LogLevel.Warn);
        }
        return normalized;
    }

    private void ApplyEffectiveConfig()
    {
        plans = BuildingCatalog.Plan(config.Effective);
        Helper.GameContent.InvalidateCache("Data/Buildings");
    }

    private void SaveOwnConfig()
    {
        config.SetOwn(config.Own);
        Helper.WriteConfig(config.Own);
        ApplyEffectiveConfig();
        BroadcastConfig();
    }

    private void BroadcastConfig()
    {
        if (Context.IsOnHostComputer && Context.IsMultiplayer)
        {
            Helper.Multiplayer.SendMessage(
                ConfigSync.Prepare(config.Own),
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
        else if (!Context.IsOnHostComputer)
            Helper.Multiplayer.SendMessage(
                ConfigSync.Request(),
                ConfigSync.RequestType,
                modIDs: new[] { ModManifest.UniqueID });
    }

    private void OnReturnedToTitle(object? sender, ReturnedToTitleEventArgs e)
    {
        // A split-screen player dropping out leaves the session running for the main screen.
        if (Context.ScreenId != 0)
            return;

        config.LeaveHost();
        ApplyEffectiveConfig();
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
                ConfigSync.Prepare(config.Own),
                ConfigSync.PushType,
                modIDs: new[] { ModManifest.UniqueID },
                playerIDs: new[] { e.FromPlayerID });
        }
        else if (e.Type == ConfigSync.PushType)
        {
            if (ConfigSync.TryRead(e.ReadAs<ConfigSyncMessage>(), out ModConfig synced))
            {
                // Screens on the host's computer share Own, but each caches its own building data, so they only refresh.
                if (!Context.IsOnHostComputer)
                {
                    // A join abandoned before loading never returns to the title. SaveLoaded requests the settings anyway.
                    if (!Context.IsWorldReady)
                        return;
                    config.JoinHost(synced);
                }
                ApplyEffectiveConfig();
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
                if (LoadConfig() is not ModConfig loaded)
                    break;
                config.SetOwn(loaded);
                ApplyEffectiveConfig();
                BroadcastConfig();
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
            reset: () => config.SetOwn(new ModConfig()),
            save: SaveOwnConfig);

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
            getValue: () => config.Own.Builder,
            setValue: value => config.Own.Builder = value,
            name: () => GetText("gmcm.builder.name"),
            tooltip: () => GetText("gmcm.builder.tooltip"),
            allowedValues: BuildingCatalog.Builders.ToArray(),
            formatAllowedValue: builder => GetText("builder." + builder),
            fieldId: nameof(ModConfig.Builder));
        api.AddNumberOption(
            mod: ModManifest,
            getValue: () => config.Own.BuildDays,
            setValue: value => config.Own.BuildDays = value,
            name: () => GetText("gmcm.build_days.name"),
            tooltip: () => GetText("gmcm.build_days.tooltip"),
            min: ConfigRules.MinBuildDays,
            max: ConfigRules.MaxBuildDays,
            interval: 1,
            fieldId: nameof(ModConfig.BuildDays));
        api.AddNumberOption(
            mod: ModManifest,
            getValue: () => (float)config.Own.PriceMultiplier,
            setValue: value => config.Own.PriceMultiplier = value,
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
            () => config.Own.RequireMaterials,
            value => config.Own.RequireMaterials = value,
            nameof(ModConfig.RequireMaterials));
        AddBoolOption(
            "gmcm.winter_snow.name",
            "gmcm.winter_snow.tooltip",
            () => config.Own.WinterSnow,
            value => config.Own.WinterSnow = value,
            nameof(ModConfig.WinterSnow));
        AddBoolOption(
            "gmcm.animated_smoke.name",
            "gmcm.animated_smoke.tooltip",
            () => config.Own.AnimatedSmoke,
            value => config.Own.AnimatedSmoke = value,
            nameof(ModConfig.AnimatedSmoke));

        api.AddSectionTitle(ModManifest, () => GetText("gmcm.section.function"));
        api.AddNumberOption(
            mod: ModManifest,
            getValue: () => config.Own.TankHayCapacity,
            setValue: value => config.Own.TankHayCapacity = value,
            name: () => GetText("gmcm.tank_hay.name"),
            tooltip: () => GetText("gmcm.tank_hay.tooltip"),
            min: ConfigRules.MinTankHayCapacity,
            max: ConfigRules.MaxTankHayCapacity,
            interval: 40,
            fieldId: nameof(ModConfig.TankHayCapacity));
        api.AddNumberOption(
            mod: ModManifest,
            getValue: () => config.Own.FactoryDailyLimit,
            setValue: value => config.Own.FactoryDailyLimit = value,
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
                getValue: () => BuildingCatalog.IsEnabled(config.Own, captured),
                setValue: value =>
                {
                    config.Own.Buildings ??= new Dictionary<string, bool>();
                    config.Own.Buildings[captured.Key] = value;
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
                    ["SteelBarName"] = GetText("item.steel_bar.name"),
                    ["SteelBarDescription"] = GetText("item.steel_bar.description"),
                },
                AssetLoadPriority.Exclusive);
            return;
        }

        if (e.NameWithoutLocale.IsEquivalentTo(ItemsAsset))
        {
            e.LoadFromModFile<Texture2D>("assets/Items.png", AssetLoadPriority.Low);
            return;
        }

        if (e.NameWithoutLocale.IsEquivalentTo("Data/Objects"))
        {
            e.Edit(asset => asset.AsDictionary<string, ObjectData>().Data[FactoryRecipes.SteelBarLocalId] = new ObjectData
            {
                Name = "Steel Bar",
                DisplayName = $"[LocalizedText {StringsAsset}:SteelBarName]",
                Description = $"[LocalizedText {StringsAsset}:SteelBarDescription]",
                Type = "Basic",
                Category = StardewValley.Object.metalResources,
                Price = 400,
                Texture = ItemsAsset,
                SpriteIndex = 0,
                Edibility = -300,
            });
            return;
        }

        if (e.NameWithoutLocale.IsEquivalentTo("Data/NPCGiftTastes"))
        {
            // Clint loves steel: append it to the loved item list, the second field of his entry.
            e.Edit(asset =>
            {
                var tastes = asset.AsDictionary<string, string>().Data;
                if (!tastes.TryGetValue("Clint", out string? entry))
                    return;
                string[] fields = entry.Split('/');
                if (fields.Length > 1)
                {
                    fields[1] = $"{fields[1]} {FactoryRecipes.SteelBarLocalId}".Trim();
                    tastes["Clint"] = string.Join("/", fields);
                }
            });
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
            if (spec.Key == BuildingCatalog.SmokestackKey)
                building.DefaultAction = SmokestackInfoAction;

            building.DrawLayers = new List<BuildingDrawLayer>();
            if (plan.AnimatedSmoke && spec.Smoke is { } smoke)
            {
                building.DrawLayers.Add(new BuildingDrawLayer
                {
                    Id = $"{plan.Id}_Smoke",
                    SourceRect = new Rectangle(0, spec.SpriteHeight, BuildingSpec.SmokeFrameWidth, BuildingSpec.SmokeFrameHeight),
                    DrawPosition = new Vector2(smoke.X, smoke.Y),
                    FrameCount = BuildingSpec.SmokeFrames,
                    FramesPerRow = 1,
                    FrameDuration = 180,
                    SortTileOffset = 0.1f,
                    // The factory chimney smokes only while its input chest holds anything; the smokestack always smokes.
                    OnlyDrawIfChestHasContents = spec.Key == BuildingCatalog.FactoryKey ? BuildingCatalog.InputChest : null,
                });
            }
            if (spec.Key == BuildingCatalog.FactoryKey)
                AddFactoryFunction(building, plan);

            data[plan.Id] = building;
        }
    }

    /// <summary>Give the factory an input chest and an output chest at its two door tiles, and the layers that show it working.</summary>
    private static void AddFactoryFunction(BuildingData building, BuildingPlan plan)
    {
        building.Chests = new List<BuildingChest>
        {
            new()
            {
                Id = BuildingCatalog.InputChest,
                Type = BuildingChestType.Load,
                Sound = "doorCreak",
                InvalidItemMessage = $"[LocalizedText {StringsAsset}:FactoryInvalidItem]",
                InvalidCountMessage = $"[LocalizedText {StringsAsset}:FactoryInvalidCount]",
                ChestFullMessage = $"[LocalizedText {StringsAsset}:FactoryFull]",
            },
            new()
            {
                Id = BuildingCatalog.OutputChest,
                Type = BuildingChestType.Collect,
                Sound = "doorCreak",
            },
        };
        building.ActionTiles = new List<BuildingActionTile>
        {
            new() { Id = "Default_Input", Tile = new Point(2, 3), Action = $"BuildingChest {BuildingCatalog.InputChest}" },
            new() { Id = "Default_Output", Tile = new Point(3, 3), Action = $"BuildingChest {BuildingCatalog.OutputChest}" },
        };
        building.DefaultAction = FactoryInfoAction;

        // The game checks the input chest's items against these rules. MaxDailyConversions 0 stops the game converting
        // anything itself: the mod runs the night (OnDayStarted) because a game rule takes one input and a fixed limit,
        // while steel takes two inputs and a smokestack doubles the limit.
        building.ItemConversions = FactoryRecipes.Ingredients
            .Select(input => new BuildingItemConversion
            {
                Id = $"{plan.Id}_{input.ItemId}",
                RequiredTags = new List<string> { input.Tag },
                RequiredCount = input.Count,
                MaxDailyConversions = 0,
                SourceChest = BuildingCatalog.InputChest,
                DestinationChest = BuildingCatalog.OutputChest,
                ProducedItems = new List<GenericSpawnItemDataWithCondition>(),
            })
            .ToList();

        foreach (ChestLayerSpec layer in new[] { BuildingCatalog.FactoryGlow, BuildingCatalog.FactoryCrate })
        {
            building.DrawLayers.Add(new BuildingDrawLayer
            {
                Id = $"{plan.Id}_{layer.Id}",
                SourceRect = new Rectangle(layer.SourceX, plan.Spec.LayerTop + layer.SourceY, layer.Width, layer.Height),
                DrawPosition = new Vector2(layer.DrawX, layer.DrawY),
                OnlyDrawIfChestHasContents = layer.Chest,
            });
        }
    }

    private BuildingPlan FactoryPlan => plans.Single(p => p.Spec.Key == BuildingCatalog.FactoryKey);

    private static bool IsBuilt(Building building, string id) =>
        building.buildingType.Value == id && building.daysOfConstructionLeft.Value <= 0;

    private static TileRect Footprint(Building building) =>
        new(building.tileX.Value, building.tileY.Value, building.tilesWide.Value, building.tilesHigh.Value);

    private static bool IsPowered(Building factory)
    {
        GameLocation? location = factory.GetParentLocation();
        if (location is null)
            return false;
        return FactoryPower.IsPowered(
            Footprint(factory),
            location.buildings.Where(b => IsBuilt(b, SmokestackId)).Select(Footprint));
    }

    private int NightlyLimit(Building factory) => FactoryPower.NightlyLimit(FactoryPlan.DailyConversions, IsPowered(factory));

    private static Dictionary<string, int> Stock(Chest chest) =>
        chest.Items
            .Where(item => item is not null)
            .GroupBy(item => item.QualifiedItemId)
            .ToDictionary(group => group.Key, group => group.Sum(item => item.Stack));

    /// <summary>The host runs every factory's night: inputs in, bars out, up to each factory's limit.</summary>
    private void OnDayStarted(object? sender, DayStartedEventArgs e)
    {
        if (Context.IsMainPlayer)
        {
            Utility.ForEachBuilding(building =>
            {
                if (IsBuilt(building, FactoryId))
                    RunFactoryNight(building);
                return true;
            });
        }
        RefreshFactoryLights();
    }

    private void RunFactoryNight(Building factory)
    {
        Chest? input = factory.GetBuildingChest(BuildingCatalog.InputChest);
        Chest? output = factory.GetBuildingChest(BuildingCatalog.OutputChest);
        if (input is null || output is null)
            return;

        foreach (FactoryRun run in FactoryRecipes.Plan(Stock(input), NightlyLimit(factory)))
        {
            int made = 0;
            for (int left = run.Count; left > 0;)
            {
                int batch = Math.Min(left, MaxStack);
                Item? rest = output.addItem(ItemRegistry.Create(run.Recipe.OutputItemId, batch));
                int stored = batch - (rest?.Stack ?? 0);
                made += stored;
                left -= batch;
                if (stored < batch)
                    break;
            }
            foreach (Ingredient ingredient in run.Recipe.Inputs)
                input.Items.ReduceId(ingredient.ItemId, ingredient.Count * made);
        }
        input.clearNulls();
    }

    private bool OnFactoryInfo(GameLocation location, string[] args, Farmer who, Point tile)
    {
        if (location.getBuildingAt(new Vector2(tile.X, tile.Y)) is not { } factory || !IsBuilt(factory, FactoryId))
            return false;

        int limit = NightlyLimit(factory);
        string text = GetText(IsPowered(factory) ? "factory.info.powered" : "factory.info.unpowered", new { limit });
        Chest? input = factory.GetBuildingChest(BuildingCatalog.InputChest);
        var waiting = input is null ? new List<string>() : Stock(input)
            .Select(pair => GetText("factory.info.item", new { count = pair.Value, name = ItemRegistry.GetDataOrErrorItem(pair.Key).DisplayName }))
            .ToList();
        text += " " + (waiting.Count == 0 ? GetText("factory.info.empty") : GetText("factory.info.waiting", new { items = string.Join(", ", waiting) }));
        Game1.drawObjectDialogue(text);
        return true;
    }

    private bool OnSmokestackInfo(GameLocation location, string[] args, Farmer who, Point tile)
    {
        if (location.getBuildingAt(new Vector2(tile.X, tile.Y)) is not { } stack || !IsBuilt(stack, SmokestackId))
            return false;

        TileRect footprint = Footprint(stack);
        bool powering = location.buildings.Any(b => IsBuilt(b, FactoryId) && FactoryPower.IsPowered(Footprint(b), new[] { footprint }));
        Game1.drawObjectDialogue(GetText(powering ? "smokestack.info.powering" : "smokestack.info.idle"));
        return true;
    }

    /// <summary>After dark, a working factory's windows light the ground around it. Lights are local to each player's screen.</summary>
    private void RefreshFactoryLights()
    {
        foreach (string id in litWindows)
            Game1.currentLightSources?.Remove(id);
        litWindows.Clear();

        if (!Context.IsWorldReady || Game1.currentLocation is not { } location || Game1.currentLightSources is null)
            return;
        if (Game1.timeOfDay < Game1.getStartingToGetDarkTime(location))
            return;

        foreach (Building factory in location.buildings.Where(b => IsBuilt(b, FactoryId)))
        {
            if (factory.GetBuildingChest(BuildingCatalog.InputChest) is not { } input || input.isEmpty())
                continue;

            // The sprite's bottom edge sits on the footprint's bottom edge; sprite pixels are 4 world pixels.
            float top = (factory.tileY.Value + factory.tilesHigh.Value) * 64f - FactorySpec.SpriteHeight * 4f;
            foreach ((int x, int y) in BuildingCatalog.FactoryWindowCentres)
            {
                string id = $"{FactoryId}_{factory.tileX.Value}_{factory.tileY.Value}_{x}";
                Game1.currentLightSources[id] = new LightSource(
                    id,
                    LightSource.sconceLight,
                    new Vector2(factory.tileX.Value * 64f + x * 4f, top + y * 4f),
                    1.2f,
                    new Color(0, 80, 160),
                    LightSource.LightContext.None,
                    0L,
                    location.NameOrUniqueName);
                litWindows.Add(id);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.Objects;
using StardewValley.Menus;

namespace IndustrialFarmBuildings.Capture;

/// <summary>Test-only SMAPI mod that creates a fresh farm at runtime, sets up the scenes and takes screenshots on Xvfb.</summary>
public sealed class CaptureMod : Mod
{
    private const string WarehouseId = "cjber.IndustrialFarmBuildings_Warehouse";
    private const string FactoryId = "cjber.IndustrialFarmBuildings_Factory";
    private const string StorageTankId = "cjber.IndustrialFarmBuildings_StorageTank";
    private const string SmokestackId = "cjber.IndustrialFarmBuildings_Smokestack";
    private const string SteelBarId = "(O)cjber.IndustrialFarmBuildings_SteelBar";

    private readonly string? outputDir = Environment.GetEnvironmentVariable("IFB_CAPTURE_OUT");

    private DateTime titleSeenAt;
    private bool createRequested;
    private bool saveLoaded;
    private int step;
    private DateTime stepAt;
    private int areaX;
    private int areaY;
    private int bottomY;
    private Building? warehouse;

    private const float FactoryMenuScale = 0.7f;
    private const float InteriorZoom = 1.5f;

    public override void Entry(IModHelper helper)
    {
        helper.Events.GameLoop.SaveLoaded += (_, _) =>
        {
            // A fresh profile starts fullscreen, which ignores window resizes and keeps a 1280px back buffer.
            Game1.options.setWindowedOption("Windowed");
            Game1.game1.SetWindowSize(1600, 900);
            Game1.game1.Window.Position = Microsoft.Xna.Framework.Point.Zero;
            this.saveLoaded = true;
            this.step = 0;
            this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(5);
            this.Monitor.Log($"world ready; location={Game1.currentLocation?.NameOrUniqueName} time={Game1.timeOfDay}", LogLevel.Info);
        };
        helper.Events.GameLoop.UpdateTicked += (_, _) => this.OnUpdateTicked();
        helper.Events.Display.Rendering += (_, _) => Game1.mouseCursorTransparency = 0f;
    }

    private void OnUpdateTicked()
    {
        if (!this.createRequested && Game1.activeClickableMenu is TitleMenu title)
        {
            if (this.titleSeenAt == default)
                this.titleSeenAt = DateTime.UtcNow;
            if (DateTime.UtcNow - this.titleSeenAt < TimeSpan.FromSeconds(2))
                return;
            this.createRequested = true;
            this.Monitor.Log("creating a new farm", LogLevel.Info);
            Game1.player.Name = Game1.player.displayName = "Ada";
            Game1.player.farmName.Value = "Juniper";
            Game1.player.favoriteThing.Value = "Tea";
            Game1.player.isCustomized.Value = true;
            Game1.whichFarm = 0;
            Game1.startingGameSeed = 424242UL;
            title.createdNewCharacter(skipIntro: true);
            Game1.saveOnNewDay = false;
            return;
        }

        if (!this.saveLoaded || DateTime.UtcNow < this.stepAt)
            return;

        try
        {
            this.RunStep();
        }
        catch (Exception ex)
        {
            this.Monitor.Log($"capture step {this.step} failed: {ex}", LogLevel.Error);
            Environment.Exit(1);
        }
    }

    private void RunStep()
    {
        switch (this.step)
        {
            case 0:
                this.PrepareWorld();
                this.Next(4);
                break;
            case 1:
                Game1.options.desiredUIScale = FactoryMenuScale;
                this.StageFactoryRefusal();
                this.Next(2);
                break;
            case 2:
                this.RefineOvernight();
                this.Next(2);
                break;
            case 3:
                this.TakeScreenshot("factory-output");
                Game1.options.desiredUIScale = 1f;
                CloseOverlays();
                this.LoadForTheNight();
                this.SetTime(2010);
                Game1.displayFarmer = false;
                SetZoom(1.15f);
                this.Next(2);
                break;
            case 4:
                this.FrameFactory(towardsStack: true);
                this.Next(3);
                break;
            case 5:
                this.CheckWindowsLit();
                this.TakeScreenshot("factory-dusk");
                SetZoom(1f);
                this.Next(2);
                break;
            case 6:
                this.FrameFactory(towardsStack: false);
                this.Next(3);
                break;
            case 7:
                this.TakeScreenshot("factory-dusk-wide");
                Game1.displayFarmer = true;
                // The game relights the scene only while no menu is open, so change the clock a step before the dialogue.
                this.SetTime(1650);
                this.Next(2);
                break;
            case 8:
                this.ShowFactoryInfo();
                this.Next(2);
                break;
            case 9:
                this.TakeScreenshot("factory-info");
                CloseOverlays();
                this.SetTime(1840);
                this.FrameFarm();
                this.Next(3);
                break;
            case 10:
                this.TakeScreenshot("farm-buildings");
                this.SetTime(1300);
                this.SetSeason("winter");
                this.FrameFarm();
                this.Next(2);
                break;
            case 11:
                this.TakeScreenshot("winter");
                this.SetTime(1000);
                this.SetSeason("spring");
                GiveBuildMaterials();
                this.OpenRobinMenu(FactoryId);
                this.Next(2);
                break;
            case 12:
                this.TakeScreenshot("robin-build-menu-factory");
                CloseOverlays();
                this.CheckTankHay();
                SetZoom(2f);
                this.Next(3);
                break;
            case 13:
                this.ShowTankHay();
                this.Next(2);
                break;
            case 14:
                this.TakeScreenshot("storage-tank");
                CloseOverlays();
                SetZoom(InteriorZoom);
                this.EnterWarehouse();
                this.Next(4);
                break;
            case 15:
                this.FrameInterior();
                this.Next(2);
                break;
            case 16:
                this.TakeScreenshot("warehouse-interior");
                SetZoom(1f);
                this.ReturnToFarmForConfig();
                this.Next(4);
                break;
            case 17:
                this.OpenConfigMenu();
                this.Next(2);
                break;
            case 18:
                this.TakeScreenshot("gmcm-settings");
                this.Monitor.Log("capture complete", LogLevel.Info);
                this.Next(2);
                break;
            case 19:
                Environment.Exit(0);
                break;
        }
    }

    private void Next(int seconds)
    {
        this.step++;
        this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(seconds);
    }

    private static void SetZoom(float zoom)
    {
        Game1.options.desiredBaseZoomLevel = zoom;
        Game1.forceSnapOnNextViewportUpdate = true;
    }

    private void PrepareWorld()
    {
        Game1.timeOfDay = 1000;
        Game1.isRaining = false;
        Game1.isSnowing = false;
        Game1.isDebrisWeather = false;
        Game1.isLightning = false;
        Game1.displayHUD = false;
        Game1.options.showClearBackgrounds = true;
        Game1.options.desiredUIScale = 1f;
        Game1.currentSeason = "spring";
        Game1.setGraphicsForSeason();
        ClearHudMessages();
        Game1.player.mailReceived.Remove("Demetrius_Introduction");
        CloseOverlays();

        Farm farm = Game1.getFarm();
        if (farm is null)
            throw new InvalidOperationException("farm location missing");
        if (!Game1.buildingData.ContainsKey(WarehouseId))
            throw new InvalidOperationException($"missing building data {WarehouseId}");

        Game1.player.Money = 100000;
        Game1.player.MaxItems = 36;
        while (Game1.player.Items.Count < Game1.player.MaxItems)
            Game1.player.Items.Add(null!);
        GiveBuildMaterials();
        this.Monitor.Log($"inventory slots={Game1.player.Items.Count} wood={Game1.player.Items.ContainsId("(O)388", 350)} stone={Game1.player.Items.ContainsId("(O)390", 400)} iron={Game1.player.Items.ContainsId("(O)335", 20)}", LogLevel.Info);

        int mapW = farm.map.Layers[0].LayerWidth;
        int mapH = farm.map.Layers[0].LayerHeight;
        this.Monitor.Log($"farm map {mapW}x{mapH}, buildings={farm.buildings.Count}", LogLevel.Info);

        int bandY0 = Math.Max(2, mapH / 2 - 12);
        int bandY1 = Math.Min(mapH - 3, mapH / 2 + 18);
        this.ClearRect(farm, 2, mapW - 3, bandY0, bandY1);
        this.FindArea(farm, mapW, bandY0, bandY1);

        this.bottomY = this.areaY + 8;
        this.ClearRect(farm, this.areaX - 3, this.areaX + 21 + 3, this.areaY - 4, this.bottomY + 4);
        this.Place(farm, WarehouseId, this.areaX, this.bottomY - 3, out this.warehouse);
        this.Place(farm, FactoryId, this.areaX + 8, this.bottomY - 3, out _);
        // The smokestack stands one tile from the factory, inside its reach, so the factory runs powered.
        this.Place(farm, SmokestackId, this.areaX + 15, this.bottomY - 1, out _);
        this.Place(farm, StorageTankId, this.areaX + 18, this.bottomY - 2, out _);
        this.Dress(farm, winter: false);

        Game1.viewportFreeze = false;
        Game1.warpFarmer("Farm", this.areaX + 3, this.bottomY + 1, 2);
        Game1.player.FacingDirection = 2;
        ClearHudMessages();

        this.Monitor.Log(
            $"placed buildings at area {this.areaX},{this.areaY} bottomY={this.bottomY}; warehouse={this.warehouse?.tileX.Value},{this.warehouse?.tileY.Value} indoors={this.warehouse?.GetIndoors()?.NameOrUniqueName ?? "none"}",
            LogLevel.Info);
    }

    private void ClearRect(Farm farm, int x0, int x1, int y0, int y1)
    {
        var objects = farm.objects.Keys.Where(p => p.X >= x0 && p.X <= x1 && p.Y >= y0 && p.Y <= y1).ToList();
        foreach (Vector2 key in objects)
            farm.objects.Remove(key);
        var features = farm.terrainFeatures.Keys.Where(p => p.X >= x0 && p.X <= x1 && p.Y >= y0 && p.Y <= y1).ToList();
        foreach (Vector2 key in features)
            farm.terrainFeatures.Remove(key);
        foreach (var feature in farm.largeTerrainFeatures.Where(f => f.Tile.X >= x0 && f.Tile.X <= x1 && f.Tile.Y >= y0 && f.Tile.Y <= y1).ToList())
            farm.largeTerrainFeatures.Remove(feature);
        foreach (var clump in farm.resourceClumps.Where(c => c.Tile.X >= x0 && c.Tile.X <= x1 && c.Tile.Y >= y0 && c.Tile.Y <= y1).ToList())
            farm.resourceClumps.Remove(clump);
    }

    /// <summary>Make the cleared area a lived-in farm: a stone road, a fence, crop beds (spring only), trees, a scarecrow, machines and grass.</summary>
    private void Dress(Farm farm, bool winter)
    {
        int ax = this.areaX;
        int by = this.bottomY;
        this.ClearRect(farm, ax - 3, ax + 24, by - 12, by + 4);
        var taken = new HashSet<Point>();
        var random = new Random(11);

        bool Free(int dx, int dy) => !taken.Contains(new Point(dx, dy)) && farm.getBuildingAt(new Vector2(ax + dx, by + dy)) is null;

        void Feature(int dx, int dy, StardewValley.TerrainFeatures.TerrainFeature feature)
        {
            if (!Free(dx, dy))
                return;
            farm.terrainFeatures[new Vector2(ax + dx, by + dy)] = feature;
            taken.Add(new Point(dx, dy));
        }

        void Thing(int dx, int dy, StardewValley.Object thing)
        {
            if (!Free(dx, dy))
                return;
            var tile = new Vector2(ax + dx, by + dy);
            thing.TileLocation = tile;
            farm.objects[tile] = thing;
            taken.Add(new Point(dx, dy));
        }

        for (int dx = -3; dx <= 24; dx++)
        {
            Feature(dx, 1, new StardewValley.TerrainFeatures.Flooring("8"));
            if (dx < 2 || dx > 4)
                Thing(dx, 3, new Fence(new Vector2(ax + dx, by + 3), "322", false));
            else
                Feature(dx, 2, new StardewValley.TerrainFeatures.Flooring("8"));
        }

        void Bed(int x0, int x1, int y0, int y1, string[] seeds)
        {
            if (winter)
                return;
            for (int dy = y0; dy <= y1; dy++)
            {
                for (int dx = x0; dx <= x1; dx++)
                {
                    var crop = new StardewValley.Crop(seeds[(dy - y0) % seeds.Length], ax + dx, by + dy, farm);
                    crop.growCompletely();
                    Feature(dx, dy, new StardewValley.TerrainFeatures.HoeDirt(1, crop));
                }
            }
        }

        Bed(-2, 5, -9, -7, new[] { "472", "474", "477" });
        Bed(14, 18, -9, -5, new[] { "475", "477" });
        Thing(6, -8, ItemRegistry.Create<StardewValley.Object>("(BC)8"));

        Thing(7, 0, ItemRegistry.Create<StardewValley.Object>("(BC)130"));
        Thing(-1, 0, ItemRegistry.Create<StardewValley.Object>("(BC)130"));
        Thing(14, 0, ItemRegistry.Create<StardewValley.Object>("(BC)12"));
        Thing(21, 0, ItemRegistry.Create<StardewValley.Object>("(BC)12"));

        foreach ((int dx, int dy, string id) in new[] { (-2, -4, "1"), (-2, 2, "2"), (22, -5, "3"), (22, 2, "1"), (7, -7, "2"), (-3, -8, "3"), (23, -9, "2") })
            Feature(dx, dy, new StardewValley.TerrainFeatures.Tree(id, 5));

        for (int dy = -11; dy <= 3; dy++)
        {
            for (int dx = -3; dx <= 24; dx++)
            {
                if (random.NextDouble() < 0.14)
                    Feature(dx, dy, new StardewValley.TerrainFeatures.Grass(1, random.Next(2, 5)));
            }
        }
    }

    private void FindArea(Farm farm, int mapW, int y0, int y1)
    {
        const int needW = 21;
        const int needH = 9;
        for (int y = y0; y + needH - 1 <= y1; y++)
        {
            for (int x = 20; x + needW - 1 < mapW - 3; x++)
            {
                bool ok = true;
                for (int dy = 0; dy < needH && ok; dy++)
                {
                    for (int dx = 0; dx < needW && ok; dx++)
                    {
                        if (!this.IsClearGround(farm, x + dx, y + dy))
                            ok = false;
                    }
                }
                if (ok)
                {
                    this.areaX = x;
                    this.areaY = y;
                    return;
                }
            }
        }
        throw new InvalidOperationException("no clear 24x9 area found on the farm");
    }

    private bool IsClearGround(Farm farm, int x, int y)
    {
        if (farm.getBuildingAt(new Vector2(x, y)) is not null)
            return false;
        if (string.Equals(farm.doesTileHavePropertyNoNull(x, y, "Water", "Back"), "T", StringComparison.OrdinalIgnoreCase))
            return false;
        if (string.Equals(farm.doesTileHavePropertyNoNull(x, y, "Water", "Buildings"), "T", StringComparison.OrdinalIgnoreCase))
            return false;
        string buildable = farm.doesTileHavePropertyNoNull(x, y, "Buildable", "Back");
        if (string.Equals(buildable, "f", StringComparison.OrdinalIgnoreCase) || string.Equals(buildable, "false", StringComparison.OrdinalIgnoreCase))
            return false;
        string diggable = farm.doesTileHaveProperty(x, y, "Diggable", "Back");
        return string.Equals(buildable, "t", StringComparison.OrdinalIgnoreCase)
            || string.Equals(buildable, "true", StringComparison.OrdinalIgnoreCase)
            || diggable is not null;
    }

    private void Place(Farm farm, string id, int x, int y, out Building created)
    {
        if (!farm.buildStructure(id, new Vector2(x, y), Game1.player, out created, magicalConstruction: true, skipSafetyChecks: true))
            throw new InvalidOperationException($"could not place {id} at {x},{y}");
        created.ReloadBuildingData(forUpgrade: false, forConstruction: true);
        created.load();
        this.Monitor.Log($"placed {id} at {x},{y} size={created.tilesWide.Value}x{created.tilesHigh.Value} door={created.humanDoor.Value}", LogLevel.Info);
    }

    private void FrameFarm()
    {
        Game1.displayHUD = false;
        ClearHudMessages();
        CloseOverlays();
        GameLocation farm = Game1.getFarm();
        if (Game1.currentLocation != farm)
            Game1.currentLocation = farm;
        int tileX = this.areaX + 11;
        int tileY = this.bottomY + 1;
        Game1.player.currentLocation = farm;
        Game1.player.Position = new Vector2(tileX * 64, tileY * 64 - (Game1.player.Sprite.getHeight() - 32) + 16);
        Game1.player.faceDirection(2);
        long bottomPixel = (this.bottomY + 1) * 64L;
        int left = this.areaX * 64 - 128;
        int top = (int)(bottomPixel - 11.2 * 64);
        Game1.viewportFreeze = true;
        Game1.viewport.Location = new xTile.Dimensions.Location(left, top);
        this.Monitor.Log($"framed farm viewport {left},{top} player={Game1.player.TilePoint.X},{Game1.player.TilePoint.Y} location={Game1.currentLocation?.NameOrUniqueName}", LogLevel.Info);
    }

    private Building Factory => Game1.getFarm().getBuildingByType(FactoryId) ?? throw new InvalidOperationException("factory missing");

    private Building StorageTank => Game1.getFarm().getBuildingByType(StorageTankId) ?? throw new InvalidOperationException("tank missing");

    private void HoldItem(string itemId, int count)
    {
        Item item = ItemRegistry.Create(itemId, count);
        Game1.player.addItemToInventory(item);
        Game1.player.CurrentToolIndex = Game1.player.Items.ToList().FindIndex(i => i?.QualifiedItemId == item.QualifiedItemId);
        if (Game1.player.CurrentItem?.QualifiedItemId != item.QualifiedItemId)
            throw new InvalidOperationException($"could not hold {itemId}");
    }

    /// <summary>Click a building tile the way the player does.</summary>
    private bool ClickBuildingTile(Building building, int dx, int dy)
    {
        Game1.player.currentLocation = Game1.getFarm();
        Game1.player.setTileLocation(new Vector2(building.tileX.Value + dx, building.tileY.Value + building.tilesHigh.Value + 1));
        return building.doAction(new Vector2(building.tileX.Value + dx, building.tileY.Value + dy), Game1.player);
    }

    private void StageFactoryRefusal()
    {
        Building factory = this.Factory;
        Game1.viewportFreeze = false;
        this.HoldItem("(O)388", 12);
        bool handled = this.ClickBuildingTile(factory, 2, 3);
        Chest input = factory.GetBuildingChest("Input") ?? throw new InvalidOperationException("factory has no Input chest");
        this.Monitor.Log($"wood on input door: handled={handled} chestItems={input.Items.Count(i => i is not null)} dialogue={Game1.dialogueUp} menu={Game1.activeClickableMenu?.GetType().Name ?? "none"}", LogLevel.Info);
        if (input.Items.Count(i => i is not null) != 0)
            throw new InvalidOperationException("factory accepted wood");
        if (!Game1.hudMessages.Any(m => !string.IsNullOrEmpty(m.message) && !m.message.Contains("Strings:") && !m.message.Contains("LocalizedText")))
            throw new InvalidOperationException("factory refusal showed no translated message");
    }

    /// <summary>Enough wood, stone, clay, iron and hardwood for every building, so Robin's menu shows them affordable.</summary>
    private static void GiveBuildMaterials()
    {
        foreach ((string id, int count) in new[] { ("(O)388", 350), ("(O)390", 400), ("(O)330", 50), ("(O)335", 20), ("(O)709", 10) })
            Game1.player.addItemToInventory(ItemRegistry.Create(id, count));
    }

    /// <summary>Replace the test materials with the gear of a farmer a few days in: tools, seeds, some wood and stone.</summary>
    private static void StockBackpack()
    {
        for (int i = 0; i < Game1.player.Items.Count; i++)
        {
            if (Game1.player.Items[i] is not StardewValley.Tool)
                Game1.player.Items[i] = null!;
        }
        foreach ((string id, int count) in new[] { ("(O)472", 15), ("(O)388", 112), ("(O)390", 96), ("(O)382", 12), ("(O)78", 4), ("(O)16", 3) })
            Game1.player.addItemToInventory(ItemRegistry.Create(id, count));
        Game1.player.CurrentToolIndex = 0;
        Game1.player.showNotCarrying();
    }

    private void RefineOvernight()
    {
        CloseOverlays();
        StockBackpack();
        Building factory = this.Factory;
        Chest input = factory.GetBuildingChest("Input")!;
        // 150 copper ore makes 30 bars, over the unpowered limit of 25, so the smokestack's boost shows in the count.
        // The 3 extra copper ore and the odd iron bar are not whole batches, so the door leaves them in the backpack.
        // The coal joins the 12 the backpack already holds, so all 22 go in.
        this.Load(factory, ("(O)378", 150), ("(O)380", 30), ("(O)384", 20), ("(O)386", 10), ("(O)378", 3), ("(O)335", 21), ("(O)382", 10));
        string loaded = Contents(input);
        if (loaded != "(O)378x150,(O)380x30,(O)384x20,(O)386x10,(O)335x20,(O)382x22")
            throw new InvalidOperationException($"unexpected factory input {loaded}");

        // Run the night the way the game does: the mod's DayStarted handler refines every built factory.
        this.RunModDayStarted();
        Chest output = factory.GetBuildingChest("Output") ?? throw new InvalidOperationException("factory has no Output chest");
        string made = Contents(output);
        string left = Contents(input);
        this.Monitor.Log($"overnight: output=[{made}] input left=[{left}]", LogLevel.Info);
        if (made != $"(O)334x30,(O)335x6,(O)336x4,(O)337x2,{SteelBarId}x10")
            throw new InvalidOperationException($"unexpected factory output {made}");
        // Steel is limited by the 20 iron bars, so 12 of the 22 coal wait for the next night.
        if (left != "(O)382x12")
            throw new InvalidOperationException($"unexpected factory leftovers {left}");
        Game1.viewportFreeze = true;
        bool opened = this.ClickBuildingTile(factory, 3, 3);
        Game1.viewportFreeze = true;
        Game1.viewport.Location = new xTile.Dimensions.Location(factory.tileX.Value * 64 - 1000, (this.bottomY + 1) * 64 - (int)(11.2 * 64));
        if (Game1.activeClickableMenu is ItemGrabMenu menu)
        {
            // The chest menu is centred; slide it left so the factory stays in view beside it.
            menu.gameWindowSizeChanged(new Rectangle(0, 0, 1600, 900), new Rectangle(0, 0, 1000, 900));
        }
        Game1.player.CurrentToolIndex = 0;
        Game1.player.showNotCarrying();
        ClearHudMessages();
        if (Game1.activeClickableMenu is not ItemGrabMenu)
            throw new InvalidOperationException("factory output chest did not open");
        this.Monitor.Log($"output door: handled={opened} menu={Game1.activeClickableMenu?.GetType().Name ?? "none"}", LogLevel.Info);
    }

    private static string Contents(Chest chest) =>
        string.Join(",", chest.Items.Where(i => i is not null).Select(i => $"{i.QualifiedItemId}x{i.Stack}"));

    /// <summary>Hold each stack and click the factory's input door with it, the way the player loads it.</summary>
    private void Load(Building factory, params (string Id, int Count)[] stacks)
    {
        Chest input = factory.GetBuildingChest("Input")!;
        foreach ((string id, int count) in stacks)
        {
            this.HoldItem(id, count);
            bool handled = this.ClickBuildingTile(factory, 2, 3);
            this.Monitor.Log($"loaded {id}x{count}: handled={handled} chestItems={Contents(input)}", LogLevel.Info);
            CloseOverlays();
        }
    }

    private void RunModDayStarted()
    {
        IModInfo info = this.Helper.ModRegistry.Get("cjber.IndustrialFarmBuildings") ?? throw new InvalidOperationException("mod not loaded");
        object mod = info.GetType().GetProperty("Mod")?.GetValue(info) ?? throw new InvalidOperationException("mod instance missing");
        MethodInfo handler = mod.GetType().GetMethod("OnDayStarted", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("OnDayStarted missing");
        handler.Invoke(mod, new object?[] { null, null });
    }

    /// <summary>Leave the next night's work in the input chest so the windows glow and the chimney smokes.</summary>
    private void LoadForTheNight()
    {
        StockBackpack();
        this.Load(this.Factory, ("(O)380", 25), ("(O)335", 8), ("(O)382", 4));
        Game1.player.CurrentToolIndex = 0;
        Game1.player.showNotCarrying();
    }

    /// <summary>Set the clock; the game recomputes the light every frame and the mod relights the windows on the change.</summary>
    private void SetTime(int time)
    {
        Game1.timeOfDay = time;
        Game1.gameTimeInterval = 0;
    }

    /// <summary>Frame the factory and smokestack from the road: close on both, or wider with the crop beds and trees.</summary>
    private void FrameFactory(bool towardsStack)
    {
        CloseOverlays();
        ClearHudMessages();
        Building factory = this.Factory;
        int baseY = (factory.tileY.Value + factory.tilesHigh.Value) * 64;
        float centreTiles = towardsStack ? factory.tileX.Value + 4.5f : factory.tileX.Value + 2f;
        int left = (int)(centreTiles * 64 - Game1.viewport.Width / 2.0);
        int top = baseY + (towardsStack ? 150 : 250) - Game1.viewport.Height;
        Game1.viewportFreeze = true;
        Game1.viewport.Location = new xTile.Dimensions.Location(left, top);
        this.Monitor.Log($"framed factory viewport {left},{top} size={Game1.viewport.Width}x{Game1.viewport.Height} time={Game1.timeOfDay}", LogLevel.Info);
    }

    private void CheckWindowsLit()
    {
        int lit = Game1.currentLightSources.Keys.Count(id => id.StartsWith(FactoryId + "_", StringComparison.Ordinal));
        this.Monitor.Log($"factory window lights={lit}", LogLevel.Info);
        if (lit != 4)
            throw new InvalidOperationException($"expected 4 lit factory windows after dark, found {lit}");
    }

    /// <summary>Click the factory wall: the mod explains the smokestack's boost and what waits in the input chest.</summary>
    private void ShowFactoryInfo()
    {
        Building factory = this.Factory;
        Game1.viewportFreeze = true;
        Game1.viewport.Location = new xTile.Dimensions.Location(
            (int)((factory.tileX.Value + 4) * 64 - Game1.viewport.Width / 2.0),
            (factory.tileY.Value + factory.tilesHigh.Value) * 64 + 300 - Game1.viewport.Height);
        bool handled = this.ClickBuildingTile(factory, 1, 2);
        Game1.player.Position = new Vector2((factory.tileX.Value + 1) * 64, (factory.tileY.Value + factory.tilesHigh.Value) * 64 - (Game1.player.Sprite.getHeight() - 32) + 16);
        Game1.player.faceDirection(0);
        var box = Game1.activeClickableMenu as DialogueBox;
        box?.finishTyping();
        string text = box?.getCurrentString() ?? "";
        this.Monitor.Log($"factory info: handled={handled} text={text}", LogLevel.Info);
        string ironOreName = ItemRegistry.GetDataOrErrorItem("(O)380").DisplayName;
        if (!handled || !text.Contains("50") || !text.Contains(ironOreName))
            throw new InvalidOperationException($"factory info dialogue wrong (handled={handled}, expected '{ironOreName}'): '{text}'");
    }

    /// <summary>Grass cut by the scythe reaches the farm's silos through Farm.tryToAddHay, so the tank must raise that cap.</summary>
    private void CheckTankHay()
    {
        Farm farm = Game1.getFarm();
        farm.piecesOfHay.Value = 0;
        int capacity = farm.GetHayCapacity();
        int overflow = farm.tryToAddHay(1000);
        this.Monitor.Log($"hay: capacity={capacity} overflow={overflow} piecesOfHay={farm.piecesOfHay.Value}", LogLevel.Info);
        if (capacity != 960 || farm.piecesOfHay.Value != 960 || overflow != 40)
            throw new InvalidOperationException("storage tank did not raise the hay capacity to 960");
        farm.piecesOfHay.Value = 0;
    }

    /// <summary>Click the tank the way a player does: the game reports how much hay it holds.</summary>
    private void ShowTankHay()
    {
        Farm farm = Game1.getFarm();
        Building tank = this.StorageTank;
        farm.piecesOfHay.Value = 300;
        Game1.viewportFreeze = true;
        Game1.viewport.Location = new xTile.Dimensions.Location(
            (int)((tank.tileX.Value + 1.5) * 64 - Game1.viewport.Width / 2.0),
            (tank.tileY.Value + tank.tilesHigh.Value) * 64 - 270);
        bool handled = this.ClickBuildingTile(tank, 1, tank.tilesHigh.Value - 1);
        Game1.player.Position = new Vector2((tank.tileX.Value + 2) * 64 + 8, (tank.tileY.Value + tank.tilesHigh.Value) * 64 - (Game1.player.Sprite.getHeight() - 32) + 16);
        Game1.player.faceDirection(0);
        Game1.player.CurrentToolIndex = 0;
        if (Game1.activeClickableMenu is not DialogueBox)
            throw new InvalidOperationException("storage tank click showed no hay dialogue");
        this.Monitor.Log($"tank click: handled={handled} hay={farm.piecesOfHay.Value} menu={Game1.activeClickableMenu?.GetType().Name ?? "none"} viewport={Game1.viewport.Width}x{Game1.viewport.Height}", LogLevel.Info);
        farm.piecesOfHay.Value = 0;
    }

    /// <summary>Switch the season and rebuild the farm scene so grass, trees and crops use that season.</summary>
    private void SetSeason(string season)
    {
        Game1.isSnowing = false;
        Game1.currentSeason = season;
        Game1.setGraphicsForSeason();
        this.Dress(Game1.getFarm(), winter: season == "winter");
    }

    private void OpenRobinMenu(string bluePrintId)
    {
        Game1.viewportFreeze = false;
        var menu = new CarpenterMenu("Robin", Game1.getFarm());
        int index = menu.Blueprints.FindIndex(b => b.Id == bluePrintId);
        this.Monitor.Log($"robin menu blueprints={menu.Blueprints.Count} target={bluePrintId} index={index} ids={string.Join(",", menu.Blueprints.Select(b => b.Id))}", LogLevel.Info);
        if (index < 0)
            throw new InvalidOperationException($"blueprint {bluePrintId} missing from Robin's menu");
        menu.SetNewActiveBlueprint(index);
        Game1.activeClickableMenu = menu;
        if (Game1.activeClickableMenu is not CarpenterMenu)
            throw new InvalidOperationException("Robin's menu did not open");
    }

    private void EnterWarehouse()
    {
        Farm farm = Game1.getFarm();
        this.warehouse ??= farm.getBuildingByType(WarehouseId);
        if (this.warehouse is null)
            throw new InvalidOperationException("warehouse building missing");
        GameLocation? interior = this.warehouse.GetIndoors();
        if (interior is null)
        {
            this.warehouse.ReloadBuildingData(forUpgrade: false, forConstruction: true);
            this.warehouse.load();
            interior = this.warehouse.GetIndoors();
        }
        if (interior is null)
            throw new InvalidOperationException("warehouse interior missing");

        var warp = interior.warps.FirstOrDefault(w => w.TargetName == farm.NameOrUniqueName || w.TargetName == "Farm");
        int x = warp?.X ?? interior.map.Layers[0].LayerWidth / 2;
        int y = 10;
        this.Monitor.Log(
            $"entering warehouse interior {interior.NameOrUniqueName} map={interior.map.DisplayWidth}x{interior.map.DisplayHeight} warps={string.Join(";", interior.warps.Select(w => $"{w.X},{w.Y}->{w.TargetName} {w.TargetX},{w.TargetY}"))} entry={x},{y}",
            LogLevel.Info);
        this.FurnishInterior(interior);
        CloseOverlays();
        Game1.viewportFreeze = false;
        Game1.warpFarmer(interior.NameOrUniqueName, x, y, 2, isStructure: true);
        Game1.player.FacingDirection = 2;
        ClearHudMessages();
    }

    /// <summary>Fill the floor the way a player would: a row of kegs, jars and furnaces along the back wall, chests beside them.</summary>
    private void FurnishInterior(GameLocation interior)
    {
        void Put(int x, int y, string id, string? held = null, bool ready = false, int minutes = 0)
        {
            var tile = new Vector2(x, y);
            var obj = ItemRegistry.Create<StardewValley.Object>(id);
            obj.TileLocation = tile;
            if (held is not null)
            {
                obj.heldObject.Value = ItemRegistry.Create<StardewValley.Object>(held);
                obj.MinutesUntilReady = minutes;
                obj.readyForHarvest.Value = ready;
            }
            interior.objects[tile] = obj;
        }

        for (int x = 2; x <= 5; x++)
            Put(x, 4, "(BC)12", "(O)348", ready: x % 2 == 0, minutes: x % 2 == 0 ? 0 : 900);
        Put(7, 4, "(BC)13", "(O)335", minutes: 30);
        Put(8, 4, "(BC)13", "(O)334", ready: true);
        for (int x = 10; x <= 13; x++)
            Put(x, 4, "(BC)15", "(O)342", ready: x != 11, minutes: x != 11 ? 0 : 600);
        Put(15, 4, "(BC)130");
        Put(16, 4, "(BC)130");
        Put(3, 7, "(BC)12", "(O)348", minutes: 700);
        Put(4, 7, "(BC)12", "(O)348", ready: true);
        Put(14, 7, "(BC)15", "(O)342", minutes: 400);
        Put(15, 7, "(BC)15", "(O)342", ready: true);
        Put(16, 7, "(BC)130");
    }

    private void FrameInterior()
    {
        Game1.displayHUD = false;
        CloseOverlays();
        Game1.player.showNotCarrying();
        Game1.player.CurrentToolIndex = 0;
        GameLocation? location = Game1.currentLocation;
        int mapW = location?.map.DisplayWidth ?? 1600;
        int mapH = location?.map.DisplayHeight ?? 900;
        int left = (mapW - Game1.viewport.Width) / 2;
        int top = 2 * 64;
        Game1.viewportFreeze = true;
        Game1.viewport.Location = new xTile.Dimensions.Location(left, top);
        foreach (string id in new[] { "(BC)12", "(BC)13", "(BC)15", "(BC)130" })
        {
            if (location is null || !location.objects.Values.Any(o => o.QualifiedItemId == id))
                throw new InvalidOperationException($"interior is missing {id}");
        }
        this.Monitor.Log($"interior location={location?.NameOrUniqueName} map={mapW}x{mapH} player={Game1.player.TilePoint.X},{Game1.player.TilePoint.Y} viewport={left},{top}", LogLevel.Info);
    }

    private void ReturnToFarmForConfig()
    {
        Game1.viewportFreeze = false;
        Game1.warpFarmer("Farm", this.areaX + 3, this.bottomY + 1, 2);
        ClearHudMessages();
    }

    private void OpenConfigMenu()
    {
        ClearHudMessages();
        IGenericModConfigMenuApi? configMenu = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        IManifest? mod = this.Helper.ModRegistry.Get("cjber.IndustrialFarmBuildings")?.Manifest;
        if (configMenu is null || mod is null)
        {
            this.Monitor.Log($"cannot open config menu (gmcm={configMenu is not null}, mod={mod is not null})", LogLevel.Error);
            return;
        }
        configMenu.OpenModMenu(mod);
        this.Monitor.Log($"opened config menu; activeMenu={Game1.activeClickableMenu?.GetType().Name ?? "none"}", LogLevel.Info);
    }

    private static void CloseOverlays()
    {
        if (Game1.activeClickableMenu is not null)
            Game1.exitActiveMenu();
        Game1.dialogueUp = false;
        Game1.currentSpeaker = null;
        Game1.eventUp = false;
        Game1.farmEvent = null;
        Game1.farmEventOverride = null;
        if (Game1.currentLocation?.currentEvent is { } currentEvent)
        {
            currentEvent.cleanup();
            Game1.currentLocation.currentEvent = null;
        }
        Game1.player?.forceCanMove();
    }

    private static void ClearHudMessages()
    {
        FieldInfo? field = typeof(Game1).GetField("hudMessages", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        if (field?.GetValue(null) is IList<HUDMessage> messages)
            messages.Clear();
    }

    private void TakeScreenshot(string name)
    {
        try
        {
            string dir = !string.IsNullOrEmpty(this.outputDir) ? this.outputDir : Path.Combine(Environment.CurrentDirectory, "docs", "screenshots");
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, name + ".png");
            using var process = Process.Start(new ProcessStartInfo
            {
                FileName = "import",
                ArgumentList = { "-window", "root", path },
                UseShellExecute = false,
                RedirectStandardError = true,
                RedirectStandardOutput = true
            });
            if (process is null)
            {
                this.Monitor.Log("failed to start import", LogLevel.Error);
                return;
            }
            process.WaitForExit(10000);
            if (process.ExitCode == 0)
                this.Monitor.Log($"saved screenshot {path} activeMenu={Game1.activeClickableMenu?.GetType().Name ?? "none"} location={Game1.currentLocation?.NameOrUniqueName}", LogLevel.Info);
            else
                this.Monitor.Log($"import failed: {process.StandardError.ReadToEnd()}", LogLevel.Error);
        }
        catch (Exception ex)
        {
            this.Monitor.Log($"screenshot {name} failed: {ex}", LogLevel.Error);
        }
    }
}

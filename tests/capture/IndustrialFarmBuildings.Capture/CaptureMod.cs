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

/// <summary>Test-only SMAPI mod that loads a fixed save, sets up the scenes and takes screenshots on Xvfb.</summary>
public sealed class CaptureMod : Mod
{
    private const string WarehouseId = "cjber.IndustrialFarmBuildings_Warehouse";
    private const string FactoryId = "cjber.IndustrialFarmBuildings_Factory";
    private const string StorageTankId = "cjber.IndustrialFarmBuildings_StorageTank";
    private const string SmokestackId = "cjber.IndustrialFarmBuildings_Smokestack";

    private readonly string? saveSlot = Environment.GetEnvironmentVariable("IFB_CAPTURE_SAVE");
    private readonly string? outputDir = Environment.GetEnvironmentVariable("IFB_CAPTURE_OUT");

    private DateTime titleSeenAt;
    private bool loadRequested;
    private bool saveLoaded;
    private int step;
    private DateTime stepAt;
    private int areaX;
    private int areaY;
    private int bottomY;
    private Building? warehouse;

    public override void Entry(IModHelper helper)
    {
        helper.Events.GameLoop.SaveLoaded += (_, _) =>
        {
            this.saveLoaded = true;
            this.step = 0;
            this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(5);
            this.Monitor.Log($"save loaded; location={Game1.currentLocation?.NameOrUniqueName} time={Game1.timeOfDay}", LogLevel.Info);
        };
        helper.Events.GameLoop.UpdateTicked += (_, _) => this.OnUpdateTicked();
    }

    private void OnUpdateTicked()
    {
        if (!this.loadRequested && this.saveSlot is not null && Game1.activeClickableMenu is TitleMenu)
        {
            if (this.titleSeenAt == default)
                this.titleSeenAt = DateTime.UtcNow;
            if (DateTime.UtcNow - this.titleSeenAt < TimeSpan.FromSeconds(2))
                return;
            this.loadRequested = true;
            this.Monitor.Log($"loading save {this.saveSlot}", LogLevel.Info);
            Game1.exitActiveMenu();
            SaveGame.Load(this.saveSlot);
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
                this.step = 1;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(4);
                break;
            case 1:
                this.FrameFarm();
                this.step = 2;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                break;
            case 2:
                this.TakeScreenshot("farm-buildings");
                this.SetWinter();
                this.step = 3;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                break;
            case 3:
                this.TakeScreenshot("winter");
                this.SetSpring();
                this.OpenRobinMenu(WarehouseId);
                this.step = 4;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                break;
            case 4:
                this.TakeScreenshot("robin-build-menu-warehouse");
                this.OpenRobinMenu(SmokestackId);
                this.step = 5;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                break;
            case 5:
                this.TakeScreenshot("robin-build-menu-smokestack");
                Game1.exitActiveMenu();
                this.StageFactoryRefusal();
                this.step = 6;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                break;
            case 6:
                this.RefineOvernight();
                this.step = 7;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                break;
            case 7:
                this.TakeScreenshot("factory-output");
                CloseOverlays();
                this.CheckTankHay();
                this.EnterWarehouse();
                this.step = 8;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(4);
                break;
            case 8:
                this.FrameInterior();
                this.step = 9;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(1);
                break;
            case 9:
                this.TakeScreenshot("warehouse-interior");
                this.ReturnToFarmForConfig();
                this.step = 10;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(4);
                break;
            case 10:
                this.OpenConfigMenu();
                this.step = 11;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                break;
            case 11:
                this.TakeScreenshot("gmcm-settings");
                this.Monitor.Log("capture complete", LogLevel.Info);
                this.step = 12;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                break;
            case 12:
                Environment.Exit(0);
                break;
        }
    }

    private void PrepareWorld()
    {
        Game1.timeOfDay = 1000;
        Game1.isRaining = false;
        Game1.isSnowing = false;
        Game1.isDebrisWeather = false;
        Game1.isLightning = false;
        Game1.displayHUD = false;
        this.SetSpring();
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
        foreach ((string id, int count) in new[] { ("(O)388", 350), ("(O)390", 400), ("(O)330", 50), ("(O)335", 20), ("(O)338", 10), ("(O)709", 10) })
            Game1.player.addItemToInventory(ItemRegistry.Create(id, count));
        this.Monitor.Log($"inventory slots={Game1.player.Items.Count} wood={Game1.player.Items.ContainsId("(O)388", 350)} stone={Game1.player.Items.ContainsId("(O)390", 400)} iron={Game1.player.Items.ContainsId("(O)335", 20)} quartz={Game1.player.Items.ContainsId("(O)338", 10)}", LogLevel.Info);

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
        this.Place(farm, StorageTankId, this.areaX + 15, this.bottomY - 2, out _);
        this.Place(farm, SmokestackId, this.areaX + 19, this.bottomY - 1, out _);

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
        int tileX = this.areaX + 3;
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
        Game1.player.CurrentToolIndex = Game1.player.Items.ToList().FindIndex(i => ReferenceEquals(i, item));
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
    }

    private void RefineOvernight()
    {
        CloseOverlays();
        Building factory = this.Factory;
        Chest input = factory.GetBuildingChest("Input")!;
        foreach ((string id, int count) in new[] { ("(O)378", 40), ("(O)380", 30), ("(O)384", 20), ("(O)386", 10), ("(O)378", 3) })
        {
            this.HoldItem(id, count);
            bool handled = this.ClickBuildingTile(factory, 2, 3);
            this.Monitor.Log($"loaded {id}x{count}: handled={handled} chestItems={string.Join(",", input.Items.Where(i => i is not null).Select(i => $"{i.QualifiedItemId}x{i.Stack}"))}", LogLevel.Info);
            CloseOverlays();
        }

        factory.dayUpdate(Game1.dayOfMonth);
        Chest output = factory.GetBuildingChest("Output") ?? throw new InvalidOperationException("factory has no Output chest");
        string made = string.Join(",", output.Items.Where(i => i is not null).Select(i => $"{i.QualifiedItemId}x{i.Stack}"));
        string left = string.Join(",", input.Items.Where(i => i is not null).Select(i => $"{i.QualifiedItemId}x{i.Stack}"));
        this.Monitor.Log($"overnight: output=[{made}] input left=[{left}]", LogLevel.Info);
        if (made != "(O)334x8,(O)335x6,(O)336x4,(O)337x2")
            throw new InvalidOperationException($"unexpected factory output {made}");
        Game1.viewportFreeze = false;
        bool opened = this.ClickBuildingTile(factory, 3, 3);
        this.Monitor.Log($"output door: handled={opened} menu={Game1.activeClickableMenu?.GetType().Name ?? "none"}", LogLevel.Info);
    }

    /// <summary>Grass cut by the scythe reaches the farm's silos through Farm.tryToAddHay, so the tank must raise that cap.</summary>
    private void CheckTankHay()
    {
        Farm farm = Game1.getFarm();
        farm.piecesOfHay.Value = 0;
        int capacity = farm.GetHayCapacity();
        int overflow = farm.tryToAddHay(1000);
        this.Monitor.Log($"hay: capacity={capacity} overflow={overflow} piecesOfHay={farm.piecesOfHay.Value}", LogLevel.Info);
        if (capacity != 480 || farm.piecesOfHay.Value != 480 || overflow != 520)
            throw new InvalidOperationException("storage tank did not raise the hay capacity to 480");
        farm.piecesOfHay.Value = 0;
    }

    private void SetWinter()
    {
        Game1.isSnowing = false;
        Game1.currentSeason = "winter";
        Game1.setGraphicsForSeason();
    }

    private void SetSpring()
    {
        Game1.currentSeason = "spring";
        Game1.setGraphicsForSeason();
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
        int y = warp is not null ? Math.Max(1, warp.Y - 3) : interior.map.Layers[0].LayerHeight - 4;
        this.Monitor.Log(
            $"entering warehouse interior {interior.NameOrUniqueName} map={interior.map.DisplayWidth}x{interior.map.DisplayHeight} warps={string.Join(";", interior.warps.Select(w => $"{w.X},{w.Y}->{w.TargetName} {w.TargetX},{w.TargetY}"))} entry={x},{y}",
            LogLevel.Info);
        CloseOverlays();
        Game1.viewportFreeze = false;
        Game1.warpFarmer(interior.NameOrUniqueName, x, y, 2, isStructure: true);
        Game1.player.FacingDirection = 2;
        ClearHudMessages();
    }

    private void FrameInterior()
    {
        Game1.displayHUD = false;
        CloseOverlays();
        GameLocation? location = Game1.currentLocation;
        int mapW = location?.map.DisplayWidth ?? 1600;
        int mapH = location?.map.DisplayHeight ?? 900;
        int left = (mapW - Game1.viewport.Width) / 2;
        int top = (mapH - Game1.viewport.Height) / 2;
        Game1.viewportFreeze = true;
        Game1.viewport.Location = new xTile.Dimensions.Location(left, top);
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

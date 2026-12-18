using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using IndustrialFarmBuildings.Core;
using Xunit;

namespace IndustrialFarmBuildings.Tests;

public class CatalogTests
{
    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "AGENTS.md")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root not found");
    }

    private static (int Width, int Height) PngSize(string path)
    {
        byte[] b = File.ReadAllBytes(path);
        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47 }, b[..4]);
        int Read(int o) => (b[o] << 24) | (b[o + 1] << 16) | (b[o + 2] << 8) | b[o + 3];
        return (Read(16), Read(20));
    }

    [Fact]
    public void CatalogHasWarehouseFactoryTankAndSmokestack()
    {
        Assert.Equal(new[] { "Warehouse", "Factory", "StorageTank", "Smokestack" }, BuildingCatalog.All.Select(s => s.Key));
    }

    [Fact]
    public void KeysAndIdsAreUniqueAndPrefixedWithModId()
    {
        var ids = BuildingCatalog.All.Select(BuildingCatalog.IdFor).ToList();
        Assert.Equal(ids.Count, ids.Distinct().Count());
        Assert.All(ids, id => Assert.StartsWith("cjber.IndustrialFarmBuildings_", id));
        Assert.All(BuildingCatalog.All, s => Assert.Matches("^[A-Za-z]+$", s.Key));
    }

    [Theory]
    [InlineData("Warehouse")]
    [InlineData("Factory")]
    [InlineData("StorageTank")]
    [InlineData("Smokestack")]
    public void TextureSheetMatchesSpec(string key)
    {
        BuildingSpec spec = BuildingCatalog.All.Single(s => s.Key == key);
        Assert.Equal(spec.SheetSize, PngSize(Path.Combine(RepoRoot(), "assets", key + ".png")));
    }

    [Fact]
    public void SpritesAreAtLeastAsTallAsTheirFootprint()
    {
        Assert.All(BuildingCatalog.All, s => Assert.True(s.SpriteHeight >= s.TilesHigh * BuildingSpec.TileSize, s.Key));
    }

    [Fact]
    public void SmokeFramesFitUnderEachSeasonColumn()
    {
        foreach (BuildingSpec s in BuildingCatalog.All.Where(s => s.Smoke is not null))
            Assert.True(BuildingSpec.SmokeFrameWidth <= s.SpriteWidth, s.Key);
    }

    [Fact]
    public void SmokeRisesFromTheTopOfTheSprite()
    {
        foreach (BuildingSpec s in BuildingCatalog.All.Where(s => s.Smoke is not null))
        {
            Assert.InRange(s.Smoke!.X, 0, s.SpriteWidth - BuildingSpec.SmokeFrameWidth);
            Assert.InRange(s.Smoke.Y, -BuildingSpec.SmokeFrameHeight, -BuildingSpec.SmokeFrameHeight / 2);
        }
    }

    [Fact]
    public void OnlyTheWarehouseHasADoorAndItIsOnTheBottomRow()
    {
        var withDoors = BuildingCatalog.All.Where(s => s.DoorTile is not null).ToList();
        BuildingSpec warehouse = Assert.Single(withDoors);
        Assert.Equal("Warehouse", warehouse.Key);
        Assert.Equal(warehouse.TilesHigh - 1, warehouse.DoorTile!.Value.Y);
        Assert.InRange(warehouse.DoorTile.Value.X, 0, warehouse.TilesWide - 1);
    }

    [Fact]
    public void MaterialsUseQualifiedObjectIdsAndPositiveAmounts()
    {
        TestTranslations translations = TestTranslations.Default;
        foreach (Material m in BuildingCatalog.All.SelectMany(s => s.Materials))
        {
            Assert.Matches(@"^\(O\)\d+$", m.ItemId);
            Assert.True(m.Amount > 0);
            string name = translations.Get(ModText.MaterialNameKey(m.ItemId));
            Assert.False(string.IsNullOrWhiteSpace(name));
            Assert.NotEqual(ModText.MaterialNameKey(m.ItemId), name);
        }
    }

    [Fact]
    public void CatalogMatchesTheDocumentedBuildings()
    {
        var expected = new Dictionary<string, (int Width, int Height, int Cost, string Materials)>
        {
            ["Warehouse"] = (7, 4, 15000, "350 Wood, 150 Stone, 10 Iron Bar"),
            ["Factory"] = (6, 4, 20000, "400 Stone, 50 Clay, 20 Iron Bar"),
            ["StorageTank"] = (3, 3, 6000, "15 Iron Bar, 100 Stone"),
            ["Smokestack"] = (2, 2, 4000, "200 Stone, 40 Clay, 10 Hardwood"),
        };

        foreach (BuildingSpec spec in BuildingCatalog.All)
        {
            var want = expected[spec.Key];
            Assert.Equal(want.Width, spec.TilesWide);
            Assert.Equal(want.Height, spec.TilesHigh);
            Assert.Equal(want.Cost, spec.BaseCost);
            Assert.Equal(want.Materials, string.Join(", ", spec.Materials.Select(m =>
                $"{m.Amount} {TestTranslations.Default.Get(ModText.MaterialNameKey(m.ItemId))}")));
        }
    }

    /// <summary>The construction menu draws costs at a fixed height: four lines of text above, the price and three materials below.</summary>
    [Fact]
    public void EveryBuildingFitsTheConstructionMenu()
    {
        foreach (BuildingSpec spec in BuildingCatalog.All)
        {
            Assert.InRange(spec.Materials.Count, 1, 3);
            Assert.InRange(TestTranslations.Default.Get(ModText.BuildingDescriptionKey(spec)).Length, 1, 90);
        }
    }

    [Fact]
    public void OnlyTheFactoryAndSmokestackHaveSmoke()
    {
        Assert.Equal(new[] { "Factory", "Smokestack" }, BuildingCatalog.All.Where(s => s.Smoke is not null).Select(s => s.Key));
    }

    [Fact]
    public void FactoryLayersSitInsideTheSheetAndTheSprite()
    {
        BuildingSpec factory = BuildingCatalog.All.Single(s => s.Key == BuildingCatalog.FactoryKey);
        foreach (ChestLayerSpec layer in new[] { BuildingCatalog.FactoryGlow, BuildingCatalog.FactoryCrate })
        {
            Assert.InRange(layer.SourceX + layer.Width, 1, factory.SpriteWidth);
            Assert.InRange(layer.SourceY + layer.Height, 1, factory.LayerHeight);
            Assert.InRange(layer.DrawX + layer.Width, 1, factory.SpriteWidth);
            Assert.InRange(layer.DrawY + layer.Height, 1, factory.SpriteHeight);
        }
        Assert.Equal(BuildingCatalog.InputChest, BuildingCatalog.FactoryGlow.Chest);
        Assert.Equal(BuildingCatalog.OutputChest, BuildingCatalog.FactoryCrate.Chest);
    }

    [Fact]
    public void ItemSheetHoldsOneSixteenPixelSprite()
    {
        Assert.Equal((16, 16), PngSize(Path.Combine(RepoRoot(), "assets", "Items.png")));
    }
}

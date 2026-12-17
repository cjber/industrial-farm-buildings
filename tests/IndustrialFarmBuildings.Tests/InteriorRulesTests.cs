using System.Collections.Generic;
using System.Linq;
using IndustrialFarmBuildings.Core;
using Xunit;

namespace IndustrialFarmBuildings.Tests;

public class InteriorRulesTests
{
    private static readonly BuildingSpec Warehouse = BuildingCatalog.All.Single(s => s.Key == "Warehouse");

    [Fact]
    public void WarehousePrefersBigShedWhenBothAreAvailable()
    {
        var available = new HashSet<string> { "Big Shed", "Shed" };
        Assert.Equal("Big Shed", InteriorRules.ResolveSource(Warehouse, available.Contains));
    }

    [Fact]
    public void WarehouseFallsBackToShedWhenBigShedIsMissing()
    {
        var available = new HashSet<string> { "Shed" };
        Assert.Equal("Shed", InteriorRules.ResolveSource(Warehouse, available.Contains));
    }

    [Fact]
    public void WarehouseHasNoInteriorWhenNeitherSourceExists()
    {
        Assert.Null(InteriorRules.ResolveSource(Warehouse, _ => false));
    }

    [Fact]
    public void DecorativeBuildingsNeverResolveAnInterior()
    {
        var available = new HashSet<string> { "Big Shed", "Shed" };
        foreach (BuildingSpec spec in BuildingCatalog.All.Where(s => s.Key != "Warehouse"))
            Assert.Null(InteriorRules.ResolveSource(spec, available.Contains));
    }

    [Fact]
    public void SourcesListBigShedBeforeShed()
    {
        Assert.Equal(new[] { "Big Shed", "Shed" }, InteriorRules.Sources);
    }
}

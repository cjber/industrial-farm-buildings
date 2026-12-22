using System.Collections.Generic;

namespace IndustrialFarmBuildings.Core;

public sealed class ModConfig
{
    /// <summary>Who builds them: <c>Robin</c> or <c>Wizard</c> (instant, magical construction menu).</summary>
    public string Builder { get; set; } = "Robin";

    /// <summary>Days of construction, 0 to 28. Wizard buildings always finish instantly.</summary>
    public int BuildDays { get; set; } = 2;

    /// <summary>Multiplier on every gold cost, 0 to 100.</summary>
    public double PriceMultiplier { get; set; } = 1.0;

    /// <summary>Whether construction needs materials as well as gold.</summary>
    public bool RequireMaterials { get; set; } = true;

    /// <summary>Snow on the roofs in winter.</summary>
    public bool WinterSnow { get; set; } = true;

    /// <summary>Animated smoke from the factory chimney and smokestack.</summary>
    public bool AnimatedSmoke { get; set; } = true;

    /// <summary>Hay the storage tank holds, like a silo. 0 makes the tank decorative.</summary>
    public int TankHayCapacity { get; set; } = 960;

    /// <summary>How many bars of each metal the factory refines per night.</summary>
    public int FactoryDailyLimit { get; set; } = 25;

    /// <summary>Which buildings appear in the construction menu. Switching one off hides it from the menu; any already built stay on the farm.</summary>
    public Dictionary<string, bool> Buildings { get; set; } = new()
    {
        ["Warehouse"] = true,
        ["Factory"] = true,
        ["StorageTank"] = true,
        ["Smokestack"] = true,
    };
}

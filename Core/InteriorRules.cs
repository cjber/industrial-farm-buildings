using System;
using System.Collections.Generic;

namespace IndustrialFarmBuildings.Core;

/// <summary>Chooses which vanilla building supplies an enterable building's interior.</summary>
public static class InteriorRules
{
    /// <summary>Vanilla buildings to reuse, best fit first.</summary>
    public static readonly IReadOnlyList<string> Sources = new[] { "Big Shed", "Shed" };

    /// <summary>Get the vanilla building ID to copy the interior from, or null when the building has no door or no source exists.</summary>
    public static string? ResolveSource(BuildingSpec spec, Func<string, bool> hasBuilding)
    {
        if (spec.DoorTile is null)
            return null;

        foreach (string source in Sources)
        {
            if (hasBuilding(source))
                return source;
        }
        return null;
    }
}

using System;
using System.Linq;

namespace IndustrialFarmBuildings.Core;

/// <summary>Translation keys and formatting for the mod's player-facing text.</summary>
public static class ModText
{
    public static string BuildingNameKey(BuildingSpec spec) => $"building.{spec.Key.ToLowerInvariant()}.name";

    public static string BuildingDescriptionKey(BuildingSpec spec) => $"building.{spec.Key.ToLowerInvariant()}.description";

    public static string MaterialNameKey(string itemId) => itemId switch
    {
        "(O)388" => "material.wood",
        "(O)390" => "material.stone",
        "(O)330" => "material.clay",
        "(O)335" => "material.iron_bar",
        "(O)338" => "material.refined_quartz",
        "(O)709" => "material.hardwood",
        _ => "material.unknown",
    };

    /// <summary>One console command line for a building, with every token translated.</summary>
    public static string Describe(BuildingPlan plan, Func<string, object?, string> getText)
    {
        string name = getText(BuildingNameKey(plan.Spec), null);
        string size = $"{plan.Spec.TilesWide}x{plan.Spec.TilesHigh}";
        string state = plan.Buildable
            ? getText("command.state.built_by", new { builder = plan.Builder })
            : getText("command.state.switched_off", null);
        string materials = plan.Materials.Count == 0
            ? getText("command.materials.none", null)
            : string.Join(", ", plan.Materials.Select(material => getText(
                "command.material",
                new
                {
                    amount = material.Amount,
                    name = getText(MaterialNameKey(material.ItemId), null),
                })));
        return getText("command.building", new { name, size, state, cost = plan.Cost, materials });
    }
}

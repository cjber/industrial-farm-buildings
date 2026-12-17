using System.Collections.Generic;

namespace IndustrialFarmBuildings.Core;

/// <summary>One factory rule: <see cref="InputCount"/> of <see cref="InputItemId"/> become one <see cref="OutputItemId"/> overnight.</summary>
/// <param name="InputItemId">Qualified item ID of the input, like <c>(O)378</c>.</param>
/// <param name="InputCount">How many inputs one output costs.</param>
/// <param name="OutputItemId">Qualified item ID of the output.</param>
public sealed record FactoryRecipe(string InputItemId, int InputCount, string OutputItemId)
{
    /// <summary>The context tag the game gives that item, used to match the input chest's contents.</summary>
    public string InputTag => ContextTag(InputItemId);

    /// <summary>The game's item context tag for a qualified object ID: <c>(O)378</c> becomes <c>id_o_378</c>.</summary>
    public static string ContextTag(string qualifiedId)
    {
        int close = qualifiedId.IndexOf(')');
        return $"id_{qualifiedId[1..close].ToLowerInvariant()}_{qualifiedId[(close + 1)..].ToLowerInvariant()}";
    }
}

/// <summary>What the brick factory refines: every ore into its bar without coal, at the furnace's five to one rate.</summary>
public static class FactoryRecipes
{
    public const int OreCount = 5;

    public static readonly IReadOnlyList<FactoryRecipe> All = new[]
    {
        new FactoryRecipe("(O)378", OreCount, "(O)334"),
        new FactoryRecipe("(O)380", OreCount, "(O)335"),
        new FactoryRecipe("(O)384", OreCount, "(O)336"),
        new FactoryRecipe("(O)386", OreCount, "(O)337"),
    };
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace IndustrialFarmBuildings.Core;

/// <summary>One input of a factory recipe: <see cref="Count"/> of a qualified item ID like <c>(O)378</c>.</summary>
public sealed record Ingredient(string ItemId, int Count)
{
    /// <summary>The context tag the game gives that item, used to match the input chest's contents.</summary>
    public string Tag => FactoryRecipe.ContextTag(ItemId);
}

/// <summary>One factory line: every set of <see cref="Inputs"/> becomes one <see cref="OutputItemId"/> overnight.</summary>
public sealed record FactoryRecipe(IReadOnlyList<Ingredient> Inputs, string OutputItemId)
{
    /// <summary>The game's item context tag for a qualified object ID: <c>(O)378</c> becomes <c>id_o_378</c>.</summary>
    public static string ContextTag(string qualifiedId)
    {
        int close = qualifiedId.IndexOf(')');
        return $"id_{qualifiedId[1..close].ToLowerInvariant()}_{qualifiedId[(close + 1)..].ToLowerInvariant()}";
    }
}

/// <summary>How many outputs one recipe makes tonight.</summary>
public sealed record FactoryRun(FactoryRecipe Recipe, int Count);

/// <summary>What the brick factory makes: every ore into its bar without coal, and steel from iron bars and coal.</summary>
public static class FactoryRecipes
{
    public const int OreCount = 5;
    public const int SteelIronBars = 2;
    public const int SteelCoal = 1;
    public const string SteelBarLocalId = BuildingCatalog.ModId + "_SteelBar";
    public const string SteelBarId = "(O)" + SteelBarLocalId;
    public const string IronBarId = "(O)335";
    public const string CoalId = "(O)382";

    public static readonly IReadOnlyList<FactoryRecipe> All = new[]
    {
        Ore("(O)378", "(O)334"),
        Ore("(O)380", IronBarId),
        Ore("(O)384", "(O)336"),
        Ore("(O)386", "(O)337"),
        new FactoryRecipe(new[] { new Ingredient(IronBarId, SteelIronBars), new Ingredient(CoalId, SteelCoal) }, SteelBarId),
    };

    /// <summary>Every item the input chest accepts, with the amount one output uses.</summary>
    public static IReadOnlyList<Ingredient> Ingredients => All.SelectMany(r => r.Inputs).ToList();

    private static FactoryRecipe Ore(string ore, string bar) => new(new[] { new Ingredient(ore, OreCount) }, bar);

    /// <summary>
    /// Plan one night: each recipe makes as many outputs as the stock covers, up to <paramref name="limit"/>.
    /// No two recipes share an input (<c>NoTwoRecipesShareAnIngredient</c> holds this), so each line draws on its own stock.
    /// </summary>
    /// <param name="stock">Items in the input chest, by qualified item ID.</param>
    /// <param name="limit">Most outputs of each recipe tonight.</param>
    public static IReadOnlyList<FactoryRun> Plan(IReadOnlyDictionary<string, int> stock, int limit)
    {
        var runs = new List<FactoryRun>();
        foreach (FactoryRecipe recipe in All)
        {
            int count = recipe.Inputs.Min(input => stock.TryGetValue(input.ItemId, out int have) ? have / input.Count : 0);
            count = Math.Min(count, Math.Max(0, limit));
            if (count > 0)
                runs.Add(new FactoryRun(recipe, count));
        }
        return runs;
    }
}

/// <summary>A building's footprint in farm tiles.</summary>
public readonly record struct TileRect(int X, int Y, int Width, int Height)
{
    /// <summary>Empty tiles between two footprints along the axis where they are furthest apart; 0 when they touch or overlap.</summary>
    public int GapTo(TileRect other)
    {
        int gapX = Math.Max(0, Math.Max(other.X - (X + Width), X - (other.X + other.Width)));
        int gapY = Math.Max(0, Math.Max(other.Y - (Y + Height), Y - (other.Y + other.Height)));
        return Math.Max(gapX, gapY);
    }
}

/// <summary>Smokestacks built beside a factory draw its furnaces harder.</summary>
public static class FactoryPower
{
    /// <summary>Most empty tiles between a smokestack and the factory for it to count.</summary>
    public const int Reach = 2;

    /// <summary>How much a powered factory multiplies its nightly limit.</summary>
    public const int Boost = 2;

    public static bool IsPowered(TileRect factory, IEnumerable<TileRect> smokestacks) =>
        smokestacks.Any(stack => factory.GapTo(stack) <= Reach);

    public static int NightlyLimit(int dailyLimit, bool powered) => powered ? dailyLimit * Boost : dailyLimit;
}

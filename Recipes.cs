using System.Collections.Generic;

namespace TheLastHerbalist;

public class Recipe
{
    public ItemData Result;
    public (ItemData Item, int Count)[] Ingredients;

    public bool CanBrew(Inventory inventory)
    {
        foreach (var (item, count) in Ingredients)
            if (inventory.Count(item) < count)
                return false;
        return true;
    }
}

public static class Recipes
{
    public static readonly List<Recipe> All = new()
    {
        new Recipe
        {
            Result = Items.SleepTea,
            Ingredients = new[] { (Items.Chamomile, 2) }
        },
        new Recipe
        {
            Result = Items.ColdTincture,
            Ingredients = new[] { (Items.Mint, 2), (Items.Chamomile, 1) }
        },
        new Recipe
        {
            Result = Items.FeverTincture,
            Ingredients = new[] { (Items.Wormwood, 2), (Items.Mint, 1) }
        },
    };
}

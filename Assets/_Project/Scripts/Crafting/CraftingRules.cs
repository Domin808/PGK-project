using System.Collections.Generic;

namespace PGK
{
    /// <summary>
    /// Decides whether a recipe can be crafted. Everything it needs to know comes from the data files, so a new recipe
    /// needs no changes here.
    /// </summary>
    public static class CraftingRules
    {
        /// <summary>
        /// Checks what the player cannot fix by gathering first: nobody should collect wood for a tool he already owns.
        /// </summary>
        /// <param name="stationLevel">The finished level of the building where the recipe would be crafted.</param>
        /// <returns><see cref="Refusal.None"/> when the hero can craft it now.</returns>
        public static Refusal Check(RecipeDefinition recipe, Inventory inventory, int stationLevel)
        {
            ItemAmount result = recipe.Result;
            if (result.IsBlank)
            {
                return new Refusal(RefusalReason.NotReady);
            }

            int owned = inventory.CountOf(result.Item);
            if (result.Item.Unique && owned > 0)
            {
                return new Refusal(RefusalReason.AlreadyOwned, result.Item);
            }

            if (stationLevel < recipe.StationLevel)
            {
                return new Refusal(RefusalReason.LevelTooLow, recipe.Station);
            }

            if (owned + result.Amount > inventory.LimitOf(result.Item))
            {
                return new Refusal(RefusalReason.InventoryFull, result.Item);
            }

            IReadOnlyList<ItemAmount> missing = inventory.MissingFor(recipe.Cost);
            return missing.Count > 0 ? new Refusal(RefusalReason.MissingItems, missing: missing) : Refusal.None;
        }
    }
}

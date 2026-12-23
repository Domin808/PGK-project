namespace PGK
{
    /// <summary>Decides whether a recipe can be crafted. Not implemented yet: every recipe is refused.</summary>
    public static class CraftingRules
    {
        /// <returns><see cref="Refusal.None"/> when the hero can craft it now.</returns>
        public static Refusal Check(RecipeDefinition recipe, Inventory inventory, int stationLevel)
        {
            return new Refusal(RefusalReason.NotReady);
        }
    }
}

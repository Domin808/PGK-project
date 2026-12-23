using UnityEngine;

namespace PGK
{
    /// <summary>
    /// The job of crafting one recipe in one building. Give it to the hero with <see cref="Hero.InteractWith"/>.
    /// The hero treats it like a tree or a chest: he walks up, works one cycle and gets the result.
    /// Nothing is taken before the end, so an interrupted order costs nothing.
    /// </summary>
    public class CraftingOrder : IInteractable
    {
        private readonly RecipeDefinition recipe;
        private readonly Building station;

        public CraftingOrder(RecipeDefinition recipe, Building station)
        {
            this.recipe = recipe;
            this.station = station;

            // Remembered, because the building may be removed while the hero is still turned towards it.
            if (station != null)
            {
                Position = station.Position;
                InteractionRange = station.InteractionRange;
            }
        }

        public string DisplayName => recipe.DisplayName;
        public bool IsAvailable => station != null;
        public Vector3 Position { get; }
        public float InteractionRange { get; }
        public HeroActivity Activity => HeroActivity.Build;
        public ToolKind RequiredTool => null;

        public Refusal CanWork(Hero hero)
        {
            bool isStationReady = station != null && station.State == BuildingState.Ready && station.Definition == recipe.Station;
            return isStationReady
                ? CraftingRules.Check(recipe, hero.Inventory, station.Level)
                : new Refusal(RefusalReason.NotReady);
        }

        public float GetWorkSeconds(Hero hero) => recipe.CraftSeconds;

        public bool Work(Hero hero)
        {
            // A lot may have changed since the start, e.g. the hero has eaten a needed fish. So the rules are checked again.
            Refusal refusal = CanWork(hero);
            if (!refusal.IsNone)
            {
                hero.Refuse(refusal);
                return false;
            }

            hero.Inventory.TrySpend(recipe.Cost);
            hero.Inventory.Add(recipe.Result.Item, recipe.Result.Amount);
            return false;
        }

        public IInteractable FindNext(Hero hero) => null;
    }
}

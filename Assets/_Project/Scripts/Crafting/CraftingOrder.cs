using UnityEngine;

namespace PGK
{
    /// <summary>
    /// The job of crafting one recipe in one building. Give it to the hero with <see cref="Hero.InteractWith"/>.
    /// Crafting is not implemented yet: the order refuses all work.
    /// </summary>
    public class CraftingOrder : IInteractable
    {
        private readonly RecipeDefinition recipe;
        private readonly Building station;

        public CraftingOrder(RecipeDefinition recipe, Building station)
        {
            this.recipe = recipe;
            this.station = station;
        }

        public string DisplayName => recipe.DisplayName;
        public bool IsAvailable => station != null;
        public Vector3 Position => station.Position;
        public float InteractionRange => station.InteractionRange;
        public HeroActivity Activity => HeroActivity.Build;
        public ToolKind RequiredTool => null;

        public Refusal CanWork(Hero hero) => new Refusal(RefusalReason.NotReady);

        public float GetWorkSeconds(Hero hero) => recipe.CraftSeconds;

        public bool Work(Hero hero) => false;

        public IInteractable FindNext(Hero hero) => null;
    }
}

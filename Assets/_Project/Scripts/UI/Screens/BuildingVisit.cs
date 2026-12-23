using System.Collections.Generic;
using UnityEngine;

namespace PGK.UI
{
    /// <summary>
    /// What the hero can do and is doing in the building whose window is open. Asks the rules of the game
    /// and knows nothing about the screen, so tests can check it.
    /// </summary>
    public class BuildingVisit
    {
        private readonly Hero hero;
        private readonly Dictionary<RecipeDefinition, CraftingOrder> orders = new();
        private float workStartedAt;

        public BuildingVisit(Building building, Hero hero, IEnumerable<RecipeDefinition> recipes)
        {
            Building = building;
            this.hero = hero;
            foreach (RecipeDefinition recipe in recipes)
                orders.Add(recipe, new CraftingOrder(recipe, building));
        }

        public Building Building { get; }

        /// <summary>The first level or an upgrade is not finished yet.</summary>
        public bool IsUnderConstruction => Building.State == BuildingState.UnderConstruction;

        /// <summary>The recipe the hero is working on here, or null.</summary>
        public RecipeDefinition CraftedRecipe
        {
            get
            {
                foreach ((RecipeDefinition recipe, CraftingOrder order) in orders)
                {
                    if (order == hero.Target)
                        return recipe;
                }

                return null;
            }
        }

        /// <summary>The hero has been sent somewhere else. Standing idle does not count.</summary>
        public bool HasHeroLeft
        {
            get
            {
                bool isBusyHere = CraftedRecipe != null || ReferenceEquals(hero.Target, Building);
                return hero.Activity != HeroActivity.Idle && !isBusyHere;
            }
        }

        /// <returns><see cref="Refusal.None"/> when the hero can craft it now.</returns>
        public Refusal CheckCraft(RecipeDefinition recipe) => orders[recipe].CanWork(hero);

        public void Craft(RecipeDefinition recipe) => hero.InteractWith(orders[recipe]);

        /// <returns><see cref="Refusal.None"/> when the upgrade can start now.</returns>
        public Refusal CheckUpgrade() => Building.CheckUpgrade(hero.Inventory);

        public void Upgrade() => Building.TryStartUpgrade(hero);

        /// <param name="now">Time of the game, which stops during a pause together with the work.</param>
        public void NoteWorkStarted(float now) => workStartedAt = now;

        /// <summary>How much of <see cref="CraftedRecipe"/> is done, from 0 to 1.</summary>
        public float CraftProgress(float now)
        {
            RecipeDefinition recipe = CraftedRecipe;
            bool isWorking = recipe != null && hero.Activity != HeroActivity.Walk;
            return isWorking ? Mathf.Clamp01((now - workStartedAt) / recipe.CraftSeconds) : 0f;
        }
    }
}

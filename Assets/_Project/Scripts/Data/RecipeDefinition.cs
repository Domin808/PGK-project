using System.Collections.Generic;
using UnityEngine;

namespace PGK
{
    /// <summary>What can be crafted, from what and where.</summary>
    [CreateAssetMenu(menuName = "PGK/Recipe", fileName = "NewRecipe")]
    public class RecipeDefinition : GameDefinition
    {
        [Header("Crafting")]
        [SerializeField] private ItemAmount result;
        [SerializeField] private List<ItemAmount> cost = new();
        [Tooltip("Building where the hero crafts this.")]
        [SerializeField] private BuildingDefinition station;
        [Tooltip("Lowest level of the building that allows this recipe.")]
        [SerializeField, Min(1)] private int stationLevel = 1;
        [SerializeField, Min(0.1f)] private float craftSeconds = 1f;

        public ItemAmount Result => result;
        public IReadOnlyList<ItemAmount> Cost => cost;
        public BuildingDefinition Station => station;
        public int StationLevel => stationLevel;
        public float CraftSeconds => craftSeconds;
    }
}

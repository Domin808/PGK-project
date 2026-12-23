using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PGK
{
    /// <summary>
    /// Every item, recipe, building, resource node and objective in the game.
    /// <see cref="Load"/> reads them from the folders in Data/Resources, so there is no list to maintain by hand.
    /// </summary>
    public class GameCatalog
    {
        public GameCatalog(
            IEnumerable<ItemDefinition> items = null,
            IEnumerable<RecipeDefinition> recipes = null,
            IEnumerable<BuildingDefinition> buildings = null,
            IEnumerable<ResourceNodeDefinition> nodes = null,
            IEnumerable<ObjectiveDefinition> objectives = null)
        {
            Items = Sort(items);
            Recipes = Sort(recipes);
            Buildings = Sort(buildings);
            Nodes = Sort(nodes);
            Objectives = Sort(objectives);
        }

        public IReadOnlyList<ItemDefinition> Items { get; }
        public IReadOnlyList<RecipeDefinition> Recipes { get; }
        public IReadOnlyList<BuildingDefinition> Buildings { get; }
        public IReadOnlyList<ResourceNodeDefinition> Nodes { get; }
        public IReadOnlyList<ObjectiveDefinition> Objectives { get; }

        /// <summary>Reads all data files. Mistakes in them are reported in the console and do not stop the game.</summary>
        public static GameCatalog Load()
        {
            var catalog = new GameCatalog(
                Resources.LoadAll<ItemDefinition>("Items"),
                Resources.LoadAll<RecipeDefinition>("Recipes"),
                Resources.LoadAll<BuildingDefinition>("Buildings"),
                Resources.LoadAll<ResourceNodeDefinition>("Nodes"),
                Resources.LoadAll<ObjectiveDefinition>("Objectives"));
            GameCatalogCheck.LogProblems(catalog);
            return catalog;
        }

        /// <summary>Recipes crafted in the given building at any of its levels.</summary>
        public IReadOnlyList<RecipeDefinition> RecipesFor(BuildingDefinition building)
        {
            return Recipes.Where(recipe => recipe.Station == building).ToList();
        }

        private static IReadOnlyList<T> Sort<T>(IEnumerable<T> definitions) where T : GameDefinition
        {
            if (definitions == null)
            {
                return Array.Empty<T>();
            }

            return definitions
                .OrderBy(definition => definition.SortOrder)
                .ThenBy(definition => definition.Id, StringComparer.Ordinal)
                .ToList();
        }
    }
}

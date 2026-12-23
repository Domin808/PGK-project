using System.Collections.Generic;
using UnityEngine;

namespace PGK
{
    /// <summary>
    /// Looks for common mistakes in data files and says in the console how to fix them. Click a warning to find its file.
    /// </summary>
    public static class GameCatalogCheck
    {
        public static void LogProblems(GameCatalog catalog)
        {
            CheckIds(catalog.Items);
            CheckIds(catalog.Recipes);
            CheckIds(catalog.Buildings);
            CheckIds(catalog.Nodes);
            CheckIds(catalog.Objectives);

            foreach (RecipeDefinition recipe in catalog.Recipes)
            {
                CheckRecipe(recipe);
            }

            foreach (BuildingDefinition building in catalog.Buildings)
            {
                CheckBuilding(building);
            }

            foreach (ObjectiveDefinition objective in catalog.Objectives)
            {
                CheckObjective(objective);
            }
        }

        private static void CheckIds(IEnumerable<GameDefinition> definitions)
        {
            var filesById = new Dictionary<string, string>();
            foreach (GameDefinition definition in definitions)
            {
                if (!filesById.TryAdd(definition.Id, definition.name))
                {
                    Warn(definition, $"id \"{definition.Id}\" is already used by \"{filesById[definition.Id]}\". Type a different one in the Id field.");
                }
            }
        }

        private static void CheckRecipe(RecipeDefinition recipe)
        {
            if (recipe.Result.IsBlank)
            {
                Warn(recipe, "the recipe gives nothing. Set an item and an amount of at least 1 in the Result field.");
            }

            CheckCost(recipe, "Cost", recipe.Cost);
        }

        private static void CheckBuilding(BuildingDefinition building)
        {
            for (int i = 0; i < building.Levels.Count; i++)
            {
                CheckCost(building, $"Cost of level {i + 1}", building.Levels[i].Cost);
            }
        }

        private static void CheckObjective(ObjectiveDefinition objective)
        {
            bool countsBuildings = objective.Kind == ObjectiveKind.BuildingLevel;
            GameDefinition counted = countsBuildings ? objective.Building : objective.Item;
            if (counted == null)
            {
                Warn(objective, $"the objective can never be completed. Fill in the {(countsBuildings ? "Building" : "Item")} field.");
            }
        }

        private static void CheckCost(GameDefinition owner, string listName, IReadOnlyList<ItemAmount> cost)
        {
            for (int i = 0; i < cost.Count; i++)
            {
                if (cost[i].IsBlank)
                {
                    Warn(owner, $"{listName}, line {i + 1} is blank. Set an item and an amount of at least 1 or remove the line.");
                }
            }
        }

        private static void Warn(GameDefinition definition, string problem)
        {
            Debug.LogWarning($"Data file \"{definition.name}\" ({definition.GetType().Name}): {problem}", definition);
        }
    }
}

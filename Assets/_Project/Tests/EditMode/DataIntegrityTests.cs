using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace PGK.Tests
{
    /// <summary>
    /// Checks that every file in Data/Resources is filled in, so a new item or building shows up in the game complete.
    /// A failed test lists the files and the fields to fix.
    /// </summary>
    public class DataIntegrityTests
    {
        private readonly List<string> problems = new();
        private GameCatalog catalog;

        [SetUp]
        public void SetUp()
        {
            problems.Clear();
            catalog = GameCatalog.Load();
        }

        // Repeated ids, recipes without a result and blank cost lines are found by GameCatalogCheck, which reads every file on loading.
        [Test]
        public void LoadingGivesNoWarnings() => LogAssert.NoUnexpectedReceived();

        [Test]
        public void EverythingHasName()
        {
            IEnumerable<GameDefinition> all = catalog.Items
                .Concat<GameDefinition>(catalog.Recipes)
                .Concat(catalog.Buildings)
                .Concat(catalog.Nodes)
                .Concat(catalog.Objectives)
                .Concat(Resources.LoadAll<ToolKind>("ToolKinds"));
            foreach (GameDefinition definition in all)
            {
                Require(!string.IsNullOrWhiteSpace(definition.DisplayName), definition, "Display Name");
            }

            AssertNoProblems();
        }

        [Test]
        public void EveryItemHasIcon()
        {
            foreach (ItemDefinition item in catalog.Items)
            {
                Require(item.Icon != null, item, "Icon");
            }

            AssertNoProblems();
        }

        [Test]
        public void EveryToolHasModelForHand()
        {
            foreach (ItemDefinition tool in catalog.Items.Where(item => item.ToolKind != null))
            {
                Require(tool.HeldPrefab != null, tool, "Held Prefab");
            }

            AssertNoProblems();
        }

        [Test]
        public void EveryNodeHasItemAndModels()
        {
            foreach (ResourceNodeDefinition node in catalog.Nodes)
            {
                Require(node.Item != null, node, "Item");
                Require(node.VisualPrefabs.Count > 0 && node.VisualPrefabs.All(model => model != null), node, "Visual Prefabs");
            }

            AssertNoProblems();
        }

        [Test]
        public void EveryBuildingLevelHasNameAndModel()
        {
            foreach (BuildingDefinition building in catalog.Buildings)
            {
                Require(building.Levels.Count > 0, building, "Levels");
                for (int i = 0; i < building.Levels.Count; i++)
                {
                    Require(!string.IsNullOrWhiteSpace(building.Levels[i].DisplayName), building, $"Levels > {i + 1} > Display Name");
                    Require(building.Levels[i].VisualPrefab != null, building, $"Levels > {i + 1} > Visual Prefab");
                }
            }

            AssertNoProblems();
        }

        [Test]
        public void EveryRecipeHasResultAndBuildingWithNeededLevel()
        {
            foreach (RecipeDefinition recipe in catalog.Recipes)
            {
                Require(!recipe.Result.IsBlank, recipe, "Result");
                Require(recipe.Station != null, recipe, "Station");
                Require(recipe.Station == null || recipe.StationLevel <= recipe.Station.Levels.Count, recipe, "Station Level");
            }

            AssertNoProblems();
        }

        private void Require(bool isFilledIn, GameDefinition definition, string field)
        {
            if (!isFilledIn)
            {
                problems.Add($"{AssetDatabase.GetAssetPath(definition)}: fix the field \"{field}\"");
            }
        }

        private void AssertNoProblems() => Assert.That(problems, Is.Empty, string.Join("\n", problems));
    }
}

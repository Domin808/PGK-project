using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace PGK.Tests
{
    public class GameCatalogCheckTests
    {
        private ItemDefinition wood;
        private BuildingDefinition workshop;

        [SetUp]
        public void SetUp()
        {
            wood = TestDefinitions.Resource("Wood");
            workshop = TestDefinitions.Building("Workshop", TestDefinitions.Level("Bench", 1f, new ItemAmount(wood, 1)));
        }

        [TearDown]
        public void TearDown() => TestDefinitions.DestroyAll();

        [Test]
        public void CorrectDataGivesNoWarnings()
        {
            var catalog = new GameCatalog(
                new[] { wood, TestDefinitions.Resource("Stone") },
                new[] { TestDefinitions.Recipe("Plank", wood, workshop, 1, 1f, new ItemAmount(wood, 2)) },
                new[] { workshop },
                new[] { TestDefinitions.Node("Tree", wood) },
                new[] { TestDefinitions.Objective("Gather", wood, 1), TestDefinitions.Objective("Build", workshop, 1) });

            GameCatalogCheck.LogProblems(catalog);

            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void RepeatedIdNamesBothFiles()
        {
            ItemDefinition copy = TestDefinitions.Resource("WoodCopy");
            TestDefinitions.Set(copy, "id", "Wood");

            ExpectWarning("\"WoodCopy\".*\"Wood\"");
            GameCatalogCheck.LogProblems(new GameCatalog(items: new[] { wood, copy }));
        }

        [Test]
        public void RecipeWithoutResultIsReported()
        {
            RecipeDefinition recipe = TestDefinitions.Recipe("Empty", null, workshop, 1, 1f);

            ExpectWarning("\"Empty\".*Result");
            GameCatalogCheck.LogProblems(new GameCatalog(recipes: new[] { recipe }));
        }

        [Test]
        public void ObjectiveWithNothingToCountIsReported()
        {
            ObjectiveDefinition gather = TestDefinitions.Objective("Gather", (ItemDefinition)null, 1, sortOrder: 1);
            ObjectiveDefinition build = TestDefinitions.Objective("Build", (BuildingDefinition)null, 1, sortOrder: 2);

            ExpectWarning("\"Gather\".*Item field");
            ExpectWarning("\"Build\".*Building field");
            GameCatalogCheck.LogProblems(new GameCatalog(objectives: new[] { gather, build }));
        }

        [Test]
        public void BlankCostLineIsReportedWithItsPlace()
        {
            RecipeDefinition recipe = TestDefinitions.Recipe("Plank", wood, workshop, 1, 1f, new ItemAmount(wood, 2), default);
            BuildingDefinition shelter = TestDefinitions.Building(
                "Shelter", TestDefinitions.Level("Hut", 1f), TestDefinitions.Level("Cabin", 1f, new ItemAmount(wood, 0)));

            ExpectWarning("\"Plank\".*line 2");
            ExpectWarning("\"Shelter\".*level 2, line 1");
            GameCatalogCheck.LogProblems(new GameCatalog(recipes: new[] { recipe }, buildings: new[] { shelter }));
        }

        [Test]
        public void LoadReportsUnfinishedFileAndStillReadsIt()
        {
            const string path = "Assets/_Project/Data/Resources/Recipes/TemporaryTestRecipe.asset";
            try
            {
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<RecipeDefinition>(), path);

                ExpectWarning("\"TemporaryTestRecipe\".*Result");
                GameCatalog catalog = GameCatalog.Load();

                Assert.That(catalog.Recipes, Has.Some.Matches<RecipeDefinition>(recipe => recipe.Id == "TemporaryTestRecipe"));
            }
            finally
            {
                AssetDatabase.DeleteAsset(path);
            }
        }

        private static void ExpectWarning(string pattern)
        {
            LogAssert.Expect(LogType.Warning, new Regex(pattern));
        }
    }
}

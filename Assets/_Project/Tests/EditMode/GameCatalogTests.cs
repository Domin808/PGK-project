using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace PGK.Tests
{
    public class GameCatalogTests
    {
        private const string ItemsFolder = "Assets/_Project/Data/Resources/Items";

        [TearDown]
        public void TearDown() => TestDefinitions.DestroyAll();

        [Test]
        public void SortsByOrderThenById()
        {
            var catalog = new GameCatalog(items: new[]
            {
                TestDefinitions.Resource("Clay", sortOrder: 20),
                TestDefinitions.Resource("Wood", sortOrder: 10),
                TestDefinitions.Resource("Berry", sortOrder: 20)
            });

            Assert.That(catalog.Items.Select(item => item.Id), Is.EqualTo(new[] { "Wood", "Berry", "Clay" }));
        }

        [Test]
        public void EmptyCatalogHasEmptyLists()
        {
            var catalog = new GameCatalog();

            Assert.That(catalog.Items, Is.Empty);
            Assert.That(catalog.RecipesFor(null), Is.Empty);
        }

        [Test]
        public void RecipesForReturnsOnlyRecipesOfThatBuilding()
        {
            BuildingDefinition workshop = TestDefinitions.Building("Workshop");
            BuildingDefinition kitchen = TestDefinitions.Building("Kitchen");
            RecipeDefinition pickaxe = TestDefinitions.Recipe("Pickaxe", null, workshop, 1, 1f);
            RecipeDefinition soup = TestDefinitions.Recipe("Soup", null, kitchen, 1, 1f);
            var catalog = new GameCatalog(recipes: new[] { pickaxe, soup });

            Assert.That(catalog.RecipesFor(kitchen), Is.EqualTo(new[] { soup }));
        }

        [Test]
        public void LoadFindsEveryDataFile()
        {
            GameCatalog catalog = GameCatalog.Load();

            Assert.That(catalog.Items.Count, Is.EqualTo(FilesOf<ItemDefinition>()), "items");
            Assert.That(catalog.Recipes.Count, Is.EqualTo(FilesOf<RecipeDefinition>()), "recipes");
            Assert.That(catalog.Buildings.Count, Is.EqualTo(FilesOf<BuildingDefinition>()), "buildings");
            Assert.That(catalog.Nodes.Count, Is.EqualTo(FilesOf<ResourceNodeDefinition>()), "nodes");
            Assert.That(catalog.Objectives.Count, Is.EqualTo(FilesOf<ObjectiveDefinition>()), "objectives");
        }

        [Test]
        public void NewItemFileAppearsWithoutCodeChanges()
        {
            const string path = ItemsFolder + "/TemporaryTestItem.asset";
            try
            {
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<ItemDefinition>(), path);

                Assert.That(GameCatalog.Load().Items.Select(item => item.Id), Does.Contain("TemporaryTestItem"));
            }
            finally
            {
                AssetDatabase.DeleteAsset(path);
            }
        }

        private static int FilesOf<T>() where T : GameDefinition
        {
            return AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { "Assets/_Project/Data" }).Length;
        }
    }
}

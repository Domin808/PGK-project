using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace PGK.Tests
{
    /// <summary>Finds unfinished data files, which would otherwise show up as errors in the middle of a game.</summary>
    public class DataReferencesTests
    {
        private GameCatalog catalog;

        [SetUp]
        public void SetUp() => catalog = GameCatalog.Load();

        [Test]
        public void IdsDoNotRepeat()
        {
            AssertUnique(catalog.Items);
            AssertUnique(catalog.Recipes);
            AssertUnique(catalog.Buildings);
            AssertUnique(catalog.Nodes);
            AssertUnique(catalog.Objectives);
        }

        [Test]
        public void EveryCostLineHasItemAndAmount()
        {
            foreach (RecipeDefinition recipe in catalog.Recipes)
            {
                AssertComplete(recipe.Cost, recipe.name);
                AssertComplete(new[] { recipe.Result }, recipe.name + " result");
            }

            foreach (BuildingDefinition building in catalog.Buildings)
            {
                for (int i = 0; i < building.Levels.Count; i++)
                {
                    AssertComplete(building.Levels[i].Cost, $"{building.name} level {i + 1}");
                }
            }
        }

        [Test]
        public void EveryObjectiveHasSomethingToCount()
        {
            foreach (ObjectiveDefinition objective in catalog.Objectives)
            {
                GameDefinition counted = objective.Kind == ObjectiveKind.BuildingLevel ? objective.Building : objective.Item;

                Assert.That(counted != null, Is.True, objective.name + " counts nothing, so it can never be completed");
                Assert.That(objective.Target, Is.GreaterThan(0), objective.name + " target");
            }
        }

        [Test]
        public void EveryBuildingObjectiveCanBeReached()
        {
            foreach (ObjectiveDefinition objective in catalog.Objectives.Where(o => o.Kind == ObjectiveKind.BuildingLevel))
            {
                Assert.That(objective.Target, Is.LessThanOrEqualTo(objective.Building.Levels.Count), objective.name);
            }
        }

        private static void AssertUnique(IEnumerable<GameDefinition> definitions)
        {
            Assert.That(definitions.Select(definition => definition.Id), Is.Unique);
        }

        private static void AssertComplete(IEnumerable<ItemAmount> lines, string owner)
        {
            foreach (ItemAmount line in lines)
            {
                Assert.That(line.Item != null, Is.True, owner + ": a line without an item");
                Assert.That(line.Amount, Is.GreaterThan(0), owner + ": amount of " + line.Item.name);
            }
        }
    }
}

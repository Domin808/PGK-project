using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace PGK.Tests
{
    /// <summary>
    /// Plays the whole first version of the game on the real island, from the chest on the beach to the wooden cabin.
    /// Every resource is gathered and every tool is crafted. Nothing is given for free.
    /// </summary>
    public class PlaythroughTests
    {
        private const float Speed = 2f;

        // In seconds of the game. Enough to walk across half of the island.
        private const float LongestOrder = 60f;

        private static readonly string[] Objectives =
        {
            "OpenChest", "GatherWood", "BuildWorkshop", "GatherStone",
            "CraftPickaxe", "BuildShelter", "CraftSturdyRod", "UpgradeShelter"
        };

        private readonly List<string> completed = new();
        private IslandGame game;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            completed.Clear();
            game = new IslandGame();
            yield return game.Load(Speed);
            game.Session.Objectives.Completed += objective => completed.Add(objective.name);
        }

        [UnityTearDown]
        public IEnumerator TearDown() => game.Unload();

        [UnityTest]
        public IEnumerator CastawayGetsFromTheChestToTheCabin()
        {
            Hero hero = game.Hero;
            float start = Time.time;
            Assert.That(hero.Inventory.Items, Is.Empty, "the castaway starts with nothing");
            Assert.That(hero.Health.Current, Is.EqualTo(60f));
            hero.SetSelected(true);

            Assert.That(hero.InteractWith(game.Chest), Is.True);
            yield return Until("OpenChest");

            yield return Gather("Wood", 10);
            yield return Until("GatherWood");

            yield return Place("Workshop");
            yield return Until("BuildWorkshop");
            Building workshop = game.Session.Buildings.All.Single();

            yield return Gather("Stone", 5);
            yield return Until("GatherStone");

            yield return Craft("PickaxeRecipe", workshop);
            yield return Until("CraftPickaxe");

            yield return Place("Shelter");
            yield return Until("BuildShelter");
            Building shelter = game.Session.Buildings.All.Single(building => building != workshop);

            yield return Craft("SturdyRodRecipe", workshop);
            yield return Until("CraftSturdyRod");

            yield return GatherFor(shelter.NextLevel.Cost);
            Assert.That(shelter.TryStartUpgrade(hero), Is.True, "upgrade");
            yield return Until("UpgradeShelter");

            Assert.That(completed, Is.EqualTo(Objectives));
            Assert.That(game.Session.Objectives.Current, Is.Null, "nothing more to do");
            Assert.That(shelter.Level, Is.EqualTo(2));
            Assert.That(shelter.DisplayName, Is.EqualTo("Drewniana chata"));
            Assert.That(shelter.State, Is.EqualTo(BuildingState.Ready));
            Assert.That(game.Refusals, Is.Empty, "the hero has never refused");

            // There is no end screen: the game goes on.
            yield return null;
            Assert.That(game.Session.IsPaused, Is.False);
            Assert.That(hero.MoveTo(workshop.Position + Vector3.back * 6f), Is.True, "the next order");
            Debug.Log($"The whole way took {Time.time - start:0} s of the game.");
        }

        /// <summary>Waits until the objective is done and checks that it was the one the player was asked for.</summary>
        private IEnumerator Until(string objective)
        {
            yield return SmallWorld.Until(() => completed.Contains(objective), LongestOrder, objective);
            Assert.That(completed, Is.EqualTo(Objectives.Take(completed.Count)), "the order of objectives");
        }

        private IEnumerator Place(string building)
        {
            var definition = SmallWorld.Data<BuildingDefinition>("Buildings/" + building);
            yield return GatherFor(definition.Levels[0].Cost);

            BuildingPlacer placer = game.Session.Placer;
            placer.Begin(definition);
            yield return game.PointAtFreePlace();
            Assert.That(placer.TryPlace(game.Hero), Is.True, building);
        }

        private IEnumerator Craft(string recipe, Building station)
        {
            var definition = SmallWorld.Data<RecipeDefinition>("Recipes/" + recipe);
            yield return GatherFor(definition.Cost);
            Assert.That(game.Hero.InteractWith(new CraftingOrder(definition, station)), Is.True, recipe);
        }

        private IEnumerator GatherFor(IReadOnlyList<ItemAmount> cost)
        {
            foreach (ItemAmount line in cost)
            {
                yield return Gather(line.Item.name, line.Amount);
            }
        }

        /// <summary>Sends the hero to the nearest place with this item, as many times as it takes.</summary>
        private IEnumerator Gather(string item, int amount)
        {
            Hero hero = game.Hero;
            while (game.Count(item) < amount)
            {
                Assert.That(hero.InteractWith(game.Nearest(node => node.Definition.Item.name == item)), Is.True, item);
                yield return SmallWorld.Until(
                    () => game.Count(item) >= amount || hero.Activity == HeroActivity.Idle, LongestOrder, $"{amount} x {item}");
            }
        }
    }
}

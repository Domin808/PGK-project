using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace PGK.Tests
{
    public class CraftingTests
    {
        private readonly List<Refusal> refusals = new();

        private ItemDefinition wood;
        private ItemDefinition stone;
        private ItemDefinition pickaxe;
        private BuildingDefinition workshop;
        private RecipeDefinition pickaxeRecipe;
        private Building station;
        private Hero hero;
        private WorkLoop loop;

        private Inventory Inventory => hero.Inventory;

        [SetUp]
        public void SetUp()
        {
            wood = TestDefinitions.Resource("Wood");
            stone = TestDefinitions.Resource("Stone");
            pickaxe = TestDefinitions.Tool("Pickaxe", TestDefinitions.ToolKind("Pickaxes"));
            workshop = TestDefinitions.Building("Workshop", TestDefinitions.Level("Bench", 1f), TestDefinitions.Level("Big bench", 1f));
            pickaxeRecipe = TestDefinitions.Recipe(
                "PickaxeRecipe", pickaxe, workshop, 1, 4f, new ItemAmount(wood, 5), new ItemAmount(stone, 5));
            station = TestDefinitions.ReadyBuilding(workshop, 1);

            refusals.Clear();
            hero = TestDefinitions.Hero();
            hero.Refused += refusals.Add;
            loop = new WorkLoop(hero);
        }

        [TearDown]
        public void TearDown() => TestDefinitions.DestroyAll();

        [Test]
        public void CostEqualToTheStockIsEnough()
        {
            Inventory.Add(wood, 5);
            Inventory.Add(stone, 5);

            Assert.That(CraftingRules.Check(pickaxeRecipe, Inventory, 1).IsNone, Is.True);
        }

        [Test]
        public void CostOneAboveTheStockIsRefusedWithTheMissingPart()
        {
            Inventory.Add(wood, 5);
            Inventory.Add(stone, 4);

            Refusal refusal = CraftingRules.Check(pickaxeRecipe, Inventory, 1);

            Assert.That(refusal.Reason, Is.EqualTo(RefusalReason.MissingItems));
            Assert.That(refusal.Missing, Is.EqualTo(new[] { new ItemAmount(stone, 1) }));
        }

        [Test]
        public void EveryMissingItemIsListed()
        {
            Refusal refusal = CraftingRules.Check(pickaxeRecipe, Inventory, 1);

            Assert.That(refusal.Reason, Is.EqualTo(RefusalReason.MissingItems));
            Assert.That(refusal.Missing, Is.EqualTo(new[] { new ItemAmount(wood, 5), new ItemAmount(stone, 5) }));
        }

        [Test]
        public void OwnedToolComesBeforeLowLevelAndMissingItems()
        {
            Inventory.Add(pickaxe, 1);

            Refusal refusal = CraftingRules.Check(pickaxeRecipe, Inventory, 0);

            Assert.That(refusal.Reason, Is.EqualTo(RefusalReason.AlreadyOwned));
            Assert.That(refusal.Subject, Is.EqualTo(pickaxe));
        }

        [Test]
        public void ReasonsAreReportedOneByOneInOrder()
        {
            ItemDefinition plank = TestDefinitions.Resource("Plank");
            RecipeDefinition planks = TestDefinitions.Recipe("PlanksRecipe", plank, workshop, 2, 1f, new ItemAmount(wood, 1));
            Inventory.Add(plank, 10);

            Refusal refusal = CraftingRules.Check(planks, Inventory, 1);
            Assert.That(refusal.Reason, Is.EqualTo(RefusalReason.LevelTooLow), "low level, no space, no wood");
            Assert.That(refusal.Subject, Is.EqualTo(workshop));

            refusal = CraftingRules.Check(planks, Inventory, 2);
            Assert.That(refusal.Reason, Is.EqualTo(RefusalReason.InventoryFull), "no space, no wood");
            Assert.That(refusal.Subject, Is.EqualTo(plank));

            Inventory.TrySpend(new[] { new ItemAmount(plank, 1) });
            Assert.That(CraftingRules.Check(planks, Inventory, 2).Reason, Is.EqualTo(RefusalReason.MissingItems), "no wood");

            Inventory.Add(wood, 1);
            Assert.That(CraftingRules.Check(planks, Inventory, 2).IsNone, Is.True);
        }

        [Test]
        public void HigherLevelAllowsSimplerRecipes()
        {
            Inventory.Add(wood, 5);
            Inventory.Add(stone, 5);

            Assert.That(CraftingRules.Check(pickaxeRecipe, Inventory, 2).IsNone, Is.True);
        }

        [Test]
        public void ResultHasToFitInAsAWhole()
        {
            ItemDefinition plank = TestDefinitions.Resource("Plank");
            RecipeDefinition planks = TestDefinitions.Recipe("PlanksRecipe", plank, workshop, 1, 1f);
            TestDefinitions.Set(planks, "result", new ItemAmount(plank, 4));

            Inventory.Add(plank, 6);
            Assert.That(CraftingRules.Check(planks, Inventory, 1).IsNone, Is.True, "6 + 4 out of 10");

            Inventory.Add(plank, 1);
            Assert.That(CraftingRules.Check(planks, Inventory, 1).Reason, Is.EqualTo(RefusalReason.InventoryFull), "7 + 4 out of 10");
        }

        [Test]
        public void RecipeWithoutAResultIsRefused()
        {
            RecipeDefinition empty = TestDefinitions.Recipe("Empty", null, workshop, 1, 1f, new ItemAmount(wood, 1));
            Inventory.Add(wood, 1);

            Assert.That(CraftingRules.Check(empty, Inventory, 1).Reason, Is.EqualTo(RefusalReason.NotReady));
        }

        [Test]
        public void HeroTakesTheOrderLikeAnyOtherWork()
        {
            Inventory.Add(wood, 5);
            Inventory.Add(stone, 5);
            var order = new CraftingOrder(pickaxeRecipe, station);

            Assert.That(hero.InteractWith(order), Is.True);

            Assert.That(hero.Target, Is.SameAs(order));
            Assert.That(hero.Activity, Is.EqualTo(HeroActivity.Build));
            Assert.That(order.Position, Is.EqualTo(station.Position));
            Assert.That(order.InteractionRange, Is.EqualTo(station.InteractionRange));
            Assert.That(order.GetWorkSeconds(hero), Is.EqualTo(4f));
        }

        [Test]
        public void CostIsExchangedForTheResultAtTheEnd()
        {
            Inventory.Add(wood, 5);
            Inventory.Add(stone, 5);
            loop.Begin(new CraftingOrder(pickaxeRecipe, station));

            Assert.That(loop.Advance(3.9f), Is.EqualTo(WorkResult.Continues));
            AssertCarries(wood: 5, stone: 5, pickaxes: 0);

            Assert.That(loop.Advance(0.2f), Is.EqualTo(WorkResult.Finished), "one order makes one pickaxe");
            AssertCarries(wood: 0, stone: 0, pickaxes: 1);
            Assert.That(refusals, Is.Empty);
        }

        [Test]
        public void InterruptedCraftingCostsNothingAndStartsOver()
        {
            Inventory.Add(wood, 5);
            Inventory.Add(stone, 5);
            loop.Begin(new CraftingOrder(pickaxeRecipe, station));
            loop.Advance(2f);

            loop.Cancel();
            AssertCarries(wood: 5, stone: 5, pickaxes: 0);

            loop.Begin(new CraftingOrder(pickaxeRecipe, station));
            loop.Advance(3.9f);
            AssertCarries(wood: 5, stone: 5, pickaxes: 0);

            loop.Advance(0.2f);
            AssertCarries(wood: 0, stone: 0, pickaxes: 1);
        }

        [Test]
        public void NothingIsTakenWhenAnItemIsGoneAtTheEnd()
        {
            Inventory.Add(wood, 5);
            Inventory.Add(stone, 5);
            loop.Begin(new CraftingOrder(pickaxeRecipe, station));
            loop.Advance(3f);
            Inventory.TrySpend(new[] { new ItemAmount(stone, 1) });

            Assert.That(loop.Advance(1.5f), Is.EqualTo(WorkResult.Finished));

            AssertCarries(wood: 5, stone: 4, pickaxes: 0);
            AssertRefusedOnce(RefusalReason.MissingItems);
            Assert.That(refusals[0].Missing, Is.EqualTo(new[] { new ItemAmount(stone, 1) }));
        }

        [Test]
        public void NothingIsTakenWhenTheToolArrivesInTheMeantime()
        {
            Inventory.Add(wood, 5);
            Inventory.Add(stone, 5);
            loop.Begin(new CraftingOrder(pickaxeRecipe, station));
            loop.Advance(3f);
            Inventory.Add(pickaxe, 1);

            loop.Advance(1.5f);

            AssertCarries(wood: 5, stone: 5, pickaxes: 1);
            AssertRefusedOnce(RefusalReason.AlreadyOwned);
        }

        [Test]
        public void SecondPickaxeIsRefused()
        {
            Inventory.Add(wood, 10);
            Inventory.Add(stone, 10);
            loop.Begin(new CraftingOrder(pickaxeRecipe, station));
            loop.Advance(4f);

            Assert.That(hero.InteractWith(new CraftingOrder(pickaxeRecipe, station)), Is.False);

            AssertRefusedOnce(RefusalReason.AlreadyOwned);
            AssertCarries(wood: 5, stone: 5, pickaxes: 1);
        }

        [Test]
        public void RecipeOfAHigherLevelWaitsForTheUpgrade()
        {
            ItemDefinition sturdyAxe = TestDefinitions.Tool("SturdyAxe", TestDefinitions.ToolKind("Axes"), 2f);
            RecipeDefinition recipe = TestDefinitions.Recipe("SturdyAxeRecipe", sturdyAxe, workshop, 2, 6f, new ItemAmount(wood, 6));
            Inventory.Add(wood, 6);

            Assert.That(hero.InteractWith(new CraftingOrder(recipe, station)), Is.False);
            AssertRefusedOnce(RefusalReason.LevelTooLow);
            Assert.That(refusals[0].Subject, Is.EqualTo(workshop));

            loop.Begin(new CraftingOrder(recipe, TestDefinitions.ReadyBuilding(workshop, 2)));
            loop.Advance(6f);
            Assert.That(Inventory.CountOf(sturdyAxe), Is.EqualTo(1));
        }

        [TestCase(0, TestName = "Nothing is crafted at a construction site")]
        [TestCase(1, TestName = "Nothing is crafted during an upgrade")]
        public void UnfinishedStationIsNotReady(int finishedLevel)
        {
            Inventory.Add(wood, 5);
            Inventory.Add(stone, 5);
            Building unfinished = TestDefinitions.ReadyBuilding(workshop, finishedLevel);
            TestDefinitions.Set(unfinished, "state", BuildingState.UnderConstruction);

            Assert.That(hero.InteractWith(new CraftingOrder(pickaxeRecipe, unfinished)), Is.False);

            AssertRefusedOnce(RefusalReason.NotReady);
        }

        [Test]
        public void RecipeBelongsToItsOwnStation()
        {
            Inventory.Add(wood, 5);
            Inventory.Add(stone, 5);
            Building shelter = TestDefinitions.ReadyBuilding(TestDefinitions.Building("Shelter", TestDefinitions.Level("Hut", 1f)), 1);

            Assert.That(new CraftingOrder(pickaxeRecipe, shelter).CanWork(hero).Reason, Is.EqualTo(RefusalReason.NotReady));
        }

        [Test]
        public void RemovedStationStopsTheWorkWithoutErrors()
        {
            Inventory.Add(wood, 5);
            Inventory.Add(stone, 5);
            var order = new CraftingOrder(pickaxeRecipe, station);
            Vector3 position = order.Position;
            loop.Begin(order);

            Object.DestroyImmediate(station.gameObject);
            loop.Advance(4f);

            AssertCarries(wood: 5, stone: 5, pickaxes: 0);
            Assert.That(order.IsAvailable, Is.False);
            Assert.That(order.Position, Is.EqualTo(position));
            Assert.That(order.DisplayName, Is.EqualTo("PickaxeRecipe"));
            Assert.That(hero.InteractWith(order), Is.False);
            Assert.That(hero.InteractWith(new CraftingOrder(pickaxeRecipe, station)), Is.False, "ordered after the building is gone");
            Assert.That(refusals, Has.Count.EqualTo(3).And.All.Matches<Refusal>(refusal => refusal.Reason == RefusalReason.NotReady));
        }

        /// <summary>None of these things exists in the game, so the code cannot know them.</summary>
        [Test]
        public void NewRecipeInANewBuildingNeedsOnlyData()
        {
            ItemDefinition clay = TestDefinitions.Resource("Clay");
            ItemDefinition brick = TestDefinitions.Resource("Brick");
            BuildingDefinition kiln = TestDefinitions.Building("Kiln", TestDefinitions.Level("Kiln", 1f));
            RecipeDefinition bricks = TestDefinitions.Recipe(
                "BricksRecipe", brick, kiln, 1, 2.5f, new ItemAmount(clay, 3), new ItemAmount(wood, 1), new ItemAmount(null, 1));
            TestDefinitions.Set(bricks, "result", new ItemAmount(brick, 4));
            Inventory.Add(clay, 7);
            Inventory.Add(wood, 2);
            Building builtKiln = TestDefinitions.ReadyBuilding(kiln, 1);

            for (int i = 0; i < 2; i++)
            {
                loop.Begin(new CraftingOrder(bricks, builtKiln));
                loop.Advance(2.5f);
            }

            Assert.That(Inventory.CountOf(brick), Is.EqualTo(8), "a resource can be crafted many times");
            Assert.That(Inventory.CountOf(clay), Is.EqualTo(1));
            Assert.That(Inventory.CountOf(wood), Is.Zero);
            Assert.That(refusals, Is.Empty);
        }

        [Test]
        public void EveryRecipeFileCanBeCraftedFromExactlyItsCost()
        {
            foreach (RecipeDefinition recipe in GameCatalog.Load().Recipes)
            {
                foreach (ItemAmount line in recipe.Cost)
                {
                    Assert.That(Inventory.Add(line.Item, line.Amount), Is.EqualTo(line.Amount), $"{recipe.name}: cost fits in without a bag");
                }

                loop.Begin(new CraftingOrder(recipe, TestDefinitions.ReadyBuilding(recipe.Station, recipe.StationLevel)));
                loop.Advance(recipe.CraftSeconds);

                Assert.That(refusals, Is.Empty, recipe.name);
                Assert.That(Inventory.CountOf(recipe.Result.Item), Is.EqualTo(recipe.Result.Amount), recipe.name);
                Assert.That(Inventory.Items, Has.None.Matches<ItemAmount>(owned => !owned.Item.Unique), $"{recipe.name}: leftovers");
            }
        }

        private void AssertCarries(int wood, int stone, int pickaxes)
        {
            Assert.That(Inventory.CountOf(this.wood), Is.EqualTo(wood), "wood");
            Assert.That(Inventory.CountOf(this.stone), Is.EqualTo(stone), "stone");
            Assert.That(Inventory.CountOf(pickaxe), Is.EqualTo(pickaxes), "pickaxes");
        }

        private void AssertRefusedOnce(RefusalReason reason)
        {
            Assert.That(refusals, Has.Count.EqualTo(1));
            Assert.That(refusals[0].Reason, Is.EqualTo(reason));
        }
    }
}

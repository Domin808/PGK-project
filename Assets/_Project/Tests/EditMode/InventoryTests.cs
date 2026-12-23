using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace PGK.Tests
{
    public class InventoryTests
    {
        private ItemDefinition wood;
        private ItemDefinition stone;
        private ItemDefinition bag;
        private ToolKind axeKind;
        private ItemDefinition axe;
        private ItemDefinition sturdyAxe;
        private Inventory inventory;

        [SetUp]
        public void SetUp()
        {
            wood = TestDefinitions.Resource("Wood");
            stone = TestDefinitions.Resource("Stone");
            bag = TestDefinitions.Bag("Bag", 40);
            axeKind = TestDefinitions.ToolKind("AxeKind");
            axe = TestDefinitions.Tool("Axe", axeKind, 1f);
            sturdyAxe = TestDefinitions.Tool("SturdyAxe", axeKind, 2f);
            inventory = new Inventory(10);
        }

        [TearDown]
        public void TearDown() => TestDefinitions.DestroyAll();

        [Test]
        public void WithoutBagTakesTenAndRejectsTheRest()
        {
            Assert.That(inventory.Add(wood, 12), Is.EqualTo(10), "returned amount");
            Assert.That(inventory.CountOf(wood), Is.EqualTo(10));
            Assert.That(inventory.Add(wood, 1), Is.Zero, "one more piece");
        }

        [Test]
        public void WithBagTakesFifty()
        {
            inventory.Add(wood, 10);

            inventory.Add(bag, 1);

            Assert.That(inventory.LimitOf(wood), Is.EqualTo(50));
            Assert.That(inventory.Add(wood, 100), Is.EqualTo(40));
            Assert.That(inventory.CountOf(wood), Is.EqualTo(50));
        }

        [Test]
        public void LimitCountsForEachResourceSeparately()
        {
            inventory.Add(wood, 10);

            Assert.That(inventory.Add(stone, 10), Is.EqualTo(10));
        }

        [Test]
        public void UniqueItemIsKeptOnlyOnceEvenWithBag()
        {
            inventory.Add(bag, 1);

            Assert.That(inventory.Add(axe, 2), Is.EqualTo(1));
            Assert.That(inventory.Add(axe, 1), Is.Zero);
            Assert.That(inventory.Add(bag, 1), Is.Zero);
            Assert.That(inventory.LimitOf(axe), Is.EqualTo(1));
            Assert.That(inventory.LimitOf(wood), Is.EqualTo(50), "a second bag must not raise the limit");
        }

        [TestCase(0)]
        [TestCase(-3)]
        public void AddingNothingChangesNothing(int amount)
        {
            inventory.Changed += () => Assert.Fail("Changed was raised");

            Assert.That(inventory.Add(wood, amount), Is.Zero);
            Assert.That(inventory.Items, Is.Empty);
        }

        [Test]
        public void MissingDataDoesNotThrow()
        {
            Assert.That(inventory.Add(null, 1), Is.Zero);
            Assert.That(inventory.CountOf(null), Is.Zero);
            Assert.That(inventory.LimitOf(null), Is.Zero);
            Assert.That(inventory.BestTool(null), Is.Null);
        }

        [Test]
        public void CostEqualToStockIsPaid()
        {
            inventory.Add(wood, 5);
            inventory.Add(stone, 5);
            var cost = new[] { new ItemAmount(wood, 5), new ItemAmount(stone, 5) };

            Assert.That(inventory.Has(cost), Is.True);
            Assert.That(inventory.MissingFor(cost), Is.Empty);
            Assert.That(inventory.TrySpend(cost), Is.True);
            Assert.That(inventory.Items, Is.Empty);
        }

        [Test]
        public void CostHigherByOneTakesNothing()
        {
            inventory.Add(wood, 5);
            inventory.Add(stone, 5);
            var cost = new[] { new ItemAmount(wood, 5), new ItemAmount(stone, 6) };
            inventory.Changed += () => Assert.Fail("Changed was raised");

            Assert.That(inventory.Has(cost), Is.False);
            Assert.That(inventory.TrySpend(cost), Is.False);
            Assert.That(inventory.CountOf(wood), Is.EqualTo(5));
            Assert.That(inventory.CountOf(stone), Is.EqualTo(5));
        }

        [Test]
        public void MissingForListsOnlyWhatLacks()
        {
            inventory.Add(wood, 7);
            var cost = new[] { new ItemAmount(wood, 5), new ItemAmount(stone, 6) };

            IReadOnlyList<ItemAmount> missing = inventory.MissingFor(cost);

            Assert.That(missing.Single().Item, Is.EqualTo(stone));
            Assert.That(missing.Single().Amount, Is.EqualTo(6));
        }

        [Test]
        public void RepeatedItemInCostIsSummedUp()
        {
            inventory.Add(wood, 5);
            var cost = new[] { new ItemAmount(wood, 3), new ItemAmount(wood, 3) };

            Assert.That(inventory.TrySpend(cost), Is.False);
            Assert.That(inventory.MissingFor(cost).Single().Amount, Is.EqualTo(1));

            inventory.Add(wood, 1);

            Assert.That(inventory.TrySpend(cost), Is.True);
            Assert.That(inventory.CountOf(wood), Is.Zero);
        }

        [Test]
        public void EmptyCostIsAlwaysPaid()
        {
            Assert.That(inventory.TrySpend(new ItemAmount[0]), Is.True);
        }

        [Test]
        public void BestToolIsTheStrongestOfItsKind()
        {
            ItemDefinition pickaxe = TestDefinitions.Tool("Pickaxe", TestDefinitions.ToolKind("PickaxeKind"), 5f);
            Assert.That(inventory.BestTool(axeKind), Is.Null, "without tools");

            inventory.Add(sturdyAxe, 1);
            inventory.Add(axe, 1);
            inventory.Add(pickaxe, 1);

            Assert.That(inventory.BestTool(axeKind), Is.EqualTo(sturdyAxe));
        }

        [Test]
        public void EventsTellWhatWasAddedAndReportEachChangeOnce()
        {
            var added = new List<int>();
            int changes = 0;
            inventory.Added += (item, amount) => added.Add(amount);
            inventory.Changed += () => changes++;

            inventory.Add(wood, 8);
            inventory.Add(wood, 8);
            inventory.Add(wood, 8);
            Assert.That(added, Is.EqualTo(new[] { 8, 2 }));
            Assert.That(changes, Is.EqualTo(2), "after adding");

            inventory.Add(stone, 1);
            inventory.TrySpend(new[] { new ItemAmount(wood, 1), new ItemAmount(stone, 1) });
            Assert.That(changes, Is.EqualTo(4), "after paying a cost of two items");
        }
    }
}

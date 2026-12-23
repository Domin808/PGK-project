using System.Linq;
using NUnit.Framework;

namespace PGK.Tests
{
    public class InventoryEdgeCaseTests
    {
        private ItemDefinition wood;
        private ItemDefinition stone;
        private ItemDefinition bag;
        private Inventory inventory;

        [SetUp]
        public void SetUp()
        {
            wood = TestDefinitions.Resource("Wood");
            stone = TestDefinitions.Resource("Stone");
            bag = TestDefinitions.Bag("Bag", 40);
            inventory = new Inventory(10);
        }

        [TearDown]
        public void TearDown() => TestDefinitions.DestroyAll();

        [Test]
        public void LosingTheBagKeepsItemsButTakesNoMoreUntilBelowTheLimit()
        {
            inventory.Add(bag, 1);
            inventory.Add(wood, 50);

            inventory.TrySpend(new[] { new ItemAmount(bag, 1) });

            Assert.That(inventory.LimitOf(wood), Is.EqualTo(10));
            Assert.That(inventory.CountOf(wood), Is.EqualTo(50), "carried items must not vanish");
            Assert.That(inventory.Add(wood, 1), Is.Zero, "above the limit");

            inventory.TrySpend(new[] { new ItemAmount(wood, 45) });

            Assert.That(inventory.Add(wood, 9), Is.EqualTo(5), "below the limit again");
        }

        [Test]
        public void HugeAmountIsCutToTheLimit()
        {
            Assert.That(inventory.Add(wood, int.MaxValue), Is.EqualTo(10));
            Assert.That(inventory.Add(stone, int.MinValue), Is.Zero);
            Assert.That(inventory.CountOf(stone), Is.Zero);
        }

        // A line added in the Inspector and left blank has no item and the amount of 0.
        [Test]
        public void BlankCostLineDoesNotBreakTheInventory()
        {
            inventory.Add(wood, 5);

            inventory.TrySpend(new[] { new ItemAmount(wood, 3), default });

            Assert.That(inventory.Items.All(entry => entry.Item != null), Is.True, "an entry without an item");
            Assert.That(() => inventory.Add(wood, 1), Throws.Nothing);
            Assert.That(() => inventory.BestTool(TestDefinitions.ToolKind("AxeKind")), Throws.Nothing);
        }

        [Test]
        public void CostOfZeroPiecesLeavesNoEmptyEntry()
        {
            inventory.TrySpend(new[] { new ItemAmount(wood, 0) });

            Assert.That(inventory.Items, Is.Empty);
        }

        [Test]
        public void PayingNeverGivesItems()
        {
            inventory.TrySpend(new[] { new ItemAmount(wood, -30) });

            Assert.That(inventory.CountOf(wood), Is.Zero);
        }

        [Test]
        public void ListenerMaySpendItemsThatHaveJustArrived()
        {
            inventory.Changed += () => inventory.TrySpend(new[] { new ItemAmount(wood, 5) });

            Assert.That(inventory.Add(wood, 7), Is.EqualTo(7), "returned amount");
            Assert.That(inventory.CountOf(wood), Is.EqualTo(2));
        }
    }
}

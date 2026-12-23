using System.Collections.Generic;
using NUnit.Framework;

namespace PGK.Tests
{
    public class ObjectiveTrackerTests
    {
        private ItemDefinition wood;
        private ItemDefinition stone;
        private BuildingDefinition workshop;
        private ObjectiveDefinition gatherWood;
        private ObjectiveDefinition buildWorkshop;
        private ObjectiveDefinition gatherStone;
        private Inventory inventory;
        private BuildingRegistry buildings;
        private ObjectiveTracker tracker;

        [SetUp]
        public void SetUp()
        {
            wood = TestDefinitions.Resource("Wood");
            stone = TestDefinitions.Resource("Stone");
            workshop = TestDefinitions.Building("Workshop");
            gatherWood = TestDefinitions.Objective("GatherWood", wood, 10);
            buildWorkshop = TestDefinitions.Objective("BuildWorkshop", workshop, 1);
            gatherStone = TestDefinitions.Objective("GatherStone", stone, 5);
            inventory = new Inventory(50);
            buildings = new BuildingRegistry();
            tracker = new ObjectiveTracker(new[] { gatherWood, buildWorkshop, gatherStone }, inventory, buildings);
        }

        [TearDown]
        public void TearDown() => TestDefinitions.DestroyAll();

        [Test]
        public void ObjectivesFollowInOrder()
        {
            Assert.That(tracker.Current, Is.EqualTo(gatherWood));

            inventory.Add(wood, 10);
            Assert.That(tracker.Current, Is.EqualTo(buildWorkshop));

            buildings.Register(TestDefinitions.ReadyBuilding(workshop, 1));
            Assert.That(tracker.Current, Is.EqualTo(gatherStone));

            inventory.Add(stone, 5);
            Assert.That(tracker.Current, Is.Null);
            Assert.That(tracker.CurrentProgress, Is.Zero);
            Assert.That(tracker.CompletedCount, Is.EqualTo(3));
        }

        [Test]
        public void ProgressGrowsUpToTheTarget()
        {
            int changes = 0;
            tracker.Changed += () => changes++;

            inventory.Add(wood, 4);
            Assert.That(tracker.CurrentProgress, Is.EqualTo(4));

            inventory.Add(stone, 1);
            Assert.That(changes, Is.EqualTo(1), "an unrelated item must not report a change");
        }

        [Test]
        public void ObjectiveDoneEarlierIsCompletedWhenItsTurnComes()
        {
            var completed = new List<ObjectiveDefinition>();
            tracker.Completed += completed.Add;
            inventory.Add(stone, 5);
            buildings.Register(TestDefinitions.ReadyBuilding(workshop, 1));
            Assert.That(completed, Is.Empty, "the first objective is not done yet");

            inventory.Add(wood, 10);

            Assert.That(completed, Is.EqualTo(new[] { gatherWood, buildWorkshop, gatherStone }));
            Assert.That(tracker.Current, Is.Null);
        }

        [Test]
        public void SpendingItemsDoesNotUndoCompletedObjective()
        {
            inventory.Add(wood, 10);

            inventory.TrySpend(new[] { new ItemAmount(wood, 10) });

            Assert.That(tracker.CompletedCount, Is.EqualTo(1));
            Assert.That(tracker.Current, Is.EqualTo(buildWorkshop));
        }

        [Test]
        public void UnfinishedBuildingDoesNotCount()
        {
            inventory.Add(wood, 10);
            Building site = TestDefinitions.ReadyBuilding(workshop, 1);
            site.Begin(workshop);

            buildings.Register(site);

            Assert.That(tracker.Current, Is.EqualTo(buildWorkshop));
        }
    }
}

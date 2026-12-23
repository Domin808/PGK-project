using System.Collections.Generic;
using NUnit.Framework;

namespace PGK.Tests
{
    public class ObjectiveTrackerEdgeCaseTests
    {
        private ItemDefinition wood;
        private ItemDefinition stone;
        private BuildingDefinition shelter;
        private ObjectiveDefinition gatherWood;
        private ObjectiveDefinition gatherStone;
        private ObjectiveDefinition upgradeShelter;
        private Inventory inventory;
        private BuildingRegistry buildings;

        [SetUp]
        public void SetUp()
        {
            wood = TestDefinitions.Resource("Wood");
            stone = TestDefinitions.Resource("Stone");
            shelter = TestDefinitions.Building("Shelter", TestDefinitions.Level("Hut", 1f), TestDefinitions.Level("Cabin", 1f));
            gatherWood = TestDefinitions.Objective("GatherWood", wood, 10);
            gatherStone = TestDefinitions.Objective("GatherStone", stone, 5);
            upgradeShelter = TestDefinitions.Objective("UpgradeShelter", shelter, 2);
            inventory = new Inventory(50);
            buildings = new BuildingRegistry();
        }

        [TearDown]
        public void TearDown() => TestDefinitions.DestroyAll();

        [Test]
        public void NothingHappensAfterTheLastObjective()
        {
            ObjectiveTracker tracker = Track(gatherWood);
            inventory.Add(wood, 10);
            tracker.Changed += () => Assert.Fail("Changed was raised");
            tracker.Completed += _ => Assert.Fail("Completed was raised");

            inventory.Add(wood, 5);
            inventory.TrySpend(new[] { new ItemAmount(wood, 15) });
            buildings.Register(TestDefinitions.ReadyBuilding(shelter, 2));

            Assert.That(tracker.Current, Is.Null);
            Assert.That(tracker.CompletedCount, Is.EqualTo(1));
        }

        [Test]
        public void ListenerThatGivesItemsCompletesTheNextObjectiveOnce()
        {
            ObjectiveTracker tracker = Track(gatherWood, gatherStone);
            var completed = new List<ObjectiveDefinition>();
            tracker.Completed += objective =>
            {
                completed.Add(objective);
                inventory.Add(stone, 5);
            };

            inventory.Add(wood, 10);

            Assert.That(completed, Is.EqualTo(new[] { gatherWood, gatherStone }));
            Assert.That(tracker.CompletedCount, Is.EqualTo(2));
            Assert.That(tracker.Current, Is.Null);
        }

        [Test]
        public void ObjectivesMetBeforeTheStartAreAlreadyCompleted()
        {
            inventory.Add(wood, 10);

            ObjectiveTracker tracker = Track(gatherWood, gatherStone);

            Assert.That(tracker.CompletedCount, Is.EqualTo(1));
            Assert.That(tracker.Current, Is.EqualTo(gatherStone));
        }

        [Test]
        public void ProgressGoesDownWhenItemsAreSpent()
        {
            ObjectiveTracker tracker = Track(gatherWood);
            inventory.Add(wood, 8);
            int changes = 0;
            tracker.Changed += () => changes++;

            inventory.TrySpend(new[] { new ItemAmount(wood, 5) });

            Assert.That(tracker.CurrentProgress, Is.EqualTo(3));
            Assert.That(changes, Is.EqualTo(1));
        }

        [Test]
        public void UpgradeCountsOnlyWhenFinished()
        {
            ObjectiveTracker tracker = Track(upgradeShelter);
            Building hut = TestDefinitions.ReadyBuilding(shelter, 1);
            TestDefinitions.Set(hut, "state", BuildingState.UnderConstruction);

            buildings.Register(hut);

            Assert.That(tracker.Current, Is.EqualTo(upgradeShelter));
            Assert.That(tracker.CurrentProgress, Is.EqualTo(1), "the finished level still counts during the upgrade");
        }

        [Test]
        public void EmptyListIsAlreadyDone()
        {
            ObjectiveTracker tracker = Track();

            inventory.Add(wood, 1);

            Assert.That(tracker.Current, Is.Null);
            Assert.That(tracker.CurrentProgress, Is.Zero);
        }

        private ObjectiveTracker Track(params ObjectiveDefinition[] objectives)
        {
            return new ObjectiveTracker(objectives, inventory, buildings);
        }
    }
}

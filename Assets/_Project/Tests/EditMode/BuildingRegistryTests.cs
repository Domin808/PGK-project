using NUnit.Framework;

namespace PGK.Tests
{
    public class BuildingRegistryTests
    {
        private BuildingDefinition shelter;
        private BuildingRegistry registry;

        [SetUp]
        public void SetUp()
        {
            shelter = TestDefinitions.Building(
                "Shelter", TestDefinitions.Level("Hut", 1f), TestDefinitions.Level("Cabin", 1f), TestDefinitions.Level("House", 1f));
            registry = new BuildingRegistry();
        }

        [TearDown]
        public void TearDown() => TestDefinitions.DestroyAll();

        [Test]
        public void HighestLevelLooksOnlyAtTheGivenKind()
        {
            BuildingDefinition workshop = TestDefinitions.Building("Workshop", TestDefinitions.Level("Bench", 1f));
            Assert.That(registry.HighestLevel(shelter), Is.Zero, "without buildings");

            registry.Register(TestDefinitions.ReadyBuilding(shelter, 2));
            registry.Register(TestDefinitions.ReadyBuilding(shelter, 1));
            registry.Register(TestDefinitions.ReadyBuilding(workshop, 1));

            Assert.That(registry.HighestLevel(shelter), Is.EqualTo(2));
            Assert.That(registry.HighestLevel(workshop), Is.EqualTo(1));
        }

        [Test]
        public void PassesOnChangesOfRegisteredBuildingOnce()
        {
            Building building = TestDefinitions.ReadyBuilding(shelter, 1);
            Building changed = null;
            int added = 0;
            int changes = 0;
            registry.Added += _ => added++;
            registry.Changed += source =>
            {
                changed = source;
                changes++;
            };

            registry.Register(building);
            registry.Register(building);
            building.Begin(shelter);

            Assert.That(added, Is.EqualTo(1));
            Assert.That(changes, Is.EqualTo(1));
            Assert.That(changed, Is.EqualTo(building));
        }

        [Test]
        public void BuildingKnowsItsCurrentAndNextLevel()
        {
            Building site = TestDefinitions.ReadyBuilding(shelter, 0);
            Building cabin = TestDefinitions.ReadyBuilding(shelter, 2);
            Building house = TestDefinitions.ReadyBuilding(shelter, 3);

            Assert.That(site.CurrentLevel, Is.Null);
            Assert.That(site.NextLevel, Is.EqualTo(shelter.Levels[0]));
            Assert.That(cabin.CurrentLevel, Is.EqualTo(shelter.Levels[1]));
            Assert.That(cabin.NextLevel, Is.EqualTo(shelter.Levels[2]));
            Assert.That(house.NextLevel, Is.Null);
        }
    }
}

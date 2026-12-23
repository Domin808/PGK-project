using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace PGK.Tests
{
    /// <summary>Rules of raising, upgrading and using buildings. All of them are made up here, the game knows none of these names.</summary>
    public class BuildingTests
    {
        private readonly List<Refusal> refusals = new();
        private readonly List<GameObject> models = new();

        private ItemDefinition wood;
        private ItemDefinition stone;
        private Hero hero;

        [SetUp]
        public void SetUp()
        {
            refusals.Clear();
            wood = TestDefinitions.Resource("Wood");
            stone = TestDefinitions.Resource("Stone");
            hero = TestDefinitions.Hero();
            hero.Refused += refusals.Add;
        }

        [TearDown]
        public void TearDown()
        {
            TestDefinitions.DestroyAll();
            models.ForEach(Object.DestroyImmediate);
            models.Clear();
        }

        [Test]
        public void WholeCostHasToBeThere()
        {
            BuildingLevel level = TestDefinitions.Level("Hut", 1f, new ItemAmount(wood, 8), new ItemAmount(stone, 6));
            hero.Inventory.Add(wood, 8);
            hero.Inventory.Add(stone, 5);

            Refusal refusal = BuildingRules.CheckCost(level, hero.Inventory);
            Assert.That(refusal.Reason, Is.EqualTo(RefusalReason.MissingItems));
            Assert.That(refusal.Missing, Is.EqualTo(new[] { new ItemAmount(stone, 1) }));

            hero.Inventory.Add(stone, 1);
            Assert.That(BuildingRules.CheckCost(level, hero.Inventory).IsNone, Is.True);
        }

        [Test]
        public void ConstructionTakesExactlyItsTime()
        {
            Building building = NewSite(TestDefinitions.Building("Hut", TestDefinitions.Level("Hut", 6f)));
            var loop = new WorkLoop(hero);
            loop.Begin(building);

            for (int second = 1; second < 6; second++)
            {
                Assert.That(loop.Advance(1f), Is.EqualTo(WorkResult.Continues));
                Assert.That(building.Progress, Is.EqualTo(second / 6f).Within(0.001f));
                Assert.That(building.Level, Is.Zero);
                Assert.That(building.Activity, Is.EqualTo(HeroActivity.Build));
            }

            Assert.That(loop.Advance(1f), Is.EqualTo(WorkResult.Finished));
            Assert.That(building.Level, Is.EqualTo(1));
            Assert.That(building.State, Is.EqualTo(BuildingState.Ready));
            Assert.That(refusals, Is.Empty);
        }

        [TestCase(2.5f, new[] { 1f, 1f, 0.5f })]
        [TestCase(0.4f, new[] { 0.4f })]
        [TestCase(6.3f, new[] { 1f, 1f, 1f, 1f, 1f, 1f, 0.3f })]
        public void LastCycleIsShorterWhenTimeIsNotWhole(float buildSeconds, float[] expectedCycles)
        {
            Building building = NewSite(TestDefinitions.Building("Hut", TestDefinitions.Level("Hut", buildSeconds)));
            var cycles = new List<float>();
            do
            {
                cycles.Add(building.GetWorkSeconds(hero));
            }
            while (building.Work(hero) && cycles.Count < 100);

            Assert.That(cycles, Is.EqualTo(expectedCycles).Within(0.001f));
        }

        [Test]
        public void InterruptedConstructionKeepsItsProgress()
        {
            Building building = NewSite(TestDefinitions.Building("Hut", TestDefinitions.Level("Hut", 4f)));
            var loop = new WorkLoop(hero);
            loop.Begin(building);
            loop.Advance(1f);
            loop.Advance(1f);

            loop.Cancel();
            Assert.That(building.Progress, Is.EqualTo(0.5f));
            Assert.That(building.State, Is.EqualTo(BuildingState.UnderConstruction));

            loop.Begin(building);
            loop.Advance(1f);
            Assert.That(building.Level, Is.Zero);
            loop.Advance(1f);
            Assert.That(building.Level, Is.EqualTo(1));
        }

        [Test]
        public void ReadyBuildingOpensOnceAndAtOnce()
        {
            Building building = TestDefinitions.ReadyBuilding(TestDefinitions.Building("Hut", TestDefinitions.Level("Hut", 6f)), 1);
            int opened = 0;
            building.Opened += source =>
            {
                Assert.That(source, Is.EqualTo(building));
                opened++;
            };
            var loop = new WorkLoop(hero);
            loop.Begin(building);

            Assert.That(loop.Advance(0.01f), Is.EqualTo(WorkResult.Finished));
            Assert.That(opened, Is.EqualTo(1));
            Assert.That(building.Activity, Is.EqualTo(HeroActivity.Idle));
        }

        [Test]
        public void BuildingWithFourLevelsNeedsOnlyData()
        {
            BuildingDefinition tower = TestDefinitions.Building(
                "Tower",
                TestDefinitions.Level("Pile", 1f, new ItemAmount(wood, 1)),
                TestDefinitions.Level("Turret", 2f, new ItemAmount(wood, 2)),
                TestDefinitions.Level("Tower", 3f, new ItemAmount(stone, 3)),
                TestDefinitions.Level("Castle", 4f, new ItemAmount(wood, 4), new ItemAmount(stone, 4)));
            Building building = NewSite(tower);
            FinishWork(building);

            for (int level = 2; level <= 4; level++)
            {
                hero.Inventory.Add(wood, 10);
                hero.Inventory.Add(stone, 10);
                Assert.That(building.TryStartUpgrade(hero), Is.True, $"upgrade to level {level}");
                Assert.That(hero.Target, Is.EqualTo(building), "the hero goes to work");
                foreach (ItemAmount paid in tower.Levels[level - 1].Cost)
                {
                    Assert.That(hero.Inventory.CountOf(paid.Item), Is.EqualTo(10 - paid.Amount), $"cost of level {level}");
                }

                FinishWork(building);
                Assert.That(building.Level, Is.EqualTo(level));
                Assert.That(building.DisplayName, Is.EqualTo(tower.Levels[level - 1].DisplayName));
            }

            Assert.That(building.CheckUpgrade(hero.Inventory).Reason, Is.EqualTo(RefusalReason.MaxLevel));
            Assert.That(refusals, Is.Empty);
        }

        [Test]
        public void RefusedUpgradeCostsNothing()
        {
            Building building = TestDefinitions.ReadyBuilding(TwoLevels(new ItemAmount(wood, 5)), 1);
            hero.Inventory.Add(wood, 4);

            Assert.That(building.TryStartUpgrade(hero), Is.False);

            Assert.That(hero.Inventory.CountOf(wood), Is.EqualTo(4));
            Assert.That(building.State, Is.EqualTo(BuildingState.Ready));
            Assert.That(refusals.Single().Reason, Is.EqualTo(RefusalReason.MissingItems));
            Assert.That(refusals.Single().Missing, Is.EqualTo(new[] { new ItemAmount(wood, 1) }));
        }

        [Test]
        public void UpgradeIsPaidOnceAtTheStart()
        {
            Building building = TestDefinitions.ReadyBuilding(TwoLevels(new ItemAmount(wood, 5)), 1);
            hero.Inventory.Add(wood, 10);

            Assert.That(building.TryStartUpgrade(hero), Is.True);
            Assert.That(hero.Inventory.CountOf(wood), Is.EqualTo(5));
            Assert.That(building.Level, Is.EqualTo(1), "the finished level still counts");
            Assert.That(building.Progress, Is.Zero);

            Assert.That(building.TryStartUpgrade(hero), Is.False, "second click");
            Assert.That(refusals.Single().Reason, Is.EqualTo(RefusalReason.NotReady));
            Assert.That(hero.Inventory.CountOf(wood), Is.EqualTo(5));
        }

        [Test]
        public void HighestLevelIsReportedBeforeMissingItems()
        {
            Building building = TestDefinitions.ReadyBuilding(TwoLevels(new ItemAmount(wood, 5)), 2);

            Assert.That(building.CheckUpgrade(hero.Inventory).Reason, Is.EqualTo(RefusalReason.MaxLevel));
        }

        [Test]
        public void SiteCannotBeUpgraded()
        {
            Building building = NewSite(TwoLevels());

            Assert.That(building.CheckUpgrade(hero.Inventory).Reason, Is.EqualTo(RefusalReason.NotReady));
        }

        [Test]
        public void EveryChangeIsReported()
        {
            Building building = NewSite(TestDefinitions.Building("Hut", TestDefinitions.Level("Hut", 2f), TestDefinitions.Level("House", 1f)));
            var changes = new List<string>();
            building.Changed += source => changes.Add($"{source.Level} {source.State} {Mathf.RoundToInt(source.Progress * 100f)}%");

            FinishWork(building);
            building.TryStartUpgrade(hero);

            Assert.That(changes, Is.EqualTo(new[] { "0 UnderConstruction 50%", "1 Ready 0%", "1 UnderConstruction 0%" }));
        }

        [Test]
        public void EveryLevelShowsItsOwnModel()
        {
            BuildingDefinition definition = TwoLevels();
            TestDefinitions.Set(definition, "footprint", new Vector2(4f, 3f));
            TestDefinitions.Set(definition, "sitePrefab", Model("Site", 1f));
            TestDefinitions.Set(definition.Levels[0], "visualPrefab", Model("First", 2f));
            TestDefinitions.Set(definition.Levels[1], "visualPrefab", Model("Second", 5f));

            Building building = NewSite(definition);
            Assert.That(ShownModels(building), Is.EqualTo(new[] { "Site" }));
            Assert.That(building.transform.GetChild(0).localScale, Is.EqualTo(new Vector3(1f, 1f, 0.75f)), "site fits the footprint");

            FinishWork(building);
            Assert.That(ShownModels(building), Is.EqualTo(new[] { "First" }));
            Assert.That(TopOf(building), Is.EqualTo(2f).Within(0.001f));

            building.TryStartUpgrade(hero);
            Assert.That(ShownModels(building), Is.EqualTo(new[] { "First", "Site" }));

            FinishWork(building);
            Assert.That(ShownModels(building), Is.EqualTo(new[] { "Second" }));
            Assert.That(TopOf(building), Is.EqualTo(5f).Within(0.001f));
        }

        [Test]
        public void HeroReachesTheBuildingFromEverySide()
        {
            // He cannot come closer than 0.3 m, and on a slope he may stand a metre lower.
            BuildingDefinition definition = TwoLevels();
            TestDefinitions.Set(definition, "footprint", new Vector2(4f, 3f));
            Building building = NewSite(definition);

            Assert.That(new Vector3(2.3f, 0f, 1.8f).magnitude, Is.LessThan(building.InteractionRange), "corner");
            Assert.That(new Vector3(0f, -1f, 1.8f).magnitude, Is.LessThan(building.InteractionRange), "longer wall, lower ground");
            Assert.That(new Vector3(2.3f, -1f, 0f).magnitude, Is.LessThan(building.InteractionRange), "shorter wall, lower ground");
        }

        [Test]
        public void BestBuildingInRangeHeals()
        {
            BuildingDefinition shelter = TwoLevels();
            SetHealing(shelter.Levels[0], 1f, 8f);
            SetHealing(shelter.Levels[1], 4f, 5f);
            Building hut = TestDefinitions.ReadyBuilding(shelter, 1);
            Building secondHut = TestDefinitions.ReadyBuilding(shelter, 1);
            Building house = TestDefinitions.ReadyBuilding(shelter, 2);
            var buildings = new List<Building> { hut, secondHut };

            Assert.That(BuildingRules.HealingAt(Vector3.right * 8f, buildings), Is.EqualTo(1f), "two huts do not add up");
            Assert.That(BuildingRules.HealingAt(Vector3.right * 8.1f, buildings), Is.Zero, "too far");

            buildings.Add(house);
            Assert.That(BuildingRules.HealingAt(Vector3.right * 5f, buildings), Is.EqualTo(4f), "the house is better");
            Assert.That(BuildingRules.HealingAt(Vector3.right * 6f, buildings), Is.EqualTo(1f), "only the huts reach that far");
        }

        [Test]
        public void OnlyFinishedLevelsHeal()
        {
            BuildingDefinition shelter = TwoLevels();
            SetHealing(shelter.Levels[0], 1f, 8f);
            SetHealing(shelter.Levels[1], 4f, 8f);
            Building building = NewSite(shelter);
            var buildings = new[] { building };

            Assert.That(BuildingRules.HealingAt(Vector3.zero, buildings), Is.Zero, "building site");

            FinishWork(building);
            building.TryStartUpgrade(hero);
            Assert.That(BuildingRules.HealingAt(Vector3.zero, buildings), Is.EqualTo(1f), "during the upgrade");

            FinishWork(building);
            Assert.That(BuildingRules.HealingAt(Vector3.zero, buildings), Is.EqualTo(4f), "after the upgrade");
        }

        [TestCase(0.3f, 0.3f, true, TestName = "Flat ground just above the water")]
        [TestCase(0.2f, 1f, false, TestName = "One corner too close to the water")]
        [TestCase(-3f, -2.5f, false, TestName = "Bottom of the sea")]
        [TestCase(5f, 6f, true, TestName = "Slope of one metre")]
        [TestCase(5f, 6.1f, false, TestName = "Slope over one metre")]
        public void GroundHasToBeDryAndEven(float lowest, float highest, bool isAllowed)
        {
            Assert.That(new GroundRules().Allow(lowest, highest, 0f), Is.EqualTo(isAllowed));
        }

        [Test]
        public void WithoutWaterOnlySlopeMatters()
        {
            Assert.That(new GroundRules().Allow(-20f, -19.5f, float.NegativeInfinity), Is.True);
        }

        private static BuildingDefinition TwoLevels(params ItemAmount[] upgradeCost)
        {
            return TestDefinitions.Building(
                "Shelter", TestDefinitions.Level("Hut", 1f), TestDefinitions.Level("House", 1f, upgradeCost));
        }

        /// <summary>A building site next to the hero.</summary>
        private static Building NewSite(BuildingDefinition definition)
        {
            Building building = TestDefinitions.ReadyBuilding(definition, 0);
            building.Begin(definition);
            return building;
        }

        private void FinishWork(Building building)
        {
            int cycles = 0;
            while (building.Work(hero) && cycles < 100)
            {
                cycles++;
            }
        }

        private static void SetHealing(BuildingLevel level, float healPerSecond, float healRadius)
        {
            TestDefinitions.Set(level, "healPerSecond", healPerSecond);
            TestDefinitions.Set(level, "healRadius", healRadius);
        }

        /// <summary>A block standing on the ground, used instead of a prefab.</summary>
        private GameObject Model(string name, float height)
        {
            var model = new GameObject(name);
            models.Add(model);
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.transform.SetParent(model.transform);
            block.transform.localScale = new Vector3(1f, height, 1f);
            block.transform.localPosition = Vector3.up * height / 2f;
            return model;
        }

        private static IEnumerable<string> ShownModels(Building building)
        {
            return building.transform.Cast<Transform>().Select(child => child.name.Replace("(Clone)", ""));
        }

        /// <summary>Height of the clickable shape.</summary>
        private static float TopOf(Building building)
        {
            var shape = building.GetComponent<BoxCollider>();
            return shape.center.y + shape.size.y / 2f;
        }
    }
}

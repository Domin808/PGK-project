using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;

namespace PGK.Tests
{
    /// <summary>The player places buildings with the mouse, and the hero raises, upgrades and uses them.</summary>
    public class BuildingInGameTests
    {
        public enum Obstacle
        {
            Water,
            Slope,
            Tree,
            Chest,
            Building,
            Hero,
            NoWay,
            OneWoodShort
        }

        private static readonly Vector3 Place = new(6f, 0f, 0f);

        private SmallWorld world;
        private Hero hero;
        private BuildingPlacer placer;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            world = new SmallWorld();
            hero = world.Hero;
            placer = world.Session.Placer;
            hero.SetSelected(true);
            yield return null;
            yield return null;
        }

        [TearDown]
        public void TearDown() => world.Dispose();

        [UnityTest]
        public IEnumerator TenWoodBecomesAWorkshopAfterSixSecondsOfWork()
        {
            world.Give("Wood", 10);
            float started = 0f;
            hero.WorkStarted += () => started = Time.time;
            placer.Begin(Definition("Workshop"));
            Assert.That(world.Count("Wood"), Is.EqualTo(10), "choosing a place is free");

            yield return world.Click(MouseButton.Right, Place);
            Building workshop = world.Session.Buildings.All.Single();
            Assert.That(world.Count("Wood"), Is.Zero, "paid at the start");
            Assert.That(placer.IsPlacing, Is.False);
            Assert.That(workshop.Position, Is.EqualTo(Place));
            Assert.That(workshop.State, Is.EqualTo(BuildingState.UnderConstruction));
            Assert.That(hero.Target, Is.SameAs(workshop));

            yield return SmallWorld.Until(() => started > 0f, 5f, "work");
            Assert.That(hero.Activity, Is.EqualTo(HeroActivity.Build));
            yield return SmallWorld.Until(() => workshop.Level == 1, 7f, "workshop");
            Assert.That(Time.time - started, Is.EqualTo(6f).Within(0.15f));
            Assert.That(workshop.State, Is.EqualTo(BuildingState.Ready));
            yield return null;
            Assert.That(ModelOf(workshop), Is.EqualTo("Workshop_L1"));
            Assert.That(hero.Activity, Is.EqualTo(HeroActivity.Idle));
            Assert.That(world.Refusals, Is.Empty);
        }

        [UnityTest]
        public IEnumerator BadPlaceIsExplainedAndCostsNothing([Values] Obstacle obstacle)
        {
            world.Give("Wood", obstacle == Obstacle.OneWoodShort ? 9 : 10);
            int wood = world.Count("Wood");
            int buildings = world.Session.Buildings.All.Count;
            (Vector3 place, RefusalReason expected) = PutInTheWay(obstacle);
            yield return null;
            yield return null;
            Vector3 before = hero.transform.position;

            placer.Begin(Definition("Workshop"));
            yield return world.Click(MouseButton.Right, place);

            Assert.That(placer.Problem.Reason, Is.EqualTo(expected));
            Assert.That(world.Refusals.Single().Reason, Is.EqualTo(expected));
            Assert.That(placer.IsPlacing, Is.True, "the player can try again");
            Assert.That(world.Session.Buildings.All.Count, Is.EqualTo(buildings));
            Assert.That(world.Count("Wood"), Is.EqualTo(wood));
            Assert.That(hero.transform.position, Is.EqualTo(before), "the hero does not go there");
            if (obstacle == Obstacle.OneWoodShort)
            {
                Assert.That(placer.Problem.Missing.Single().Amount, Is.EqualTo(1));
            }

            placer.Cancel();
            Assert.That(world.Count("Wood"), Is.EqualTo(wood), "cancelling is free");
        }

        [UnityTest]
        public IEnumerator NewOrderInterruptsTheConstructionAndAClickResumesIt()
        {
            world.Give("Wood", 10);
            placer.Begin(Definition("Workshop"));
            yield return world.Click(MouseButton.Right, Place);
            Building workshop = world.Session.Buildings.All.Single();
            yield return SmallWorld.Until(() => workshop.Progress >= 0.49f, 9f, "half of the work");

            float progress = workshop.Progress;
            yield return world.Click(MouseButton.Right, new Vector3(-2f, 0f, -4f));
            Assert.That(hero.Activity, Is.EqualTo(HeroActivity.Walk));
            Assert.That(hero.Target, Is.Null);
            yield return new WaitForSeconds(3f);
            Assert.That(workshop.Progress, Is.EqualTo(progress), "waits for the hero");
            Assert.That(workshop.Level, Is.Zero);

            float started = 0f;
            hero.WorkStarted += () => started = Time.time;
            yield return world.Click(MouseButton.Right, workshop.Position + Vector3.up * 0.3f);
            Assert.That(hero.Target, Is.SameAs(workshop));
            yield return SmallWorld.Until(() => workshop.Level == 1, 10f, "workshop");
            Assert.That(Time.time - started, Is.EqualTo(6f * (1f - progress)).Within(0.15f), "only the rest of the work");
            Assert.That(world.Count("Wood"), Is.Zero, "paid once");
            Assert.That(world.Refusals, Is.Empty);
        }

        [UnityTest]
        public IEnumerator ShelterGrowsThroughAllItsLevels()
        {
            BuildingDefinition definition = Definition("Shelter");
            Building shelter = AddReady("Shelter");
            world.Give("SatchelPack");
            Time.timeScale = 3f;
            for (int level = 2; level <= definition.Levels.Count; level++)
            {
                BuildingLevel next = definition.Levels[level - 1];
                foreach (ItemAmount line in next.Cost)
                {
                    world.Give(line.Item.name, line.Amount);
                }

                Assert.That(shelter.TryStartUpgrade(hero), Is.True, $"level {level}");
                Assert.That(next.Cost.Select(line => hero.Inventory.CountOf(line.Item)), Is.All.Zero, "paid at the start");
                yield return null;
                Assert.That(ModelOf(shelter), Is.EqualTo($"Shelter_L{level - 1}"), "the old model during the work");
                yield return SmallWorld.Until(() => shelter.Level == level, next.BuildSeconds + 5f, next.DisplayName);
                yield return null;
                Assert.That(ModelOf(shelter), Is.EqualTo($"Shelter_L{level}"));
                Assert.That(shelter.DisplayName, Is.EqualTo(next.DisplayName));
            }

            Assert.That(shelter.DisplayName, Is.EqualTo("Kamienny dom"));
            Assert.That(shelter.TryStartUpgrade(hero), Is.False, "there is no fourth level");
            Assert.That(world.Refusals.Single().Reason, Is.EqualTo(RefusalReason.MaxLevel));
        }

        [UnityTest]
        public IEnumerator UpgradeOneStoneShortIsRefusedAndCostsNothing()
        {
            Building shelter = AddReady("Shelter");
            world.Give("SatchelPack");
            world.Give("Wood", 25);
            world.Give("Stone", 9);

            Assert.That(shelter.TryStartUpgrade(hero), Is.False);
            yield return null;

            Refusal refusal = world.Refusals.Single();
            Assert.That(refusal.Reason, Is.EqualTo(RefusalReason.MissingItems));
            Assert.That(refusal.Missing.Single(), Is.EqualTo(new ItemAmount(SmallWorld.Item("Stone"), 1)));
            Assert.That(world.Count("Wood"), Is.EqualTo(25));
            Assert.That(shelter.State, Is.EqualTo(BuildingState.Ready));

            world.Give("Stone");
            Assert.That(shelter.TryStartUpgrade(hero), Is.True, "exactly enough");
        }

        [UnityTest]
        public IEnumerator HeroRestsOnlyNearAFinishedShelter()
        {
            Building shelter = AddReady("Shelter");
            hero.MoveTo(new Vector3(2f, 0f, 0f));
            yield return SmallWorld.Until(() => hero.Activity == HeroActivity.Idle, 3f, "arrival");

            float before = hero.Health.Current;
            yield return new WaitForSeconds(10f);
            Assert.That(hero.Health.Current - before, Is.EqualTo(10f).Within(1f), "a point every second");

            hero.MoveTo(new Vector3(-6f, 0f, -6f));
            yield return SmallWorld.Until(() => Vector3.Distance(hero.transform.position, shelter.Position) > 8.1f, 5f, "leaving");
            float away = hero.Health.Current;
            yield return new WaitForSeconds(3f);
            Assert.That(hero.Health.Current, Is.EqualTo(away), "too far");
        }

        [UnityTest]
        public IEnumerator StumpsDisappearUnderTheBuildingForGood()
        {
            world.Give("Axe");
            ResourceNode under = world.AddNode("TreeSpring", Place + new Vector3(1f, 0f, 0.5f));
            ResourceNode besideTheWall = world.AddNode("TreeSpring", Place + new Vector3(-2.7f, 0f, 0f));
            ResourceNode away = world.AddNode("TreeSpring", Place + new Vector3(0f, 0f, 6f));
            yield return null;
            Time.timeScale = 3f;
            foreach (ResourceNode tree in new[] { under, besideTheWall })
            {
                hero.InteractWith(tree);
                yield return SmallWorld.Until(() => !tree.IsAvailable, 15f, "stump");
                hero.Stop();
            }

            // He must not stand in the way himself.
            hero.MoveTo(Vector3.zero);
            yield return SmallWorld.Until(() => hero.Activity == HeroActivity.Idle, 5f, "leaving");
            int wood = world.Count("Wood");
            placer.Begin(Definition("Workshop"));
            yield return world.Click(MouseButton.Right, Place);
            Assert.That(world.Session.Buildings.All.Count, Is.EqualTo(1), "building on the stumps");
            Assert.That(world.Count("Wood"), Is.EqualTo(wood - 10));
            yield return null;
            Assert.That(under == null, Is.True, "stump under the building");
            Assert.That(besideTheWall == null, Is.True, "stump by the wall");
            Assert.That(ResourceNode.All, Is.EqualTo(new[] { away }), "the tree further away stays");
        }

        [UnityTest]
        public IEnumerator FinishedBuildingOpensOnceForEveryClick()
        {
            Building workshop = AddReady("Workshop");
            int opened = 0;
            world.Session.Buildings.Opened += _ => opened++;

            for (int click = 1; click <= 2; click++)
            {
                yield return world.Click(MouseButton.Right, workshop.Position + Vector3.up);
                yield return SmallWorld.Until(() => opened == click, 4f, "open building");
                yield return new WaitForSeconds(1f);
                Assert.That(opened, Is.EqualTo(click));
                Assert.That(hero.Activity, Is.EqualTo(HeroActivity.Idle));
            }
        }

        private (Vector3 place, RefusalReason expected) PutInTheWay(Obstacle obstacle)
        {
            switch (obstacle)
            {
                case Obstacle.Water:
                    return (SmallWorld.Sea, RefusalReason.BadGround);
                case Obstacle.Slope:
                    return (new Vector3(SmallWorld.Plateau.x + 3f, 0f, SmallWorld.Plateau.z - 3f), RefusalReason.BadGround);
                case Obstacle.Tree:
                    world.AddNode("TreeSpring", Place + new Vector3(1f, 0f, 1f));
                    return (Place, RefusalReason.PlaceTaken);
                case Obstacle.Chest:
                    world.AddChest(Place + new Vector3(-1f, 0f, 1f));
                    return (Place, RefusalReason.PlaceTaken);
                case Obstacle.Building:
                    world.AddBuilding("Shelter", 1, Place + new Vector3(3f, 0f, 0f));
                    return (Place, RefusalReason.PlaceTaken);
                case Obstacle.Hero:
                    return (hero.transform.position + Vector3.right, RefusalReason.PlaceTaken);
                case Obstacle.NoWay:
                    world.AddWall(Place, 9f);
                    return (Place, RefusalReason.Unreachable);
                case Obstacle.OneWoodShort:
                    return (Place, RefusalReason.MissingItems);
                default:
                    throw new ArgumentOutOfRangeException(nameof(obstacle));
            }
        }

        /// <summary>A building of the first level that has been really raised, so it also looks like one.</summary>
        private Building AddReady(string name)
        {
            Building building = world.AddBuilding(name, 0, Place, BuildingState.UnderConstruction);
            world.Session.Buildings.Register(building);
            while (building.Work(hero))
            {
                // Every call is one hit of the hammer.
            }

            Assert.That(building.Level, Is.EqualTo(1));
            return building;
        }

        private static string ModelOf(Building building) => building.transform.Cast<Transform>()
            .Select(child => child.name.Replace("(Clone)", ""))
            .Single(name => name.Contains("_L"));

        private static BuildingDefinition Definition(string name) => SmallWorld.Data<BuildingDefinition>("Buildings/" + name);
    }
}

using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using PGK.UI;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;
using Object = UnityEngine.Object;

namespace PGK.Tests
{
    /// <summary>Orders on the real island: with a mouse, in places where nobody can walk, during a pause and across a restart.</summary>
    public class IslandOrdersTests
    {
        public enum Moment
        {
            Walking,
            Gathering,
            Building
        }

        private const float SteepSlope = 50f;

        private IslandGame game;
        private Hero hero;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            game = new IslandGame();
            yield return game.Load();
            hero = game.Hero;
        }

        [UnityTearDown]
        public IEnumerator TearDown() => game.Unload();

        [UnityTest]
        public IEnumerator MouseSelectsTheHeroSendsHimAndOpensTheChest()
        {
            yield return SelectWithMouse();

            Vector3 place = GroundAt(hero.transform.position + new Vector3(-4f, 0f, 3f));
            yield return game.Click(MouseButton.Right, place);
            Assert.That(hero.Activity, Is.EqualTo(HeroActivity.Walk));
            yield return SmallWorld.Until(() => hero.Activity == HeroActivity.Idle, 5f, "arrival");
            Assert.That(Vector3.Distance(hero.transform.position, place), Is.LessThan(0.5f));

            yield return game.Click(MouseButton.Right, game.Chest.Position + Vector3.up * 0.4f);
            Assert.That(hero.Target, Is.SameAs(game.Chest));
            yield return SmallWorld.Until(() => game.Chest.IsOpened, 10f, "open chest");
            Assert.That(hero.Inventory.Items.Select(entry => entry.Item.name),
                Is.EquivalentTo(new[] { "Axe", "OldRod", "SatchelPack" }));
            Assert.That(game.Refusals, Is.Empty);
        }

        [UnityTest]
        public IEnumerator HeroWhoIsNotSelectedOnlyExplains()
        {
            Vector3 before = hero.transform.position;

            yield return game.Click(MouseButton.Right, GroundAt(before + new Vector3(-4f, 0f, 3f)));
            yield return game.Click(MouseButton.Right, game.Chest.Position + Vector3.up * 0.4f);
            yield return new WaitForSeconds(1f);

            Assert.That(game.Refusals.Select(refusal => refusal.Reason),
                Is.EqualTo(new[] { RefusalReason.HeroNotSelected, RefusalReason.HeroNotSelected }));
            Assert.That(hero.transform.position, Is.EqualTo(before));
            Assert.That(hero.Target, Is.Null);
            Assert.That(game.Chest.IsOpened, Is.False);
        }

        [UnityTest]
        public IEnumerator ClicksOnTheInterfaceDoNotReachTheWorld(
            [Values(MouseButton.Left, MouseButton.Right)] MouseButton button)
        {
            yield return SelectWithMouse();
            Vector3 before = hero.transform.position;

            yield return game.Click(button, game.Interface.StatusArea.Q<ValueBar>("health"));
            yield return game.Click(button, game.Interface.BuildArea.Q<BuildButton>("Workshop"));

            Assert.That(game.Session.Placer.IsPlacing, Is.True, "the button works with both mouse buttons");
            Assert.That(hero.IsSelected, Is.True);
            Assert.That(hero.Activity, Is.EqualTo(HeroActivity.Idle));
            Assert.That(hero.transform.position, Is.EqualTo(before));
            Assert.That(game.Session.Buildings.All, Is.Empty);
            Assert.That(game.Refusals, Is.Empty);
        }

        [UnityTest]
        public IEnumerator HeroIsNeverSentIntoTheSeaOrOntoACliff()
        {
            const float step = 3f;
            var agent = hero.GetComponent<NavMeshAgent>();
            int refusedInWater = 0;
            int refusedOnCliffs = 0;
            for (float x = -120f; x <= 120f; x += step)
            {
                for (float z = -120f; z <= 120f; z += step)
                {
                    if (!TryGetGround(new Vector3(x, 0f, z), out RaycastHit ground))
                    {
                        continue;
                    }

                    bool isWater = ground.point.y < 0f;
                    bool isCliff = !isWater && SlopeOf(ground) > SteepSlope;
                    if (!isWater && !isCliff)
                    {
                        continue;
                    }

                    // The player clicks on the surface of the water, not on the bed of the sea.
                    Vector3 clicked = isWater ? new Vector3(x, 0f, z) : ground.point;
                    if (!hero.MoveTo(clicked))
                    {
                        refusedInWater += isWater ? 1 : 0;
                        refusedOnCliffs += isCliff ? 1 : 0;
                        continue;
                    }

                    Assert.That(TryGetGround(agent.pathEndPosition, out RaycastHit end), Is.True, $"ground at the end of the way to {clicked}");
                    Assert.That(end.point.y, Is.GreaterThan(0f), $"sent into the water by a click at {clicked}");
                    Assert.That(Vector3.Distance(end.point, clicked), Is.LessThan(2f), $"sent far away from {clicked}");
                    hero.Stop();
                }
            }

            Assert.That(refusedInWater, Is.GreaterThan(100), "refused clicks on the sea");
            Assert.That(refusedOnCliffs, Is.GreaterThan(20), "refused clicks on cliffs");
            Assert.That(game.Refusals.Select(refusal => refusal.Reason), Is.All.EqualTo(RefusalReason.Unreachable));
            yield return null;
        }

        [UnityTest]
        public IEnumerator HeroStaysDryOnTheWayAlongTheShore()
        {
            Time.timeScale = 4f;
            int visited = 0;
            for (int angle = 180; angle < 540; angle += 30)
            {
                Vector3 shore = LastDryPlace(Quaternion.Euler(0f, angle, 0f) * Vector3.forward);
                if (!hero.MoveTo(shore))
                {
                    continue; // A rocky coast, where nobody can walk.
                }

                visited++;
                while (hero.Activity == HeroActivity.Walk)
                {
                    yield return null;
                    Vector3 feet = hero.transform.position;
                    Assert.That(TryGetGround(feet, out RaycastHit ground), Is.True, $"ground at {feet}");
                    Assert.That(ground.point.y, Is.GreaterThan(0f), $"in the water at {feet}");
                    Assert.That(feet.y, Is.EqualTo(ground.point.y).Within(0.4f), $"feet on the ground at {feet}");
                }
            }

            // The other half of the coast are cliffs.
            Assert.That(visited, Is.GreaterThanOrEqualTo(6), "visited beaches");
        }

        [UnityTest]
        public IEnumerator HeroChoosesTheNextPlaceByTheLengthOfTheWay()
        {
            const float searchRadius = 12f;
            const float longestWay = 24f;
            var agent = hero.GetComponent<NavMeshAgent>();
            int chosen = 0;
            foreach (ResourceNode node in ResourceNode.All.ToList())
            {
                Assert.That(NavMesh.SamplePosition(node.Position, out NavMeshHit place, node.InteractionRange, NavMesh.AllAreas), Is.True, node.name);
                agent.Warp(place.position);
                float shortest = ResourceNode.All
                    .Where(other => other != node && other.Definition == node.Definition
                        && Vector3.Distance(other.Position, node.Position) <= searchRadius)
                    .Select(other => hero.WalkingDistanceTo(other))
                    .Where(way => way <= longestWay)
                    .DefaultIfEmpty(float.PositiveInfinity).Min();

                IInteractable next = node.FindNext(hero);
                float way = next != null ? hero.WalkingDistanceTo(next) : float.PositiveInfinity;
                Assert.That(way, Is.EqualTo(shortest).Within(0.01f), $"after {node.name}");
                chosen += next != null ? 1 : 0;
            }

            Assert.That(chosen, Is.GreaterThan(100), "places with a neighbour");
            yield return null;
        }

        [UnityTest]
        public IEnumerator PauseStopsEverythingAndLosesNothing([Values] Moment moment)
        {
            yield return Reach(moment);
            Building building = game.Session.Buildings.All.FirstOrDefault();

            game.Session.SetPaused(true);
            Vector3 place = hero.transform.position;
            IInteractable target = hero.Target;
            int wood = game.Count("Wood");
            float progress = building != null ? building.Progress : 0f;
            float health = hero.Health.Current;
            for (int frame = 0; frame < 200; frame++)
            {
                yield return null;
            }

            Assert.That(hero.transform.position, Is.EqualTo(place));
            Assert.That(hero.Target, Is.SameAs(target));
            Assert.That(game.Count("Wood"), Is.EqualTo(wood));
            Assert.That(hero.Health.Current, Is.EqualTo(health));
            if (building != null)
            {
                Assert.That(building.Progress, Is.EqualTo(progress));
            }

            game.Session.SetPaused(false);
            switch (moment)
            {
                case Moment.Walking:
                    yield return SmallWorld.Until(() => game.Chest.IsOpened, 10f, "open chest after the pause");
                    break;
                case Moment.Gathering:
                    yield return SmallWorld.Until(() => game.Count("Wood") > wood, 5f, "wood after the pause");
                    break;
                case Moment.Building:
                    yield return SmallWorld.Until(() => building.Level == 1, 7f, "building after the pause");
                    break;
            }

            Assert.That(game.Refusals, Is.Empty);
        }

        [UnityTest]
        public IEnumerator PlacesDoNotGrowBackDuringAPause()
        {
            ResourceNode stones = game.Nearest("LooseStones");
            hero.InteractWith(stones);
            yield return SmallWorld.Until(() => !stones.IsAvailable, 30f, "empty place");
            hero.Stop();
            Time.timeScale = 10f;
            yield return new WaitForSeconds(stones.Definition.RespawnSeconds - 2f);
            Assert.That(stones.IsAvailable, Is.False, "just before the end");

            game.Session.SetPaused(true);
            for (int frame = 0; frame < 200; frame++)
            {
                yield return null;
            }

            Assert.That(stones.IsAvailable, Is.False, "during the pause");
            game.Session.SetPaused(false);
            hero.MoveTo(hero.transform.position + new Vector3(3f, 0f, 0f));
            yield return SmallWorld.Until(() => stones.IsAvailable, 5f, "full again");
        }

        [UnityTest]
        public IEnumerator RestartInTheMiddleGivesAFreshGame([Values] Moment moment, [Values(false, true)] bool paused)
        {
            Vector3 start = hero.transform.position;
            int places = ResourceNode.All.Count;
            yield return Reach(moment);
            game.Session.Placer.Begin(SmallWorld.Data<BuildingDefinition>("Buildings/Shelter"));
            game.Session.SetPaused(paused);

            GameSession old = game.Session;
            old.Restart();
            yield return SmallWorld.Until(() => old == null, 5f, "the old game is gone");
            yield return game.FindParts();
            hero = game.Hero;

            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(game.Session.IsPaused, Is.False);
            Assert.That(game.Session.Placer.IsPlacing, Is.False);
            Assert.That(Vector3.Distance(hero.transform.position, start), Is.LessThan(0.1f), "back on the beach");
            Assert.That(hero.Inventory.Items, Is.Empty);
            Assert.That(hero.Health.Current, Is.EqualTo(60f));
            Assert.That(hero.IsSelected, Is.False);
            Assert.That(game.Chest.IsOpened, Is.False);
            Assert.That(game.Session.Buildings.All, Is.Empty);
            Assert.That(game.Session.Objectives.CompletedCount, Is.Zero);
            Assert.That(ResourceNode.All.Count, Is.EqualTo(places), "places to gather");
            Assert.That(ResourceNode.All.Select(node => node.IsAvailable), Is.All.True);

            yield return CheckThatEverythingHappensOnce();
        }

        /// <summary>A script that forgot to stop listening in the old scene would do everything twice.</summary>
        private IEnumerator CheckThatEverythingHappensOnce()
        {
            yield return game.Mouse.Tap(Key.Escape);
            Assert.That(game.Session.IsPaused, Is.True, "one press pauses");
            yield return game.Mouse.Tap(Key.Escape);
            Assert.That(game.Session.IsPaused, Is.False, "the next one resumes");

            int completed = 0;
            int orders = 0;
            game.Session.Objectives.Completed += _ => completed++;
            game.Session.Input.GroundOrdered += _ => orders++;
            yield return SelectWithMouse();
            yield return game.Click(MouseButton.Right, GroundAt(hero.transform.position + new Vector3(-3f, 0f, 2f)));
            Assert.That(orders, Is.EqualTo(1), "orders");

            yield return game.Click(MouseButton.Right, game.Chest.Position + Vector3.up * 0.4f);
            yield return SmallWorld.Until(() => game.Chest.IsOpened, 10f, "open chest");
            Assert.That(completed, Is.EqualTo(1), "objectives");
            Assert.That(hero.Inventory.Items.Select(entry => entry.Amount), Is.EqualTo(new[] { 1, 1, 1 }));
            string[] messages = game.Interface.MessageArea.Query<MessageBubble>().ToList().Select(bubble => bubble.Text).ToArray();
            Assert.That(messages, Is.Unique);
            Assert.That(game.Refusals, Is.Empty);
        }

        /// <summary>Brings the hero to the middle of a walk to the chest, of cutting a tree or of raising a workshop.</summary>
        private IEnumerator Reach(Moment moment)
        {
            switch (moment)
            {
                case Moment.Walking:
                    hero.InteractWith(game.Chest);
                    yield return new WaitForSeconds(0.4f);
                    Assert.That(hero.Activity, Is.EqualTo(HeroActivity.Walk));
                    break;
                case Moment.Gathering:
                    game.Give("Axe");
                    hero.InteractWith(game.Nearest("TreeSpring"));
                    yield return SmallWorld.Until(() => game.Count("Wood") == 1, 30f, "wood");
                    Assert.That(hero.Activity, Is.EqualTo(HeroActivity.Chop));
                    break;
                case Moment.Building:
                    game.Give("Wood", 10);
                    game.Session.Placer.Begin(SmallWorld.Data<BuildingDefinition>("Buildings/Workshop"));
                    yield return game.PointAtFreePlace();
                    Assert.That(game.Session.Placer.TryPlace(hero), Is.True);
                    Building building = game.Session.Buildings.All.Single();
                    yield return SmallWorld.Until(() => building.Progress > 0.3f, 10f, "progress");
                    Assert.That(hero.Activity, Is.EqualTo(HeroActivity.Build));
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(moment));
            }
        }

        private IEnumerator SelectWithMouse()
        {
            yield return game.Click(MouseButton.Left, hero.transform.position + Vector3.up);
            Assert.That(hero.IsSelected, Is.True, "selected with a click");
        }

        private static Vector3 LastDryPlace(Vector3 direction)
        {
            for (float distance = 125f; distance > 0f; distance -= 0.5f)
            {
                if (TryGetGround(direction * distance, out RaycastHit ground) && ground.point.y > 0.1f)
                {
                    return ground.point;
                }
            }

            throw new InvalidOperationException($"No land towards {direction}.");
        }

        private static Vector3 GroundAt(Vector3 place)
        {
            Assert.That(TryGetGround(place, out RaycastHit ground), Is.True, $"ground at {place}");
            return ground.point;
        }

        private static bool TryGetGround(Vector3 place, out RaycastHit ground) =>
            Physics.Raycast(new Vector3(place.x, 100f, place.z), Vector3.down, out ground, 200f, LayerMask.GetMask("Ground"));

        private static float SlopeOf(RaycastHit ground) => Vector3.Angle(ground.normal, Vector3.up);
    }
}

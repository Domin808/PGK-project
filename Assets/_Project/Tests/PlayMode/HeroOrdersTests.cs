using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;
using Object = UnityEngine.Object;

namespace PGK.Tests
{
    /// <summary>Gives the hero orders with a mouse, the way a player does.</summary>
    public class HeroOrdersTests
    {
        private static readonly Vector3 East = new(6f, 0f, 0f);
        private static readonly Vector3 South = new(0f, 0f, -6f);

        private SmallWorld world;
        private Hero hero;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            world = new SmallWorld();
            hero = world.Hero;
            yield return null;
            yield return null;
        }

        [TearDown]
        public void TearDown() => world.Dispose();

        [UnityTest]
        public IEnumerator LeftButtonSelectsAndDeselects()
        {
            GameObject ring = hero.transform.Find("SelectionRing").gameObject;
            Assert.That(hero.IsSelected, Is.False, "at the start");
            Assert.That(ring.activeInHierarchy, Is.False, "ring at the start");

            yield return SelectHero();
            Assert.That(hero.IsSelected, Is.True, "clicked");
            Assert.That(ring.activeInHierarchy, Is.True, "ring after the click");

            yield return world.Click(MouseButton.Left, East);
            Assert.That(hero.IsSelected, Is.False, "clicked elsewhere");
            Assert.That(ring.activeInHierarchy, Is.False, "ring after clicking elsewhere");
        }

        [UnityTest]
        public IEnumerator SelectedHeroWalksToTheClickedPlace()
        {
            Vector3 ordered = Vector3.zero;
            world.Session.Input.GroundOrdered += place => ordered = place;
            yield return SelectHero();

            yield return world.Click(MouseButton.Right, East);
            Assert.That(hero.Activity, Is.EqualTo(HeroActivity.Walk));
            Assert.That(ordered, Is.EqualTo(East).Using<Vector3>((a, b) => (a - b).magnitude < 0.2f ? 0 : 1), "reported place");
            Assert.That(GameObject.Find("OrderMarker(Clone)"), Is.Not.Null, "marker on the ground");

            float start = Time.time;
            yield return UntilIdle(5f);
            Assert.That(world.DistanceTo(East), Is.LessThan(0.2f));
            Assert.That(Time.time - start, Is.EqualTo(East.magnitude / 4.5f).Within(0.5f), "walks 4.5 m/s");
            Assert.That(world.Refusals, Is.Empty);
        }

        [UnityTest]
        public IEnumerator HeroWhoIsNotSelectedStaysAndSaysWhy()
        {
            SampleTarget target = world.AddTarget(South);

            yield return world.Click(MouseButton.Right, East);
            yield return world.Click(MouseButton.Right, target.Position + Vector3.up * 0.5f);

            Assert.That(world.Refusals.Select(refusal => refusal.Reason),
                Is.EqualTo(new[] { RefusalReason.HeroNotSelected, RefusalReason.HeroNotSelected }));
            Assert.That(hero.Activity, Is.EqualTo(HeroActivity.Idle));
            Assert.That(world.DistanceTo(Vector3.zero), Is.LessThan(0.05f));
        }

        [UnityTest]
        public IEnumerator UnreachablePlaceDoesNotStopTheWalk([Values(true, false)] bool onWater)
        {
            yield return SelectHero();
            yield return world.Click(MouseButton.Right, East);

            yield return world.Click(MouseButton.Right, onWater ? SmallWorld.Sea : SmallWorld.Plateau);

            Assert.That(world.Refusals.Single().Reason, Is.EqualTo(RefusalReason.Unreachable));
            Assert.That(hero.Activity, Is.EqualTo(HeroActivity.Walk), "still walking");
            yield return UntilIdle(5f);
            Assert.That(world.DistanceTo(East), Is.LessThan(0.2f), "reached the first place");
        }

        [UnityTest]
        public IEnumerator RefusedOrderDoesNotStopTheWork()
        {
            SampleTarget target = world.AddTarget(South, cycles: 100);
            ResourceNode tree = world.AddNode("TreeSpring", new Vector3(3f, 0f, 0f));
            yield return SelectHero();
            yield return world.Click(MouseButton.Right, target.Position + Vector3.up * 0.5f);
            yield return SmallWorld.Until(() => target.CyclesDone > 0, 5f, "work");

            yield return world.Click(MouseButton.Right, SmallWorld.Sea);
            yield return world.Click(MouseButton.Right, tree.Position + Vector3.up);

            Assert.That(world.Refusals.Select(refusal => refusal.Reason),
                Is.EqualTo(new[] { RefusalReason.Unreachable, RefusalReason.MissingTool }));
            Assert.That(world.Refusals[1].Subject, Is.EqualTo(tree.RequiredTool));
            Assert.That(hero.Target, Is.SameAs(target));
            int before = target.CyclesDone;
            yield return new WaitForSeconds(0.9f);
            Assert.That(target.CyclesDone, Is.GreaterThanOrEqualTo(before + 2), "keeps working");
        }

        [UnityTest]
        public IEnumerator TargetIsWorkedOnInItsRhythm()
        {
            const float cycle = 0.5f;
            SampleTarget target = world.AddTarget(South, cycles: 4, workSeconds: cycle);
            float started = 0f;
            hero.WorkStarted += () => started = Time.time;
            yield return SelectHero();

            yield return world.Click(MouseButton.Right, target.Position + Vector3.up * 0.5f);
            Assert.That(hero.Activity, Is.EqualTo(HeroActivity.Walk));
            yield return SmallWorld.Until(() => started > 0f, 5f, "work");
            Assert.That(hero.Activity, Is.EqualTo(target.Activity));
            Assert.That(world.DistanceTo(target.Position), Is.LessThanOrEqualTo(target.InteractionRange + 0.1f));

            for (int done = 1; done <= 4; done++)
            {
                yield return SmallWorld.Until(() => target.CyclesDone >= done, 1f, $"cycle {done}");
                Assert.That(Time.time - started, Is.EqualTo(done * cycle).Within(0.1f), $"cycle {done}");
            }

            Vector3 toTarget = target.Position - hero.transform.position;
            toTarget.y = 0f;
            Assert.That(Vector3.Angle(hero.transform.forward, toTarget), Is.LessThan(5f), "faces the target");
            yield return UntilIdle(1f);
        }

        [UnityTest]
        public IEnumerator NewOrderReplacesTheWalkAndTheWork()
        {
            SampleTarget target = world.AddTarget(South, cycles: 100, workSeconds: 1f);
            yield return SelectHero();
            yield return world.Click(MouseButton.Right, East);
            yield return new WaitForSeconds(0.3f);

            yield return world.Click(MouseButton.Right, target.Position + Vector3.up * 0.5f);
            yield return SmallWorld.Until(() => hero.Activity == target.Activity, 5f, "work after a changed order");
            yield return new WaitForSeconds(0.7f);

            yield return world.Click(MouseButton.Right, Vector3.right * 2f);
            Assert.That(hero.Activity, Is.EqualTo(HeroActivity.Walk));
            Assert.That(hero.Target, Is.Null);
            yield return UntilIdle(5f);
            Assert.That(target.CyclesDone, Is.Zero, "the unfinished cycle is lost");
            Assert.That(world.DistanceTo(Vector3.right * 2f), Is.LessThan(0.2f));
        }

        [UnityTest]
        public IEnumerator LastOfQuickOrdersCounts()
        {
            SampleTarget first = world.AddTarget(South);
            SampleTarget second = world.AddTarget(new Vector3(5f, 0f, -5f), cycles: 1);
            hero.SetSelected(true);

            // All of them in one frame, faster than any player.
            hero.MoveTo(East);
            hero.InteractWith(first);
            hero.MoveTo(-East);
            hero.InteractWith(second);

            yield return SmallWorld.Until(() => second.CyclesDone == 1, 8f, "the last target");
            yield return UntilIdle(1f);
            Assert.That(first.CyclesDone, Is.Zero);
            Assert.That(world.Refusals, Is.Empty);
        }

        [UnityTest]
        public IEnumerator SecondClickOnTheSameTargetDoesNotWasteTheCycle()
        {
            SampleTarget target = world.AddTarget(South, cycles: 1, workSeconds: 1f);
            yield return SelectHero();
            yield return world.Click(MouseButton.Right, target.Position + Vector3.up * 0.5f);
            yield return SmallWorld.Until(() => hero.Activity == target.Activity, 5f, "work");
            float started = Time.time;

            yield return new WaitForSeconds(0.6f);
            yield return world.Click(MouseButton.Right, target.Position + Vector3.up * 0.5f);
            yield return SmallWorld.Until(() => target.CyclesDone == 1, 2f, "the only cycle");

            Assert.That(Time.time - started, Is.EqualTo(1f).Within(0.15f));
        }

        [UnityTest]
        public IEnumerator TargetGoneOnTheWayOrDuringWorkStopsTheHero([Values(true, false)] bool duringWork)
        {
            SampleTarget target = world.AddTarget(South, cycles: 100);
            yield return SelectHero();
            yield return world.Click(MouseButton.Right, target.Position + Vector3.up * 0.5f);
            HeroActivity expected = duringWork ? target.Activity : HeroActivity.Walk;
            yield return SmallWorld.Until(() => hero.Activity == expected, 5f, expected.ToString());

            Object.Destroy(target.gameObject);
            yield return null;
            yield return null;

            Assert.That(hero.Activity, Is.EqualTo(HeroActivity.Idle));
            Assert.That(hero.Target, Is.Null);
            Assert.That(world.Session.Input.Hovered, Is.Null);

            // He still listens to the next order.
            yield return world.Click(MouseButton.Right, East);
            yield return UntilIdle(6f);
            Assert.That(world.DistanceTo(East), Is.LessThan(0.2f));
        }

        [UnityTest]
        public IEnumerator PausedGameIgnoresClicksAndWaits()
        {
            SampleTarget target = world.AddTarget(South, cycles: 100, workSeconds: 0.3f);
            yield return SelectHero();
            yield return world.Click(MouseButton.Right, target.Position + Vector3.up * 0.5f);
            yield return SmallWorld.Until(() => target.CyclesDone > 0, 5f, "work");

            world.Session.SetPaused(true);
            int before = target.CyclesDone;
            yield return world.Click(MouseButton.Right, East);
            yield return world.Click(MouseButton.Left, East);
            yield return new WaitForSecondsRealtime(0.7f);
            Assert.That(target.CyclesDone, Is.EqualTo(before), "no work");
            Assert.That(hero.IsSelected, Is.True);
            Assert.That(hero.Target, Is.SameAs(target), "the same order");

            world.Session.SetPaused(false);
            yield return SmallWorld.Until(() => target.CyclesDone > before, 1f, "work after the pause");
        }

        [UnityTest]
        public IEnumerator ClickOnTheInterfaceIsNotAnOrder()
        {
            yield return SelectHero();
            bool isOver = true;
            world.Session.Input.PointerOverUi = () => isOver;

            yield return world.Click(MouseButton.Right, East);
            yield return world.Click(MouseButton.Left, East);
            Assert.That(hero.IsSelected, Is.True);
            Assert.That(hero.Activity, Is.EqualTo(HeroActivity.Idle));
            Assert.That(world.Refusals, Is.Empty);

            isOver = false;
            yield return world.Click(MouseButton.Right, East);
            Assert.That(hero.Activity, Is.EqualTo(HeroActivity.Walk));
        }

        [UnityTest]
        public IEnumerator WayClosedDuringTheWalkEndsItWithAReason()
        {
            SampleTarget target = world.AddTarget(new Vector3(9f, 0f, -9f));
            hero.InteractWith(target);
            yield return new WaitForSeconds(0.4f);

            GameObject wall = world.AddWall(target.Position, 8f);
            yield return SmallWorld.Until(() => world.Refusals.Count > 0, 6f, "refusal");

            Assert.That(world.Refusals.Single().Reason, Is.EqualTo(RefusalReason.Unreachable));
            Assert.That(hero.Activity, Is.EqualTo(HeroActivity.Idle));
            Assert.That(target.CyclesDone, Is.Zero);

            Object.Destroy(wall);
            yield return null;
            yield return null;
            Assert.That(hero.InteractWith(target), Is.True, "open again");
            yield return SmallWorld.Until(() => target.CyclesDone > 0, 6f, "work");
        }

        [UnityTest]
        public IEnumerator RightClickWhilePlacingABuildingIsNotAWalk()
        {
            bool isSent = false;
            world.Session.Input.GroundOrdered += _ => isSent = true;
            world.Session.Placer.Begin(SmallWorld.Data<BuildingDefinition>("Buildings/Workshop"));

            yield return world.Click(MouseButton.Right, East);
            Assert.That(world.Refusals.Single().Reason, Is.EqualTo(RefusalReason.HeroNotSelected));

            hero.SetSelected(true);
            yield return world.Click(MouseButton.Right, East);
            Assert.That(isSent, Is.False);

            world.Session.Placer.Cancel();
            yield return world.Click(MouseButton.Right, East);
            Assert.That(isSent, Is.True, "after leaving the mode");
        }

        [UnityTest]
        public IEnumerator EatingDoesNotInterruptTheWork()
        {
            SampleTarget target = world.AddTarget(South, cycles: 100, workSeconds: 0.3f);
            world.Give("Fish", 5);
            hero.InteractWith(target);
            yield return SmallWorld.Until(() => target.CyclesDone > 0, 5f, "work");

            for (int i = 0; i < 5; i++)
            {
                hero.Eat(SmallWorld.Item("Fish"));
            }

            Assert.That(hero.Health.Current, Is.EqualTo(100f), "60 + 15 + 15 + 10");
            Assert.That(world.Count("Fish"), Is.EqualTo(2), "full health stops the feast");
            Assert.That(world.Refusals.Select(refusal => refusal.Reason),
                Is.EqualTo(new[] { RefusalReason.NothingToHeal, RefusalReason.NothingToHeal }));
            Assert.That(hero.Target, Is.SameAs(target));
        }

        private IEnumerator SelectHero()
        {
            yield return world.Click(MouseButton.Left, hero.transform.position + Vector3.up);
            Assert.That(hero.IsSelected, Is.True, "selected with a click");
        }

        private IEnumerator UntilIdle(float seconds) =>
            SmallWorld.Until(() => hero.Activity == HeroActivity.Idle, seconds, "the hero stops");
    }
}

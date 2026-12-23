using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace PGK.Tests
{
    /// <summary>Rules of the hero that need no scene. There is no NavMesh here, so he can work only on what is within his reach.</summary>
    public class HeroTests
    {
        private readonly List<Refusal> refusals = new();
        private Hero hero;

        [SetUp]
        public void SetUp()
        {
            refusals.Clear();
            hero = TestDefinitions.Hero();
            hero.Refused += refusals.Add;
        }

        [TearDown]
        public void TearDown() => TestDefinitions.DestroyAll();

        [Test]
        public void EatingHealsAndTakesOnePiece()
        {
            ItemDefinition fish = TestDefinitions.Resource("Fish", healAmount: 15);
            hero.Inventory.Add(fish, 3);

            Assert.That(hero.Eat(fish), Is.True);

            Assert.That(hero.Health.Current, Is.EqualTo(75f));
            Assert.That(hero.Inventory.CountOf(fish), Is.EqualTo(2));
            Assert.That(refusals, Is.Empty);
        }

        [Test]
        public void EatingDoesNotExceedFullHealth()
        {
            ItemDefinition fish = TestDefinitions.Resource("Fish", healAmount: 15);
            hero.Inventory.Add(fish, 1);
            hero.Health.Heal(30f);

            Assert.That(hero.Eat(fish), Is.True);

            Assert.That(hero.Health.Current, Is.EqualTo(100f));
            Assert.That(hero.Inventory.CountOf(fish), Is.Zero);
        }

        [Test]
        public void HealthyHeroDoesNotWasteFood()
        {
            ItemDefinition fish = TestDefinitions.Resource("Fish", healAmount: 15);
            hero.Inventory.Add(fish, 1);
            hero.Health.Heal(40f);

            Assert.That(hero.Eat(fish), Is.False);

            Assert.That(hero.Inventory.CountOf(fish), Is.EqualTo(1));
            AssertRefusedOnce(RefusalReason.NothingToHeal);
        }

        [Test]
        public void HeroCannotEatWhatHeDoesNotHave()
        {
            ItemDefinition fish = TestDefinitions.Resource("Fish", healAmount: 15);

            Assert.That(hero.Eat(fish), Is.False);

            Assert.That(hero.Health.Current, Is.EqualTo(60f));
            AssertRefusedOnce(RefusalReason.MissingItems);
            Assert.That(refusals[0].Missing, Is.EqualTo(new[] { new ItemAmount(fish, 1) }));
        }

        [Test]
        public void OnlyFoodIsEaten()
        {
            ItemDefinition wood = TestDefinitions.Resource("Wood");
            hero.Inventory.Add(wood, 1);

            Assert.That(hero.Eat(wood), Is.False);
            Assert.That(hero.Eat(null), Is.False);

            Assert.That(hero.Inventory.CountOf(wood), Is.EqualTo(1));
        }

        [Test]
        public void TargetWithinReachIsWorkedOnAtOnceWithTheBestTool()
        {
            ToolKind axes = TestDefinitions.ToolKind("Axes");
            ItemDefinition sturdyAxe = TestDefinitions.Tool("SturdyAxe", axes, power: 2f);
            hero.Inventory.Add(TestDefinitions.Tool("Axe", axes), 1);
            hero.Inventory.Add(sturdyAxe, 1);
            var tree = new FakeTarget { RequiredTool = axes };

            Assert.That(hero.InteractWith(tree), Is.True);

            Assert.That(hero.Target, Is.SameAs(tree));
            Assert.That(hero.Activity, Is.EqualTo(HeroActivity.Chop));
            Assert.That(hero.HeldItem, Is.EqualTo(sturdyAxe));
        }

        [Test]
        public void StopEndsTheWork()
        {
            hero.InteractWith(new FakeTarget());

            hero.Stop();

            Assert.That(hero.Target, Is.Null);
            Assert.That(hero.Activity, Is.EqualTo(HeroActivity.Idle));
            Assert.That(hero.HeldItem, Is.Null);
        }

        [Test]
        public void NewTargetReplacesThePreviousOne()
        {
            var rock = new FakeTarget { Activity = HeroActivity.Mine };
            hero.InteractWith(new FakeTarget());

            Assert.That(hero.InteractWith(rock), Is.True);

            Assert.That(hero.Target, Is.SameAs(rock));
            Assert.That(hero.Activity, Is.EqualTo(HeroActivity.Mine));
        }

        [Test]
        public void RefusedOrderDoesNotInterruptTheWork()
        {
            var tree = new FakeTarget();
            hero.InteractWith(tree);

            Assert.That(hero.MoveTo(Vector3.one), Is.False, "place without a path");
            Assert.That(hero.InteractWith(new FakeTarget { Position = Vector3.right * 9f }), Is.False, "target without a path");
            Assert.That(hero.InteractWith(new FakeTarget { Answer = new Refusal(RefusalReason.InventoryFull) }), Is.False, "target that refuses");

            Assert.That(refusals.ConvertAll(refusal => refusal.Reason), Is.EqualTo(new[]
            {
                RefusalReason.Unreachable, RefusalReason.Unreachable, RefusalReason.InventoryFull
            }));
            Assert.That(hero.Target, Is.SameAs(tree));
            Assert.That(hero.Activity, Is.EqualTo(HeroActivity.Chop));
        }

        [Test]
        public void MissingAndUsedUpTargetsAreRefused()
        {
            Building destroyed = TestDefinitions.ReadyBuilding(TestDefinitions.Building("Hut"), 1);
            UnityEngine.Object.DestroyImmediate(destroyed.gameObject);

            Assert.That(hero.InteractWith(null), Is.False, "null");
            Assert.That(hero.InteractWith(destroyed), Is.False, "destroyed");
            Assert.That(hero.InteractWith(new FakeTarget { IsAvailable = false }), Is.False, "used up");

            Assert.That(refusals, Has.Count.EqualTo(3).And.All.Matches<Refusal>(refusal => refusal.Reason == RefusalReason.NotReady));
        }

        [Test]
        public void EveryCycleTakesItsTime()
        {
            var tree = new FakeTarget { Seconds = 1.2f, CyclesLeft = 10 };
            var loop = new WorkLoop(hero);
            loop.Begin(tree);

            Assert.That(loop.Advance(1.1f), Is.EqualTo(WorkResult.Continues));
            Assert.That(tree.CyclesDone, Is.Zero, "before the first cycle ends");

            loop.Advance(0.2f);
            Assert.That(tree.CyclesDone, Is.EqualTo(1));

            // The 0.1 s by which the first cycle was late belongs to the second one.
            loop.Advance(1.05f);
            Assert.That(tree.CyclesDone, Is.EqualTo(1));
            loop.Advance(0.06f);
            Assert.That(tree.CyclesDone, Is.EqualTo(2));
        }

        [Test]
        public void WorkFinishesWhenTheTargetHasNoMore()
        {
            var tree = new FakeTarget { CyclesLeft = 2 };
            var loop = new WorkLoop(hero);
            loop.Begin(tree);

            Assert.That(loop.Advance(1f), Is.EqualTo(WorkResult.Continues));
            Assert.That(loop.Advance(1f), Is.EqualTo(WorkResult.Finished));

            Assert.That(loop.IsRunning, Is.False);
            Assert.That(refusals, Is.Empty);
        }

        [Test]
        public void TargetIsAskedBeforeEveryCycle()
        {
            var tree = new FakeTarget { CyclesLeft = 5 };
            tree.Worked = () => tree.Answer = new Refusal(RefusalReason.InventoryFull);
            var loop = new WorkLoop(hero);
            loop.Begin(tree);

            Assert.That(loop.Advance(1f), Is.EqualTo(WorkResult.Refused));

            Assert.That(tree.CyclesDone, Is.EqualTo(1));
            Assert.That(loop.IsRunning, Is.False);
            AssertRefusedOnce(RefusalReason.InventoryFull);
        }

        [Test]
        public void CancelledCycleIsLost()
        {
            var tree = new FakeTarget();
            var loop = new WorkLoop(hero);
            loop.Begin(tree);
            loop.Advance(0.9f);

            loop.Cancel();
            loop.Begin(tree);
            loop.Advance(0.9f);

            Assert.That(tree.CyclesDone, Is.Zero);
        }

        [Test]
        public void OrderGivenByTheWorkItselfIsKept()
        {
            var door = new FakeTarget { CyclesLeft = 1 };
            var next = new FakeTarget();
            var loop = new WorkLoop(hero);
            door.Worked = () => loop.Begin(next);
            loop.Begin(door);

            Assert.That(loop.Advance(1f), Is.EqualTo(WorkResult.Continues));
            loop.Advance(1f);

            Assert.That(next.CyclesDone, Is.EqualTo(1));
        }

        [TestCase(1f, 1.2f, 1, TestName = "Tree with an axe: one slower swing")]
        [TestCase(1f, 0.6f, 1, TestName = "Tree with a sturdy axe: one quick swing")]
        [TestCase(1f, 1.5f, 1, TestName = "Rock: one slow swing")]
        [TestCase(1f, 4f, 4, TestName = "Crafting: four swings")]
        [TestCase(3f, 6f, 2, TestName = "Fishing: two pulls")]
        public void AnimationRepeatsWholeNumberOfTimesInCycle(float clipSeconds, float cycleSeconds, int expectedRepeats)
        {
            float speed = HeroAnimator.WorkSpeed(clipSeconds, cycleSeconds);

            Assert.That(speed * cycleSeconds / clipSeconds, Is.EqualTo(expectedRepeats).Within(0.001f));
        }

        [Test]
        public void WorkThatTakesNoTimeKeepsNaturalAnimationSpeed()
        {
            Assert.That(HeroAnimator.WorkSpeed(1f, 0f), Is.EqualTo(1f));
        }

        [Test]
        public void PrefabUsesSettingsFromTheDataFile()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Hero/Hero.prefab");
            Hero prefabHero = prefab.GetComponent<Hero>();

            Assert.That(prefabHero.Health.Current, Is.EqualTo(60f));
            Assert.That(prefabHero.Health.Max, Is.EqualTo(100f));
            Assert.That(prefabHero.Inventory.LimitOf(TestDefinitions.Resource("Wood")), Is.EqualTo(10));
        }

        private void AssertRefusedOnce(RefusalReason reason)
        {
            Assert.That(refusals, Has.Count.EqualTo(1));
            Assert.That(refusals[0].Reason, Is.EqualTo(reason));
        }

        /// <summary>A target that is not a Unity object, like a crafting order.</summary>
        private class FakeTarget : IInteractable
        {
            public float Seconds { get; set; } = 1f;
            public int CyclesLeft { get; set; } = 1;
            public int CyclesDone { get; private set; }
            public Refusal Answer { get; set; }
            public Action Worked { get; set; }

            public string DisplayName => "Fake";
            public bool IsAvailable { get; set; } = true;
            public Vector3 Position { get; set; }
            public float InteractionRange => 1.6f;
            public HeroActivity Activity { get; set; } = HeroActivity.Chop;
            public ToolKind RequiredTool { get; set; }

            public Refusal CanWork(Hero worker) => Answer;

            public float GetWorkSeconds(Hero worker) => Seconds;

            public bool Work(Hero worker)
            {
                CyclesDone++;
                CyclesLeft--;
                Worked?.Invoke();
                return CyclesLeft > 0;
            }

            public IInteractable FindNext(Hero worker) => null;
        }
    }
}

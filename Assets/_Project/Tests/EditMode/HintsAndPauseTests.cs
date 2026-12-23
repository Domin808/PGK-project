using System;
using System.Collections.Generic;
using NUnit.Framework;
using PGK.UI;
using UnityEngine;

namespace PGK.Tests
{
    /// <summary>The words of the hint next to the pointer and the order in which Esc leaves the pause menu.</summary>
    public class HintsAndPauseTests
    {
        [TearDown]
        public void TearDown() => TestDefinitions.DestroyAll();

        [TestCase(HeroActivity.Chop, "PPM: ścinaj")]
        [TestCase(HeroActivity.Mine, "PPM: rozbijaj")]
        [TestCase(HeroActivity.Gather, "PPM: zbieraj")]
        [TestCase(HeroActivity.Fish, "PPM: łów ryby")]
        [TestCase(HeroActivity.Build, "PPM: buduj")]
        [TestCase(HeroActivity.Idle, "PPM: otwórz")]
        public void HintSaysWhatRightButtonDoes(HeroActivity activity, string expected)
        {
            Assert.That(TargetText.ActionFor(new FakeTarget(activity), isHeroSelected: true), Is.EqualTo(expected));
        }

        [Test]
        public void EveryActivityHasItsWords()
        {
            foreach (HeroActivity activity in Enum.GetValues(typeof(HeroActivity)))
                Assert.That(TargetText.ActionFor(new FakeTarget(activity), true), Does.Match("^PPM: .+"), activity.ToString());
        }

        [Test]
        public void ChestIsOpenedAndNotGathered()
        {
            var chest = new GameObject("Chest").AddComponent<SupplyChest>();
            try
            {
                Assert.That(TargetText.ActionFor(chest, isHeroSelected: true), Is.EqualTo("PPM: otwórz"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(chest.gameObject);
            }
        }

        [Test]
        public void HintAboutBuildingFollowsItsState()
        {
            BuildingDefinition shelter = TestDefinitions.Building(
                "Szałas", TestDefinitions.Level("Szałas", 6f), TestDefinitions.Level("Chata", 12f));
            Building building = TestDefinitions.ReadyBuilding(shelter, 1);
            Assert.That(TargetText.ActionFor(building, true), Is.EqualTo("PPM: otwórz"));

            building.Begin(shelter);
            Assert.That(TargetText.ActionFor(building, true), Is.EqualTo("PPM: buduj"));
        }

        [Test]
        public void HintDoesNotPromiseOrdersWithoutSelectedHero()
        {
            string text = TargetText.ActionFor(new FakeTarget(HeroActivity.Chop), isHeroSelected: false);

            Assert.That(text, Is.EqualTo("Zaznacz bohatera, potem PPM: ścinaj"));
        }

        [Test]
        public void MissingToolIsNamed()
        {
            var refusal = new Refusal(RefusalReason.MissingTool, TestDefinitions.ToolKind("Siekiera"));

            Assert.That(TargetText.ProblemFor(refusal), Is.EqualTo("Wymaga: siekiera"));
        }

        [Test]
        public void OtherProblemsUseTheSameWordsAsMessages()
        {
            var refusal = new Refusal(RefusalReason.InventoryFull, TestDefinitions.Resource("Drewno"));

            Assert.That(TargetText.ProblemFor(refusal), Is.EqualTo(RefusalText.For(refusal)));
            Assert.That(TargetText.ProblemFor(Refusal.None), Is.Empty);
        }

        [Test]
        public void EscAnswersQuestionBeforeItResumesGame()
        {
            var done = new List<CancelStep>();
            bool isAsking = true;
            var steps = new CancelSteps();
            steps.Set(CancelStep.Resume, () => Do(CancelStep.Resume, true));
            steps.Set(CancelStep.Question, () => Do(CancelStep.Question, isAsking));

            steps.Cancel();
            isAsking = false;
            steps.Cancel();

            Assert.That(done, Is.EqualTo(new[] { CancelStep.Question, CancelStep.Resume }));

            bool Do(CancelStep step, bool isDone)
            {
                if (isDone)
                    done.Add(step);

                return isDone;
            }
        }

        /// <summary>Something new in the game, known only by what the hero does with it.</summary>
        private class FakeTarget : IInteractable
        {
            public FakeTarget(HeroActivity activity) => Activity = activity;

            public string DisplayName => "Coś nowego";
            public bool IsAvailable => true;
            public Vector3 Position => Vector3.zero;
            public float InteractionRange => 1f;
            public HeroActivity Activity { get; }
            public ToolKind RequiredTool => null;
            public Refusal CanWork(Hero hero) => Refusal.None;
            public float GetWorkSeconds(Hero hero) => 1f;
            public bool Work(Hero hero) => false;
            public IInteractable FindNext(Hero hero) => null;
        }
    }
}

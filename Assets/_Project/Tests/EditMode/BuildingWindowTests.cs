using System.Collections.Generic;
using NUnit.Framework;
using PGK.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace PGK.Tests
{
    /// <summary>The parts of the build bar and of the building window that can be checked without a screen.</summary>
    public class BuildingWindowTests
    {
        private ItemDefinition wood;
        private ItemDefinition stone;
        private ItemDefinition pickaxe;
        private BuildingDefinition workshop;
        private RecipeDefinition pickaxeRecipe;
        private RecipeDefinition axeRecipe;
        private Building building;
        private Hero hero;
        private BuildingVisit visit;

        private Inventory Inventory => hero.Inventory;

        [SetUp]
        public void SetUp()
        {
            ToolKind kind = TestDefinitions.ToolKind("Narzędzie");
            wood = TestDefinitions.Resource("Drewno");
            stone = TestDefinitions.Resource("Kamień");
            pickaxe = TestDefinitions.Tool("Kilof", kind);
            workshop = TestDefinitions.Building(
                "Warsztat", TestDefinitions.Level("Stół", 6f, new ItemAmount(wood, 10)), TestDefinitions.Level("Wiata", 10f));
            pickaxeRecipe = TestDefinitions.Recipe(
                "Pickaxe", pickaxe, workshop, 1, 4f, new ItemAmount(wood, 5), new ItemAmount(stone, 5));
            axeRecipe = TestDefinitions.Recipe("Axe", TestDefinitions.Tool("Siekiera", kind), workshop, 2, 6f);

            building = TestDefinitions.ReadyBuilding(workshop, 1);
            hero = TestDefinitions.Hero();
            visit = new BuildingVisit(building, hero, new[] { pickaxeRecipe, axeRecipe });
        }

        [TearDown]
        public void TearDown() => TestDefinitions.DestroyAll();

        [Test]
        public void EscStopsPlacingThenClosesWindowThenPauses()
        {
            var open = new HashSet<CancelStep> { CancelStep.Window, CancelStep.Placing };
            var done = new List<CancelStep>();
            CancelSteps steps = StepsThatClose(open, done);

            for (int press = 0; press < 5; press++)
                steps.Cancel();

            Assert.That(done, Is.EqualTo(new[]
            {
                CancelStep.Placing, CancelStep.Window, CancelStep.Pause, CancelStep.Resume, CancelStep.Pause
            }));
        }

        [Test]
        public void EscInPausedGameOnlyResumesIt()
        {
            var open = new HashSet<CancelStep> { CancelStep.Resume, CancelStep.Placing, CancelStep.Window };
            var done = new List<CancelStep>();

            StepsThatClose(open, done).Cancel();

            Assert.That(done, Is.EqualTo(new[] { CancelStep.Resume }));
            Assert.That(open, Is.EquivalentTo(new[] { CancelStep.Placing, CancelStep.Window }));
        }

        [Test]
        public void CardWithEverythingReadyCanBeClicked()
        {
            Inventory.Add(wood, 5);
            Inventory.Add(stone, 5);

            AssertCard(ShowRecipe(pickaxeRecipe), canClick: true, reason: string.Empty);
        }

        [Test]
        public void CardSaysWhatIsMissing()
        {
            Inventory.Add(wood, 5);
            Inventory.Add(stone, 3);

            AssertCard(ShowRecipe(pickaxeRecipe), canClick: false, reason: "Brakuje: Kamień 2");
        }

        [Test]
        public void CardSaysThatBuildingNeedsAnUpgrade()
        {
            AssertCard(ShowRecipe(axeRecipe), canClick: false, reason: "Najpierw ulepsz budynek: warsztat");
        }

        [Test]
        public void CardOfOwnedToolSaysSo()
        {
            Inventory.Add(pickaxe, 1);

            AssertCard(ShowRecipe(pickaxeRecipe), canClick: false, reason: "Już to masz: Kilof");
        }

        [Test]
        public void NothingCanBeCraftedDuringConstruction()
        {
            Inventory.Add(wood, 5);
            Inventory.Add(stone, 5);
            building.Begin(workshop);

            Assert.That(visit.IsUnderConstruction, Is.True);
            AssertCard(ShowRecipe(pickaxeRecipe), canClick: false, reason: "To jeszcze nie jest gotowe do użycia");
        }

        [Test]
        public void BusyCardBlocksButtonAndForgetsOldReason()
        {
            ActionCard card = ShowRecipe(pickaxeRecipe);

            card.ShowBusy("Wytwarzanie");

            AssertCard(card, canClick: false, reason: string.Empty);
            Assert.That(card.Q<ValueBar>().Title, Is.EqualTo("Wytwarzanie"));
        }

        [Test]
        public void CraftingIsNotLeaving()
        {
            Assert.That(visit.CraftedRecipe, Is.Null, "before the order");
            Assert.That(visit.HasHeroLeft, Is.False, "standing at the building");

            StartPickaxe();

            Assert.That(visit.CraftedRecipe, Is.EqualTo(pickaxeRecipe));
            Assert.That(visit.HasHeroLeft, Is.False, "crafting");
        }

        [Test]
        public void WorkElsewhereIsLeaving()
        {
            StartPickaxe();
            Building other = TestDefinitions.ReadyBuilding(workshop, 1);

            hero.InteractWith(new CraftingOrder(pickaxeRecipe, other));

            Assert.That(visit.CraftedRecipe, Is.Null, "the same recipe, but in another building");
            Assert.That(visit.HasHeroLeft, Is.True);
        }

        [Test]
        public void WalkToThePlaceOnTheGroundIsLeaving()
        {
            SetActivity(HeroActivity.Walk);

            Assert.That(hero.Target, Is.Null);
            Assert.That(visit.HasHeroLeft, Is.True);
        }

        [Test]
        public void RefusedOrderDoesNotInterruptCrafting()
        {
            StartPickaxe();

            visit.Craft(axeRecipe);

            Assert.That(visit.CraftedRecipe, Is.EqualTo(pickaxeRecipe));
        }

        [Test]
        public void CraftProgressGoesFromZeroToOne()
        {
            Assert.That(visit.CraftProgress(100f), Is.Zero, "no order");

            StartPickaxe();
            visit.NoteWorkStarted(now: 10f);

            Assert.That(visit.CraftProgress(10f), Is.Zero);
            Assert.That(visit.CraftProgress(11f), Is.EqualTo(0.25f).Within(0.001f));
            Assert.That(visit.CraftProgress(20f), Is.EqualTo(1f));

            SetActivity(HeroActivity.Walk);
            Assert.That(visit.CraftProgress(11f), Is.Zero, "still on the way");
        }

        [Test]
        public void BuildButtonWithoutEnoughWoodIsDimmedButWorks()
        {
            var button = new BuildButton(workshop, new CursorTooltip());

            Inventory.Add(wood, 9);
            button.ShowOwned(Inventory);
            Assert.That(button.ClassListContains("build-button--missing"), Is.True, "9 of 10");
            Assert.That(button.enabledSelf, Is.True);

            Inventory.Add(wood, 1);
            button.ShowOwned(Inventory);
            Assert.That(button.ClassListContains("build-button--missing"), Is.False, "10 of 10");
        }

        [Test]
        public void HintIsHiddenOnlyByWhoeverShowsIt()
        {
            var hint = new CursorTooltip();
            object first = new();
            object second = new();

            hint.Show(first, Vector2.zero, "first", null);
            hint.Show(second, Vector2.zero, "second", null, "problem");
            hint.Hide(first);
            Assert.That(hint.Hidden, Is.False);
            Assert.That(hint.Title, Is.EqualTo("second"));

            hint.Hide(second);
            Assert.That(hint.Hidden, Is.True);
        }

        [TestCase(0.53f, 1f, "53%")]
        [TestCase(0.9f, 6f, "15%")]
        [TestCase(0.999f, 1f, "99%")]
        [TestCase(1f, 1f, "100%")]
        [TestCase(-5f, 100f, "0%")]
        public void PercentIsExactAndFullOnlyAtTheEnd(float value, float maxValue, string expected)
        {
            var bar = new ValueBar { ShowPercent = true, MaxValue = maxValue, Value = value };

            Assert.That(NumberOf(bar), Is.EqualTo(expected));
        }

        [TestCase(-5f, "0/100")]
        [TestCase(0f, "0/100")]
        [TestCase(0.2f, "1/100")]
        [TestCase(100f, "100/100")]
        public void ValueNeverReadsBelowZero(float value, string expected)
        {
            var bar = new ValueBar { MaxValue = 100f, Value = value };

            Assert.That(NumberOf(bar), Is.EqualTo(expected));
        }

        /// <summary>
        /// Steps in the order in which screens may happen to add them. Each does its work only when it is among the open ones.
        /// </summary>
        private static CancelSteps StepsThatClose(HashSet<CancelStep> open, List<CancelStep> done)
        {
            var steps = new CancelSteps();
            foreach (CancelStep step in new[] { CancelStep.Window, CancelStep.Resume, CancelStep.Placing })
                steps.Set(step, () => Do(step, open.Remove(step)));

            steps.Set(CancelStep.Pause, () => Do(CancelStep.Pause, open.Add(CancelStep.Resume)));
            return steps;

            bool Do(CancelStep step, bool isDone)
            {
                if (isDone)
                    done.Add(step);

                return isDone;
            }
        }

        private void StartPickaxe()
        {
            Inventory.Add(wood, 5);
            Inventory.Add(stone, 5);
            visit.Craft(pickaxeRecipe);
        }

        // Without a NavMesh the hero cannot really walk.
        private void SetActivity(HeroActivity activity) => TestDefinitions.Set(hero, "<Activity>k__BackingField", activity);

        private ActionCard ShowRecipe(RecipeDefinition recipe)
        {
            var card = new ActionCard(null, recipe.DisplayName, recipe.Description, recipe.CraftSeconds, recipe.Cost, "Wytwórz");
            card.Show(visit.CheckCraft(recipe), Inventory);
            return card;
        }

        private static void AssertCard(ActionCard card, bool canClick, string reason)
        {
            Assert.That(card.Q<GameButton>().enabledSelf, Is.EqualTo(canClick), "button");
            Assert.That(card.Q<Label>(className: "action-card__reason-text").text, Is.EqualTo(reason));
        }

        private static string NumberOf(ValueBar bar) => bar.Q<Label>(className: "pgk-bar__number").text;
    }
}

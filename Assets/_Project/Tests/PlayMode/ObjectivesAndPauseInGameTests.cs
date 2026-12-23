using System.Collections;
using System.Linq;
using NUnit.Framework;
using PGK.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;

namespace PGK.Tests
{
    /// <summary>What a new player sees on the real island: the objective, the hint next to the pointer, the controls and the pause menu.</summary>
    public class ObjectivesAndPauseInGameTests
    {
        // Longer than the ✓ of a completed objective stays, and than a question blocks its answer. Counted in real time.
        private const float CompletedVisibleSeconds = 2.7f;
        private const float QuestionLockSeconds = 0.7f;

        private IslandGame game;
        private Hero hero;
        private GameUI ui;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            game = new IslandGame();
            yield return game.Load();
            UseNewParts();
        }

        [UnityTearDown]
        public IEnumerator TearDown() => game.Unload();

        [UnityTest]
        public IEnumerator PanelLeadsFromOneObjectiveToTheNext()
        {
            AssertObjective("Cel 1 z 8", "Otwórz skrzynię na plaży", null);

            hero.InteractWith(game.Chest);
            yield return SmallWorld.Until(() => game.Chest.IsOpened, 10f, "open chest");
            yield return Frames(3);
            Assert.That(ObjectivePanel.ClassListContains("objective--done"), Is.True, "✓");
            Assert.That(ObjectivePanel.Title, Is.EqualTo("Cel 1 z 8"));

            yield return new WaitForSecondsRealtime(CompletedVisibleSeconds);
            AssertObjective("Cel 2 z 8", "Zbierz 10 drewna", "0/10");
            Assert.That(ObjectivePanel.ClassListContains("objective--done"), Is.False);
            game.Give("Wood", 4);
            yield return Frames(3);
            AssertObjective("Cel 2 z 8", "Zbierz 10 drewna", "4/10");
        }

        [UnityTest]
        public IEnumerator ObjectivesDoneQuicklyAreConfirmedOneByOne()
        {
            foreach (ItemAmount content in game.Chest.Contents)
            {
                game.Give(content.Item.name, content.Amount);
            }

            game.Give("Wood", 10);
            Assert.That(game.Session.Objectives.CompletedCount, Is.EqualTo(2));
            yield return Frames(3);
            Assert.That(ObjectivePanel.Title, Is.EqualTo("Cel 1 z 8"));
            yield return new WaitForSecondsRealtime(CompletedVisibleSeconds);
            Assert.That(ObjectivePanel.Title, Is.EqualTo("Cel 2 z 8"));
            Assert.That(ObjectivePanel.ClassListContains("objective--done"), Is.True, "✓ of the second one");
            yield return new WaitForSecondsRealtime(CompletedVisibleSeconds);
            AssertObjective("Cel 3 z 8", "Postaw podstawowy warsztat", null);
        }

        [UnityTest]
        public IEnumerator LastObjectivesShowTheLevelAndThenTheEnd()
        {
            // Everything before the last objective, done by the shortest way.
            game.Give("SatchelPack");
            game.Give("Axe");
            game.Give("Wood", 10);
            Building workshop = AddBuilding("Workshop");
            game.Give("Stone", 5);
            game.Give("Pickaxe");
            Building shelter = AddBuilding("Shelter");
            game.Give("SturdyRod");
            Assert.That(game.Session.Objectives.CompletedCount, Is.EqualTo(7), "before the last one");

            // Opened anew, the interface does not wait for seven signs of completed objectives.
            ui.gameObject.SetActive(false);
            ui.gameObject.SetActive(true);
            yield return Frames(3);
            AssertObjective("Cel 8 z 8", "Ulepsz szałas do drewnianej chaty", "1/2");
            Assert.That(ObjectivePanel.Q<ValueBar>("progress").Title, Is.EqualTo("Poziom"));

            game.Give("Wood", 25);
            game.Give("Stone", 5);
            shelter.TryStartUpgrade(hero);
            Finish(shelter);
            Assert.That(game.Session.Objectives.Current, Is.Null);
            yield return new WaitForSecondsRealtime(CompletedVisibleSeconds);
            Assert.That(Goal, Is.EqualTo("Wszystkie cele wykonane. Rozbudowuj osadę dalej"));
            Object.Destroy(workshop.gameObject);
            Object.Destroy(shelter.gameObject);
        }

        [UnityTest]
        public IEnumerator HintNamesTheObjectAndWhatIsMissing()
        {
            yield return PointAt(game.Chest.Position + Vector3.up * 0.4f);
            AssertHint(game.Chest.DisplayName, "Zaznacz bohatera, potem PPM: otwórz", string.Empty);

            hero.SetSelected(true);
            yield return Frames(2);
            AssertHint(game.Chest.DisplayName, "PPM: otwórz", string.Empty);

            yield return HintAt("TreeSpring", "Drzewo", "PPM: ścinaj", "Wymaga: siekiera");
            yield return HintAt("RockDeposit", "Skała", "PPM: rozbijaj", "Wymaga: kilof");
            yield return HintAt("FishingSpot", "Łowisko", "PPM: łów ryby", "Wymaga: wędka");
            yield return HintAt("LooseStones", "Kamienie", "PPM: zbieraj", string.Empty);

            game.Give("Axe");
            yield return HintAt("TreeSpring", "Drzewo", "PPM: ścinaj", string.Empty);
        }

        [UnityTest]
        public IEnumerator HintOfABuildingFollowsItsState()
        {
            hero.SetSelected(true);
            Building workshop = AddBuilding("Workshop", isFinished: false);
            yield return PointAt(workshop.Position + Vector3.up * 0.3f);
            AssertHint(workshop.DisplayName, "PPM: buduj", string.Empty);

            Finish(workshop);
            yield return Frames(3);
            AssertHint(workshop.DisplayName, "PPM: otwórz", string.Empty);
            Object.Destroy(workshop.gameObject);
        }

        [UnityTest]
        public IEnumerator HintDisappearsWhilePlacingAndOverTheInterface()
        {
            Vector3 chest = game.Chest.Position + Vector3.up * 0.4f;
            yield return PointAt(chest);
            Assert.That(IsTargetHintShown, Is.True, "over the chest");

            game.Session.Placer.Begin(SmallWorld.Data<BuildingDefinition>("Buildings/Workshop"));
            yield return Frames(3);
            Assert.That(IsTargetHintShown, Is.False, "while placing");

            yield return game.Mouse.Tap(Key.Escape);
            yield return Frames(3);
            Assert.That(IsTargetHintShown, Is.True, "after placing");

            game.Mouse.MovePointer(SmallWorld.OnScreen(ObjectivePanel));
            yield return Frames(3);
            Assert.That(IsTargetHintShown, Is.False, "over a panel");

            yield return PointAt(chest);
            game.Session.SetPaused(true);
            yield return Frames(3);
            Assert.That(IsTargetHintShown, Is.False, "in a paused game");
        }

        [UnityTest]
        public IEnumerator ListOfControlsHidesWithHAndPointsOutTheFirstStep()
        {
            VisualElement controls = ui.HintArea.Q("control-hints");
            VisualElement firstStep = controls.Q("select-hero");
            Assert.That(firstStep.ClassListContains("control-hints__line--highlighted"), Is.True, "before the first selection");
            Assert.That(controls.Query<Label>().ToList().Select(label => label.text), Is.SupersetOf(new[]
            {
                "LPM bohater: zaznacz", "PPM: idź lub pracuj", "WASD: kamera", "Kółko: zoom", "Spacja: do bohatera"
            }));

            yield return game.Click(MouseButton.Left, hero.transform.position + Vector3.up);
            Assert.That(firstStep.ClassListContains("control-hints__line--highlighted"), Is.False, "after it");

            yield return game.Mouse.Tap(Key.H);
            yield return Frames(3);
            Assert.That(IsVisible(controls.Q(className: "control-hints__list")), Is.False, "hidden");
            yield return game.Mouse.Tap(Key.H);
            yield return Frames(3);
            Assert.That(IsVisible(controls.Q(className: "control-hints__list")), Is.True, "shown again");
        }

        [UnityTest]
        public IEnumerator PauseMenuStopsTheGameAndResumesIt()
        {
            hero.SetSelected(true);
            Assert.That(IsVisible(Menu), Is.False);
            yield return game.Mouse.Tap(Key.Escape);
            yield return Frames(2);
            Assert.That(game.Session.IsPaused, Is.True);
            Assert.That(IsVisible(Menu), Is.True);

            Vector3 before = hero.transform.position;
            yield return game.Click(MouseButton.Right, game.Chest.Position + Vector3.up * 0.4f);
            yield return game.Click(MouseButton.Left, before + new Vector3(-4f, 0f, 3f));
            Assert.That(hero.Target, Is.Null, "clicks stay in the menu");
            Assert.That(hero.IsSelected, Is.True);

            yield return ClickButton("resume");
            Assert.That(game.Session.IsPaused, Is.False);
            Assert.That(IsVisible(Menu), Is.False);
            Assert.That(hero.Activity, Is.EqualTo(HeroActivity.Idle), "the click on the button is not an order");
            Assert.That(game.Refusals, Is.Empty);
        }

        [UnityTest]
        public IEnumerator EscAnswersNoToAQuestionAndTheNextOneResumes([Values("restart", "quit")] string button)
        {
            game.Session.SetPaused(true);
            yield return Frames(3);
            yield return ClickButton(button);
            AssertQuestion(isAsked: true);
            Assert.That(Menu.Q<GameButton>("confirm").enabledSelf, Is.False, "a double click must not confirm");

            yield return game.Mouse.Tap(Key.Escape);
            yield return Frames(2);
            AssertQuestion(isAsked: false);
            Assert.That(game.Session.IsPaused, Is.True, "still in the menu");

            yield return ClickButton(button);
            yield return ClickButton("back");
            AssertQuestion(isAsked: false);

            yield return game.Mouse.Tap(Key.Escape);
            Assert.That(game.Session.IsPaused, Is.False);
        }

        [UnityTest]
        public IEnumerator RestartFromTheMenuStartsANewGameOnlyAfterTheAnswer()
        {
            game.Give("Wood", 7);
            game.Session.SetPaused(true);
            yield return Frames(3);
            yield return ClickButton("restart");
            Assert.That(game.Count("Wood"), Is.EqualTo(7), "nothing is lost before the answer");
            yield return new WaitForSecondsRealtime(QuestionLockSeconds);

            GameSession old = game.Session;
            yield return ClickButton("confirm");
            yield return SmallWorld.Until(() => old == null, 5f, "the old game is gone");
            yield return game.FindParts();
            UseNewParts();

            Assert.That(game.Session.IsPaused, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(IsVisible(Menu), Is.False);
            Assert.That(hero.Inventory.Items, Is.Empty);
            AssertObjective("Cel 1 z 8", "Otwórz skrzynię na plaży", null);
        }

        private GamePanel ObjectivePanel => ui.ObjectiveArea.Q<GamePanel>("objective-panel");
        private string Goal => ObjectivePanel.Q<Label>("goal").text;
        private VisualElement Menu => ui.OverlayArea.Q("pause-menu");
        private bool IsTargetHintShown => !ui.Tooltip.Hidden && ui.Tooltip.IsShownBy(ui.GetComponent<TargetHint>());

        private void UseNewParts()
        {
            hero = game.Hero;
            ui = game.Interface;
        }

        private void AssertObjective(string title, string goal, string progress)
        {
            var bar = ObjectivePanel.Q<ValueBar>("progress");
            Assert.That(ObjectivePanel.Title, Is.EqualTo(title));
            Assert.That(Goal, Is.EqualTo(goal));
            Assert.That(IsVisible(bar), Is.EqualTo(progress != null), "progress");
            if (progress != null)
            {
                Assert.That(bar.Q<Label>(className: "pgk-bar__number").text, Is.EqualTo(progress));
            }
        }

        private void AssertHint(string title, string body, string problem)
        {
            Assert.That(IsTargetHintShown, Is.True, title);
            Assert.That(ui.Tooltip.Title, Is.EqualTo(title));
            Assert.That(ui.Tooltip.Body, Is.EqualTo(body));
            Assert.That(ui.Tooltip.Problem ?? string.Empty, Is.EqualTo(problem));
        }

        private void AssertQuestion(bool isAsked)
        {
            Assert.That(IsVisible(Menu.Q("question")), Is.EqualTo(isAsked), "question");
            Assert.That(IsVisible(Menu.Q("actions")), Is.EqualTo(!isAsked), "buttons of the menu");
        }

        /// <summary>Points at the nearest place of this kind, with the camera right above it.</summary>
        private IEnumerator HintAt(string kind, string title, string body, string problem)
        {
            ResourceNode node = ResourceNode.All.Where(place => place.Definition.name == kind)
                .OrderBy(place => (place.Position - hero.transform.position).sqrMagnitude).First();
            game.Session.CameraRig.SetFocus(node.transform);
            yield return null;
            yield return PointAt(node.GetComponent<BoxCollider>().bounds.center);
            AssertHint(title, body, problem);
        }

        private IEnumerator PointAt(Vector3 place)
        {
            game.Mouse.MovePointer(game.View.WorldToScreenPoint(place));
            yield return Frames(4);
        }

        private IEnumerator ClickButton(string name)
        {
            yield return game.Click(MouseButton.Left, Menu.Q<GameButton>(name));
            yield return Frames(2);
        }

        private Building AddBuilding(string name, bool isFinished = true)
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Building/Building.prefab");
            Vector3 side = name == "Workshop" ? new Vector3(-3f, 0f, 6f) : new Vector3(-9f, 0f, 6f);
            Assert.That(IslandGame.TryGetGround(hero.transform.position + side, out Vector3 ground), Is.True);
            var building = Object.Instantiate(prefab, ground, Quaternion.identity).GetComponent<Building>();
            building.Begin(SmallWorld.Data<BuildingDefinition>("Buildings/" + name));
            game.Session.Buildings.Register(building);
            if (isFinished)
            {
                Finish(building);
            }

            return building;
        }

        private void Finish(Building building)
        {
            while (building.State == BuildingState.UnderConstruction)
            {
                building.Work(hero);
            }
        }

        private static bool IsVisible(VisualElement element) => element.resolvedStyle.display == DisplayStyle.Flex;

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return null;
            }
        }
    }
}

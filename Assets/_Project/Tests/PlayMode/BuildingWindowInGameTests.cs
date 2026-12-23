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
    /// <summary>Builds, upgrades and crafts with the buttons of the interface, the way a player does.</summary>
    public class BuildingWindowInGameTests
    {
        // Behind the hero, where neither the bar nor the window covers it.
        private static readonly Vector3 Place = new(5f, 0f, 5f);
        private static readonly Vector3 Water = new(0f, -0.5f, -14f);

        private SmallWorld world;
        private Hero hero;
        private GameUI ui;

        private GamePanel Window => ui.WindowArea.Q<GamePanel>("building-window");

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            world = new SmallWorld(withInterface: true);
            hero = world.Hero;
            ui = world.Interface;
            Time.captureDeltaTime = 0.02f;
            hero.SetSelected(true);
            yield return Layout();
        }

        [TearDown]
        public void TearDown() => world.Dispose();

        [UnityTest]
        public IEnumerator BarShowsBothBuildingsWithTheirCost()
        {
            Assert.That(ui.BuildArea.Query<BuildButton>().ToList().Select(button => button.Building.name),
                Is.EqualTo(new[] { "Workshop", "Shelter" }));
            Assert.That(TextsOf(BarButton("Workshop")), Is.EqualTo(new[] { "Podstawowy warsztat", "0/10" }));
            Assert.That(TextsOf(BarButton("Shelter")), Is.EqualTo(new[] { "Szałas", "0/8", "0/6" }));

            world.Give("Wood", 9);
            Assert.That(TextsOf(BarButton("Workshop")), Has.Member("9/10"));
            yield return PointAt(Place);
            world.Mouse.MovePointer(SmallWorld.OnScreen(BarButton("Workshop")));
            yield return Layout();
            Assert.That(ui.Tooltip.Problem, Is.EqualTo("Brakuje: Drewno 1"));

            yield return world.Click(MouseButton.Left, BarButton("Workshop"));
            Assert.That(world.Session.Placer.Current.name, Is.EqualTo("Workshop"), "works also without the wood");
            Assert.That(BarButton("Workshop").IsActive, Is.True);
        }

        [UnityTest]
        public IEnumerator HintNextToThePointerSaysWhatIsWrongWithThePlace()
        {
            world.Give("Wood", 10);
            yield return world.Click(MouseButton.Right, BarButton("Workshop"));
            Assert.That(ui.Tooltip.IsShownBy(ui.GetComponent<PlacementHint>()), Is.False, "over the interface");

            yield return PointAt(Place);
            AssertHint("PPM: postaw, Esc: anuluj", string.Empty);

            yield return PointAt(Water);
            AssertHint("Esc: anuluj", "Tu nie da się budować: za stromo albo za blisko wody");

            yield return PointAt(Vector3.zero);
            AssertHint("Esc: anuluj", "To miejsce jest zajęte");

            hero.SetSelected(false);
            yield return PointAt(Place);
            AssertHint("Esc: anuluj", "Najpierw zaznacz bohatera lewym przyciskiem");

            yield return world.Mouse.Tap(Key.Escape);
            yield return Layout();
            Assert.That(world.Session.Placer.IsPlacing, Is.False);
            Assert.That(ui.Tooltip.Hidden, Is.True);
            Assert.That(world.Count("Wood"), Is.EqualTo(10));
        }

        [UnityTest]
        public IEnumerator WorkshopIsPlacedOpenedAndUsedOnlyWithTheMouse()
        {
            world.Give("SatchelPack");
            world.Give("Wood", 40);
            world.Give("Stone", 21);

            yield return world.Click(MouseButton.Left, BarButton("Workshop"));
            yield return world.Click(MouseButton.Right, Place);
            Building workshop = world.Session.Buildings.All.Single();
            yield return SmallWorld.Until(() => workshop.Level == 1, 10f, "workshop");
            Assert.That(IsVisible(Window), Is.False, "opens only on demand");

            yield return Open(workshop);
            Assert.That(Window.Title, Is.EqualTo("Podstawowy warsztat"));
            Assert.That(Window.Q("recipe-place").Children().Select(card => card.name),
                Is.EqualTo(new[] { "PickaxeRecipe", "SturdyRodRecipe", "SturdyAxeRecipe" }));
            AssertCard("PickaxeRecipe", canClick: true, string.Empty);
            AssertCard("SturdyRodRecipe", canClick: false, "Brakuje: Włókno 6");
            AssertCard("SturdyAxeRecipe", canClick: false, "Najpierw ulepsz budynek: warsztat");

            // The disabled button does nothing.
            yield return world.Click(MouseButton.Left, ButtonOf(Card("SturdyRodRecipe")));
            Assert.That(hero.Target, Is.Null);

            yield return world.Click(MouseButton.Left, ButtonOf(Card("PickaxeRecipe")));
            Assert.That(hero.Activity, Is.EqualTo(HeroActivity.Build));
            Assert.That(IsVisible(Window), Is.True, "crafting does not close the window");
            yield return SmallWorld.Until(() => world.Count("Pickaxe") == 1, 5f, "pickaxe");
            AssertCard("PickaxeRecipe", canClick: false, "Już to masz: Kilof");

            yield return world.Click(MouseButton.Right, ButtonOf(UpgradeCard()));
            Assert.That(workshop.State, Is.EqualTo(BuildingState.UnderConstruction));
            Assert.That(world.Count("Wood"), Is.EqualTo(40 - 10 - 5 - 20), "wood");
            Assert.That(world.Count("Stone"), Is.EqualTo(21 - 5 - 15), "stone");
            Assert.That(ButtonOf(UpgradeCard()).enabledSelf, Is.False, "during the upgrade");
            AssertCard("SturdyAxeRecipe", canClick: false, "To jeszcze nie jest gotowe do użycia");
            yield return SmallWorld.Until(() => workshop.Level == 2, 12f, "better workshop");
            yield return Layout();

            Assert.That(IsVisible(Window), Is.True);
            Assert.That(Window.Title, Is.EqualTo("Ulepszony warsztat"));
            Assert.That(IsVisible(Window.Q("highest-level")), Is.True);
            Assert.That(Window.Q("upgrade-place").childCount, Is.Zero);
            AssertCard("SturdyAxeRecipe", canClick: false, "Brakuje: Drewno 1, Kamień 7");
            Assert.That(world.Refusals, Is.Empty);
        }

        [UnityTest]
        public IEnumerator ShelterShowsOnlyTheUpgrade()
        {
            Building shelter = AddReady("Shelter");
            yield return Open(shelter);

            Assert.That(Window.Title, Is.EqualTo("Szałas"));
            Assert.That(IsVisible(Window.Q("recipe-section")), Is.False);
            Assert.That(IsVisible(Window.Q("highest-level")), Is.False);
            Assert.That(ButtonOf(UpgradeCard()).enabledSelf, Is.False);
            Assert.That(ReasonOf(UpgradeCard()), Is.EqualTo("Brakuje: Drewno 25, Kamień 10"));

            world.Give("SatchelPack");
            world.Give("Wood", 25);
            world.Give("Stone", 10);
            Assert.That(ButtonOf(UpgradeCard()).enabledSelf, Is.True, "refreshed while open");
            Assert.That(ReasonOf(UpgradeCard()), Is.Empty);
        }

        [UnityTest]
        public IEnumerator EscCancelsPlacingThenClosesTheWindowThenPauses()
        {
            yield return Open(AddReady("Shelter"));
            world.Session.Placer.Begin(SmallWorld.Data<BuildingDefinition>("Buildings/Workshop"));

            yield return world.Mouse.Tap(Key.Escape);
            Assert.That((world.Session.Placer.IsPlacing, IsVisible(Window), world.Session.IsPaused), Is.EqualTo((false, true, false)), "first");
            yield return world.Mouse.Tap(Key.Escape);
            Assert.That((world.Session.Placer.IsPlacing, IsVisible(Window), world.Session.IsPaused), Is.EqualTo((false, false, false)), "second");
            yield return world.Mouse.Tap(Key.Escape);
            Assert.That(world.Session.IsPaused, Is.True, "third");
            yield return world.Mouse.Tap(Key.Escape);
            Assert.That(world.Session.IsPaused, Is.False, "fourth");
        }

        [UnityTest]
        public IEnumerator WindowClosesWithItsButtonAndWhenTheHeroLeaves()
        {
            Building shelter = AddReady("Shelter");
            yield return Open(shelter);
            yield return world.Click(MouseButton.Left, Window.Query<GameButton>(className: "pgk-button--square").First());
            Assert.That(IsVisible(Window), Is.False, "closed with the button");

            yield return Open(shelter);
            yield return world.Click(MouseButton.Right, new Vector3(0f, 0f, 2f));
            Assert.That(hero.Activity, Is.EqualTo(HeroActivity.Walk));
            Assert.That(IsVisible(Window), Is.False, "closed when the hero leaves");
        }

        private IEnumerator Open(Building building)
        {
            yield return world.Click(MouseButton.Right, building.Position + Vector3.up);
            yield return SmallWorld.Until(() => IsVisible(Window), 5f, "open window");
            yield return Layout();
        }

        private Building AddReady(string name)
        {
            Building building = world.AddBuilding(name, 0, Place, BuildingState.UnderConstruction);
            world.Session.Buildings.Register(building);
            while (building.Work(hero))
            {
                // Every call is one hit of the hammer.
            }

            return building;
        }

        private IEnumerator PointAt(Vector3 place)
        {
            world.Mouse.MovePointer(world.View.WorldToScreenPoint(place));
            yield return Layout();
        }

        private void AssertHint(string body, string problem)
        {
            Assert.That(ui.Tooltip.Hidden, Is.False);
            Assert.That(ui.Tooltip.Title, Is.EqualTo("Podstawowy warsztat"));
            Assert.That(ui.Tooltip.Body, Is.EqualTo(body));
            Assert.That(ui.Tooltip.Problem, Is.EqualTo(problem));
        }

        private void AssertCard(string recipe, bool canClick, string reason)
        {
            Assert.That(ButtonOf(Card(recipe)).enabledSelf, Is.EqualTo(canClick), $"button of {recipe}");
            Assert.That(ReasonOf(Card(recipe)), Is.EqualTo(reason));
        }

        private BuildButton BarButton(string building) => ui.BuildArea.Q<BuildButton>(building);
        private ActionCard Card(string recipe) => Window.Q("recipe-place").Q<ActionCard>(recipe);
        private ActionCard UpgradeCard() => Window.Q("upgrade-place").Q<ActionCard>();

        private static GameButton ButtonOf(ActionCard card) => card.Q<GameButton>();
        private static string ReasonOf(ActionCard card) => card.Q<Label>(className: "action-card__reason-text").text;
        private static bool IsVisible(VisualElement element) => element.resolvedStyle.display == DisplayStyle.Flex;

        private static string[] TextsOf(VisualElement element) => element.Query<Label>().ToList()
            .Where(label => label.resolvedStyle.display == DisplayStyle.Flex && !string.IsNullOrEmpty(label.text))
            .Select(label => label.text).ToArray();

        private static IEnumerator Layout()
        {
            yield return null;
            yield return null;
            yield return null;
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PGK.UI;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;

namespace PGK.Tests
{
    /// <summary>Checks that the interface shows the state of a running game and passes clicks to the right place.</summary>
    public class HudInGameTests
    {
        private SmallWorld world;
        private Hero hero;
        private GameUI ui;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            world = new SmallWorld(withInterface: true);
            hero = world.Hero;
            ui = world.Interface;
            yield return Layout();
        }

        [TearDown]
        public void TearDown() => world.Dispose();

        [UnityTest]
        public IEnumerator BothBarsShowTheHealthRightAfterEveryChange()
        {
            AssertHealth(60f);
            hero.Health.Heal(15f);
            AssertHealth(75f);
            hero.Health.Heal(1000f);
            AssertHealth(100f);
            hero.Health.Damage(0.5f);
            AssertHealth(99.5f);
            hero.Health.Damage(1000f);
            AssertHealth(0f);
            yield return null;
        }

        [UnityTest]
        public IEnumerator EveryResourceHasItsCounterWithTheLimit()
        {
            List<ItemDefinition> resources = world.Session.Catalog.Items.Where(item => !item.Unique).ToList();
            Assert.That(resources, Is.Not.Empty);
            foreach (ItemDefinition item in resources)
            {
                Assert.That(CountText(item), Is.EqualTo("0/10"), item.name);
            }

            world.Give("Wood", 10);
            world.Give("SatchelPack");
            world.Give("Stone", 12);
            foreach (ItemDefinition item in resources)
            {
                Assert.That(CountText(item), Is.EqualTo($"{hero.Inventory.CountOf(item)}/50"), item.name);
            }

            hero.Inventory.TrySpend(new[] { new ItemAmount(SmallWorld.Item("Wood"), 10) });
            Assert.That(CountText(SmallWorld.Item("Wood")), Is.EqualTo("0/50"));
            yield return null;
        }

        [UnityTest]
        public IEnumerator OnlyTheToolInUseIsMarked()
        {
            Assert.That(ToolTiles(), Is.Empty);
            foreach (string item in new[] { "SatchelPack", "Axe", "OldRod", "Pickaxe", "SturdyRod", "SturdyAxe" })
            {
                world.Give(item);
            }

            yield return Layout();
            Assert.That(ToolTiles().Select(tile => tile.name),
                Is.EqualTo(new[] { "SatchelPack", "Axe", "OldRod", "Pickaxe", "SturdyRod", "SturdyAxe" }));
            Assert.That(ToolTiles().Where(tile => tile.IsActive), Is.Empty);

            hero.InteractWith(world.AddNode("TreeSpring", new Vector3(1.5f, 0f, 0f)));
            Assert.That(ToolTiles().Single(tile => tile.IsActive).name, Is.EqualTo("SturdyAxe"));
            hero.Stop();
            Assert.That(ToolTiles().Where(tile => tile.IsActive), Is.Empty);
        }

        [UnityTest]
        public IEnumerator ClickingFoodEatsItAndIsNotAnOrder([Values(MouseButton.Left, MouseButton.Right)] MouseButton button)
        {
            world.Give("Fish", 4);
            hero.SetSelected(true);
            ItemTile fish = Tile(SmallWorld.Item("Fish"));

            yield return world.Click(button, fish);
            yield return Layout();
            Assert.That(hero.Health.Current, Is.EqualTo(75f));
            Assert.That(world.Count("Fish"), Is.EqualTo(3));

            yield return world.Click(button, fish);
            yield return world.Click(button, fish);
            yield return world.Click(button, fish);
            yield return Layout();
            Assert.That(hero.Health.Current, Is.EqualTo(100f));
            Assert.That(world.Count("Fish"), Is.EqualTo(1), "no fish is wasted at full health");
            Assert.That(world.Refusals.Single().Reason, Is.EqualTo(RefusalReason.NothingToHeal));
            Assert.That(hero.IsSelected, Is.True, "still selected");
            Assert.That(hero.Activity, Is.EqualTo(HeroActivity.Idle), "sent nowhere");
        }

        [UnityTest]
        public IEnumerator ClickingFoodWithoutAnyExplainsWhatIsMissing()
        {
            yield return world.Click(MouseButton.Left, Tile(SmallWorld.Item("Fish")));
            yield return Layout();

            Assert.That(world.Refusals.Single().Reason, Is.EqualTo(RefusalReason.MissingItems));
            Assert.That(Messages(), Is.EqualTo(new[] { "Brakuje: Ryba 1" }));
            Assert.That(hero.Health.Current, Is.EqualTo(60f));
        }

        [UnityTest]
        public IEnumerator InterfaceCatchesClicksOnlyWhereItIsVisible()
        {
            Func<bool> isPointerOver = world.Session.Input.PointerOverUi;
            Assert.That(isPointerOver, Is.Not.Null);

            foreach (VisualElement element in new[] { ui.StatusArea.Q<ValueBar>("health"), (VisualElement)Tile(SmallWorld.Item("Wood")), ui.HintArea.Q("control-hints") })
            {
                world.Mouse.MovePointer(SmallWorld.OnScreen(element));
                yield return null;
                Assert.That(isPointerOver(), Is.True, element.name);
            }

            foreach (Vector2 empty in new[] { new Vector2(0.5f, 0.5f), new Vector2(0.95f, 0.05f), new Vector2(0.05f, 0.4f), new Vector2(0.5f, 0.95f) })
            {
                world.Mouse.MovePointer(new Vector2(Screen.width * empty.x, Screen.height * empty.y));
                yield return null;
                Assert.That(isPointerOver(), Is.False, $"empty place {empty}");
            }

            // The bar above the head must not get in the way of selecting the hero.
            VisualElement overHero = ui.WorldArea.Q<ValueBar>("hero-health");
            world.Mouse.MovePointer(SmallWorld.OnScreen(overHero));
            yield return null;
            Assert.That(isPointerOver(), Is.False, "bar above the hero");
        }

        [UnityTest]
        public IEnumerator PlayerIsToldWhatHeGotAndWhyHeWasRefused()
        {
            world.Give("Wood");
            world.Give("Wood", 2);
            Assert.That(Messages(), Is.EqualTo(new[] { "+3 Drewno" }));

            hero.InteractWith(world.AddNode("TreeSpring", new Vector3(1.5f, 0f, 0f)));
            Assert.That(Messages(), Is.EqualTo(new[] { "+3 Drewno", "Potrzebujesz narzędzia: siekiera" }));

            yield return new WaitForSecondsRealtime(3.8f);
            Assert.That(Messages(), Is.Empty, "after three seconds");
        }

        [UnityTest]
        public IEnumerator InterfaceSwitchedOffAndOnShowsTheSameGame()
        {
            world.Give("Wood", 3);
            ui.gameObject.SetActive(false);
            Assert.That(world.Session.Input.PointerOverUi, Is.Null);
            world.Give("Wood", 2);
            hero.Health.Heal(5f);

            ui.gameObject.SetActive(true);
            yield return Layout();
            AssertHealth(65f);
            Assert.That(CountText(SmallWorld.Item("Wood")), Is.EqualTo("5/10"));
            Assert.That(world.Session.Input.PointerOverUi, Is.Not.Null);

            world.Give("Wood");
            Assert.That(Messages(), Is.EqualTo(new[] { "+1 Drewno" }), "said once");
        }

        [UnityTest]
        public IEnumerator HealthBarFollowsTheHero()
        {
            hero.MoveTo(new Vector3(5f, 0f, 0f));
            yield return new WaitForSeconds(0.8f);
            Assert.That(hero.Activity, Is.EqualTo(HeroActivity.Walk));
            yield return Layout();

            Vector2 bar = SmallWorld.OnScreen(ui.WorldArea.Q<ValueBar>("hero-health"));
            Vector2 head = world.View.WorldToScreenPoint(hero.transform.position + Vector3.up * 2f);
            Assert.That(Vector2.Distance(bar, head), Is.LessThan(Screen.height * 0.05f), $"bar at {bar}, head at {head}");
        }

        private void AssertHealth(float expected)
        {
            foreach (ValueBar bar in new[] { ui.StatusArea.Q<ValueBar>("health"), ui.WorldArea.Q<ValueBar>("hero-health") })
            {
                Assert.That(bar.Value, Is.EqualTo(expected), bar.name);
                Assert.That(bar.MaxValue, Is.EqualTo(100f), bar.name);
            }
        }

        private ItemTile Tile(ItemDefinition item) => ui.StatusArea.Q<ItemTile>(item.Id);

        private string CountText(ItemDefinition item)
        {
            ItemTile tile = Tile(item);
            Assert.That(tile, Is.Not.Null, $"tile of {item.name}");
            return tile.Q<Label>(className: "pgk-tile__count").text;
        }

        private List<ItemTile> ToolTiles() =>
            ui.StatusArea.Q("tools").Query<ItemTile>().Where(tile => !string.IsNullOrEmpty(tile.ItemName)).ToList();

        private string[] Messages() =>
            ui.MessageArea.Query<MessageBubble>().ToList().Select(bubble => bubble.Text).ToArray();

        private static IEnumerator Layout()
        {
            yield return null;
            yield return null;
            yield return null;
        }
    }
}

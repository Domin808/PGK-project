using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using PGK.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;

namespace PGK.Tests
{
    /// <summary>Uses the interface with a mouse, the way a player does.</summary>
    public class GameUITests
    {
        private const string PrefabPath = "Assets/_Project/UI/GameUI.prefab";
        private const float SmallestTextIn720p = 14f;

        private VirtualInput input;
        private GameUI gameUI;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            input = new VirtualInput();
            gameUI = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath)).GetComponent<GameUI>();
            yield return Layout();
        }

        [TearDown]
        public void TearDown()
        {
            input.Dispose();
            Object.Destroy(gameUI.gameObject);
        }

        [Test]
        public void EveryPlaceIsReady()
        {
            Assert.That(Places(), Has.All.Not.Null);
            Assert.That(gameUI.Tooltip, Is.Not.Null);
        }

        [Test]
        public void EmptyInterfaceLetsClicksThrough()
        {
            for (int x = 1; x < 20; x++)
            {
                for (int y = 1; y < 20; y++)
                {
                    var point = new Vector2(Screen.width * x / 20f, Screen.height * y / 20f);
                    Assert.That(gameUI.IsPointerOver(point), Is.False, $"at {point}");
                }
            }
        }

        [UnityTest]
        public IEnumerator PanelCatchesClicksOnlyWhereItIs()
        {
            var panel = new GamePanel { Title = "Warsztat" };
            gameUI.StatusArea.Add(panel);
            yield return Layout();

            Assert.That(gameUI.IsPointerOver(OnScreen(panel)), Is.True, "on the panel");
            Assert.That(gameUI.IsPointerOver(new Vector2(Screen.width, Screen.height) * 0.5f), Is.False, "next to it");
        }

        [UnityTest]
        public IEnumerator MessagesAndHintsNeverCatchClicks()
        {
            var message = new MessageBubble(MessageKind.Error, "Potrzebujesz narzędzia: siekiera");
            gameUI.MessageArea.Add(message);
            gameUI.Tooltip.Title = "Skała";
            gameUI.Tooltip.ShowAt(new Vector2(300f, 300f));
            yield return Layout();

            Assert.That(gameUI.IsPointerOver(OnScreen(message)), Is.False, "message");
            Assert.That(gameUI.IsPointerOver(OnScreen(gameUI.Tooltip)), Is.False, "hint");
        }

        [UnityTest]
        public IEnumerator ButtonWorksWithLeftAndRightMouseButton(
            [Values(MouseButton.Left, MouseButton.Right)] MouseButton mouseButton)
        {
            int clicks = 0;
            var button = new GameButton("Wytwórz", () => clicks++);
            gameUI.WindowArea.Add(button);
            yield return Layout();

            yield return Click(button, mouseButton);
            yield return Click(button, mouseButton);

            Assert.That(clicks, Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator DisabledButtonIgnoresMouse(
            [Values(MouseButton.Left, MouseButton.Right)] MouseButton mouseButton)
        {
            int clicks = 0;
            var button = new GameButton("Wytwórz", () => clicks++);
            button.SetEnabled(false);
            gameUI.WindowArea.Add(button);
            yield return Layout();

            yield return Click(button, mouseButton);
            Assert.That(clicks, Is.Zero, "disabled");
            Assert.That(gameUI.IsPointerOver(OnScreen(button)), Is.True, "the click does not reach the ground behind it");

            button.SetEnabled(true);
            yield return Click(button, mouseButton);
            Assert.That(clicks, Is.EqualTo(1), "enabled again");
        }

        [UnityTest]
        public IEnumerator ReleasingOutsideButtonCancelsClick(
            [Values(MouseButton.Left, MouseButton.Right)] MouseButton mouseButton)
        {
            int clicks = 0;
            var button = new GameButton("Wytwórz", () => clicks++);
            gameUI.WindowArea.Add(button);
            yield return Layout();

            input.MovePointer(OnScreen(button));
            yield return null;
            input.Press(mouseButton);
            yield return null;
            input.MovePointer(Vector2.one);
            yield return null;
            input.Release(mouseButton);
            yield return null;
            yield return null;

            Assert.That(clicks, Is.Zero);
        }

        [UnityTest]
        public IEnumerator TileReactsOnlyWhenClickable(
            [Values(MouseButton.Left, MouseButton.Right)] MouseButton mouseButton)
        {
            int clicks = 0;
            var tile = new ItemTile { ItemName = "Ryba", Count = 2 };
            tile.Clicked += () => clicks++;
            gameUI.StatusArea.Add(tile);
            yield return Layout();

            yield return Click(tile, mouseButton);
            Assert.That(clicks, Is.Zero, "not clickable");

            tile.IsClickable = true;
            yield return Click(tile, mouseButton);
            Assert.That(clicks, Is.EqualTo(1), "clickable");
        }

        [UnityTest]
        public IEnumerator SpaceDoesNotPressLastClickedButton()
        {
            int clicks = 0;
            var button = new GameButton("Wytwórz", () => clicks++);
            gameUI.WindowArea.Add(button);
            yield return Layout();
            yield return Click(button, MouseButton.Left);

            input.Hold(Key.Space);
            yield return null;
            input.Hold();
            yield return null;
            yield return null;

            Assert.That(clicks, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator SmallestTextIsReadableIn720p()
        {
            var text = new Label("ąćęłńóśźż ĄĆĘŁŃÓŚŹŻ");
            text.AddToClassList("pgk-text");
            text.AddToClassList("pgk-text--small");
            gameUI.StatusArea.Add(text);
            yield return Layout();

            Assert.That(text.resolvedStyle.fontSize * 720f / 1080f, Is.GreaterThanOrEqualTo(SmallestTextIn720p));
        }

        [UnityTest]
        public IEnumerator CostExactlyOwnedIsEnoughAndOneMoreIsNot()
        {
            var enough = new CostRow(null, "Drewno", 10, 10);
            var missing = new CostRow(null, "Drewno", 10, 11);
            gameUI.WindowArea.Add(enough);
            gameUI.WindowArea.Add(missing);
            yield return Layout();

            Assert.That(enough.Q(className: "pgk-icon--check"), Is.Not.Null, "10/10");
            Assert.That(enough.Q(className: "pgk-icon--cross"), Is.Null, "10/10");
            Assert.That(missing.Q(className: "pgk-icon--cross"), Is.Not.Null, "10/11");
            Assert.That(missing.Q(className: "pgk-icon--check"), Is.Null, "10/11");
        }

        [UnityTest]
        public IEnumerator HintStaysOnScreenAndOffPointer()
        {
            gameUI.Tooltip.Title = "Skała";
            gameUI.Tooltip.Body = "PPM: rozbijaj";
            gameUI.Tooltip.Problem = "Wymaga: kilof";
            Rect screen = gameUI.Tooltip.panel.visualTree.worldBound;
            foreach (Vector2 pointer in new[] { screen.min, new Vector2(screen.xMax, 0f), new Vector2(0f, screen.yMax), screen.max, screen.center })
            {
                gameUI.Tooltip.ShowAt(pointer);
                yield return Layout();

                Rect hint = gameUI.Tooltip.worldBound;
                Assert.That(screen.Contains(hint.min) && screen.Contains(hint.max), Is.True, $"{hint} at {pointer} fits");
                Assert.That(hint.Contains(pointer), Is.False, $"{hint} covers {pointer}");
            }
        }

        private IEnumerable<VisualElement> Places() => new[]
        {
            gameUI.StatusArea, gameUI.ObjectiveArea, gameUI.MessageArea, gameUI.BuildArea,
            gameUI.WindowArea, gameUI.HintArea, gameUI.OverlayArea
        };

        private static IEnumerator Layout()
        {
            yield return null;
            yield return null;
        }

        private IEnumerator Click(VisualElement element, MouseButton mouseButton)
        {
            input.MovePointer(OnScreen(element));
            yield return null;
            input.Press(mouseButton);
            yield return null;
            input.Release(mouseButton);
            yield return null;
            yield return null;
        }

        /// <summary>Middle of the element in pixels from the bottom left corner, like the mouse position.</summary>
        private static Vector2 OnScreen(VisualElement element)
        {
            float scale = Screen.width / element.panel.visualTree.worldBound.width;
            Vector2 center = element.worldBound.center * scale;
            return new Vector2(center.x, Screen.height - center.y);
        }
    }
}

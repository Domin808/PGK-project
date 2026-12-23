using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PGK.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;
using Object = UnityEngine.Object;

namespace PGK.Tests
{
    /// <summary>
    /// The real game: the Island scene from the start on the beach, with a virtual mouse and keyboard.
    /// Call <see cref="Load"/> in SetUp and <see cref="Unload"/> in TearDown.
    /// </summary>
    public sealed class IslandGame
    {
        private const string SceneName = "Island";

        // Every frame lasts the same, so a slow computer does not change the results.
        private const float FrameSeconds = 0.02f;

        private readonly VirtualInput mouse = new();

        public VirtualInput Mouse => mouse;
        public GameSession Session { get; private set; }
        public Hero Hero => Session.Hero;
        public Camera View { get; private set; }
        public GameUI Interface { get; private set; }
        public SupplyChest Chest { get; private set; }

        /// <summary>Everything the hero has refused since the scene was loaded.</summary>
        public List<Refusal> Refusals { get; } = new();

        /// <param name="speed">How many times faster than normal the game runs.</param>
        public IEnumerator Load(float speed = 1f)
        {
            Time.captureDeltaTime = FrameSeconds;
            Time.timeScale = speed;
            yield return SceneManager.LoadSceneAsync(SceneName);
            yield return FindParts();
        }

        /// <summary>Finds everything again after the scene has been started from the beginning.</summary>
        public IEnumerator FindParts()
        {
            Session = Object.FindAnyObjectByType<GameSession>();
            Interface = Object.FindAnyObjectByType<GameUI>();
            Chest = Object.FindAnyObjectByType<SupplyChest>();
            View = Camera.main;
            Assert.That(Session, Is.Not.Null, "game session");
            Assert.That(Interface, Is.Not.Null, "interface");
            Assert.That(Chest, Is.Not.Null, "chest");
            Assert.That(View, Is.Not.Null, "camera");
            Refusals.Clear();
            Hero.Refused += Refusals.Add;

            // The interface needs a moment to lay itself out.
            yield return null;
            yield return null;
            yield return null;
        }

        /// <summary>Leaves an empty scene, so the next test does not find the hero of this one.</summary>
        public IEnumerator Unload()
        {
            Time.timeScale = 1f;
            Time.captureDeltaTime = 0f;
            mouse.Dispose();
            Scene island = SceneManager.GetSceneByName(SceneName);
            SceneManager.SetActiveScene(SceneManager.CreateScene("After " + SceneName + " " + Guid.NewGuid()));
            if (island.isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(island);
            }
        }

        public int Count(string item) => Hero.Inventory.CountOf(SmallWorld.Item(item));

        public void Give(string item, int amount = 1)
        {
            Assert.That(Hero.Inventory.Add(SmallWorld.Item(item), amount), Is.EqualTo(amount), $"{item} fits in");
        }

        /// <summary>The nearest place, by walking distance, where the hero can work now.</summary>
        public ResourceNode Nearest(Func<ResourceNode, bool> isWanted)
        {
            ResourceNode nearest = ResourceNode.All
                .Where(node => node.IsAvailable && isWanted(node) && node.CanWork(Hero).IsNone)
                .OrderBy(node => (node.Position - Hero.transform.position).sqrMagnitude)
                .Take(8)
                .OrderBy(node => Hero.WalkingDistanceTo(node))
                .FirstOrDefault();
            Assert.That(nearest, Is.Not.Null, "a place to work");
            return nearest;
        }

        public ResourceNode Nearest(string kind) => Nearest(node => node.Definition.name == kind);

        /// <summary>
        /// Moves the camera to the hero and the pointer to the nearest place around him where the chosen building can stand.
        /// </summary>
        public IEnumerator PointAtFreePlace()
        {
            Session.CameraRig.SetFocus(Hero.transform);
            yield return null;
            Vector3 center = Hero.transform.position;
            for (float distance = 4f; distance <= 10f; distance += 1.5f)
            {
                for (int angle = 0; angle < 360; angle += 30)
                {
                    Vector3 place = center + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * distance;
                    if (!TryGetGround(place, out Vector3 ground))
                    {
                        continue;
                    }

                    Vector3 onScreen = View.WorldToScreenPoint(ground);
                    if (!View.pixelRect.Contains(onScreen))
                    {
                        continue;
                    }

                    mouse.MovePointer(onScreen);
                    yield return null;
                    yield return null;
                    if (Session.Placer.Problem.IsNone)
                    {
                        yield break;
                    }
                }
            }

            Assert.Fail($"no place for {Session.Placer.Current.name} around {center}: {Session.Placer.Problem.Reason}");
        }

        /// <summary>Clicks where the camera shows this point of the world.</summary>
        public IEnumerator Click(MouseButton button, Vector3 point)
        {
            Vector3 onScreen = View.WorldToScreenPoint(point);
            Assert.That(View.pixelRect.Contains(onScreen), Is.True, $"{point} is on the screen, but at {onScreen}");
            yield return mouse.Click(button, onScreen);
        }

        /// <summary>Clicks the middle of an element of the interface.</summary>
        public IEnumerator Click(MouseButton button, VisualElement element)
        {
            yield return mouse.Click(button, SmallWorld.OnScreen(element));

            // The interface answers in the frame after the button is released.
            yield return null;
        }

        public static bool TryGetGround(Vector3 place, out Vector3 ground)
        {
            var origin = new Vector3(place.x, 100f, place.z);
            bool isFound = Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 200f, LayerMask.GetMask("Ground"));
            ground = hit.point;
            return isFound;
        }
    }
}

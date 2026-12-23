using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PGK.UI;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UIElements;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;
using Object = UnityEngine.Object;

namespace PGK.Tests
{
    /// <summary>
    /// A flat square of land in the sea, with the real hero, camera and game session. It is built in code,
    /// so tests of the running game do not depend on any scene. The hero stands in the middle.
    /// </summary>
    public sealed class SmallWorld : IDisposable
    {
        /// <summary>Top of a high block that no path leads to.</summary>
        public static readonly Vector3 Plateau = new(-5f, 3f, 5f);

        /// <summary>A point on the water, far from the land.</summary>
        public static readonly Vector3 Sea = new(17f, -0.5f, 0f);

        private const float LandHalfSize = 12f;
        private const string Root = "Assets/_Project/";

        private readonly List<GameObject> objects = new();

        public SmallWorld(bool withInterface = false)
        {
            Mouse = new VirtualInput();

            Block("Land", new Vector3(0f, -1f, 0f), new Vector3(LandHalfSize * 2f, 2f, LandHalfSize * 2f), "Ground");
            Block("Plateau", new Vector3(Plateau.x, Plateau.y / 2f, Plateau.z), new Vector3(4f, Plateau.y, 4f), "Ground");
            Block("Sea", new Vector3(0f, -1f, 0f), new Vector3(200f, 1f, 200f), "Water");
            Physics.SyncTransforms();

            var surface = Keep(new GameObject("NavMesh")).AddComponent<NavMeshSurface>();
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = LayerMask.GetMask("Ground");
            surface.BuildNavMesh();

            Hero = Create("Prefabs/Hero/Hero", Vector3.zero).GetComponent<Hero>();
            Hero.Refused += Refusals.Add;
            View = Create("Prefabs/Cameras/CameraRig", Vector3.zero).GetComponentInChildren<Camera>();
            Session = Create("Prefabs/Core/GameSession", Vector3.zero).GetComponent<GameSession>();
            if (withInterface)
            {
                // The interface counts real time, so here the game cannot run at its own pace.
                Interface = Create("UI/GameUI", Vector3.zero).GetComponent<GameUI>();
            }
            else
            {
                // Every frame lasts the same, so a slow computer does not change the results.
                Time.captureDeltaTime = 0.02f;
            }
        }

        public VirtualInput Mouse { get; }
        public Hero Hero { get; }
        public Camera View { get; }
        public GameSession Session { get; }

        /// <summary>Null when the world was made without it.</summary>
        public GameUI Interface { get; }

        /// <summary>Everything the hero has refused so far.</summary>
        public List<Refusal> Refusals { get; } = new();

        public void Dispose()
        {
            Time.timeScale = 1f;
            Time.captureDeltaTime = 0f;
            Mouse.Dispose();

            // Buildings placed by the player belong to nobody here, and the next test would find them in its way.
            foreach (Building building in Object.FindObjectsByType<Building>())
            {
                Object.DestroyImmediate(building.gameObject);
            }

            foreach (GameObject item in objects.Where(item => item != null).Reverse())
            {
                Object.DestroyImmediate(item);
            }
        }

        public static T Data<T>(string path) where T : Object
        {
            var data = Resources.Load<T>(path);
            Assert.That(data, Is.Not.Null, $"data file {path}");
            return data;
        }

        public static ItemDefinition Item(string name) => Data<ItemDefinition>("Items/" + name);

        public int Count(string item) => Hero.Inventory.CountOf(Item(item));

        public void Give(string item, int amount = 1)
        {
            Assert.That(Hero.Inventory.Add(Item(item), amount), Is.EqualTo(amount), $"{item} fits in");
        }

        public ResourceNode AddNode(string name, Vector3 position) =>
            AddNode(Data<ResourceNodeDefinition>("Nodes/" + name), position);

        public ResourceNode AddNode(ResourceNodeDefinition definition, Vector3 position)
        {
            var node = Create("Prefabs/Gathering/ResourceNode", position).GetComponent<ResourceNode>();
            node.Setup(definition);
            return node;
        }

        public SupplyChest AddChest(Vector3 position) =>
            Create("Prefabs/Gathering/SupplyChest", position).GetComponent<SupplyChest>();

        /// <summary>A place where the hero works for the given number of cycles.</summary>
        public SampleTarget AddTarget(Vector3 position, int cycles = 3, float workSeconds = 0.4f, ToolKind tool = null)
        {
            GameObject body = Block("Target", position + Vector3.up * 0.5f, Vector3.one, "Interactable");
            var target = body.AddComponent<SampleTarget>();
            Set(target, "cyclesLeft", cycles);
            Set(target, "workSeconds", workSeconds);
            Set(target, "requiredTool", tool);
            Set(target, "interactionRange", 1.6f);
            return target;
        }

        public Building AddBuilding(string name, int level, Vector3 position, BuildingState state = BuildingState.Ready)
        {
            var building = Create("Prefabs/Building/Building", position).GetComponent<Building>();
            building.Begin(Data<BuildingDefinition>("Buildings/" + name));
            Set(building, "level", level);
            Set(building, "state", (int)state);
            return building;
        }

        /// <summary>A square block that closes the way, like a new building.</summary>
        public GameObject AddWall(Vector3 center, float size)
        {
            GameObject wall = Keep(new GameObject("Wall"));
            wall.transform.position = center;
            var obstacle = wall.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.size = new Vector3(size, 4f, size);
            obstacle.carving = true;
            obstacle.carveOnlyStationary = false;
            return wall;
        }

        /// <summary>Clicks where the camera shows this point of the world.</summary>
        public IEnumerator Click(MouseButton button, Vector3 point)
        {
            // The camera catches up with the hero and new objects become visible to rays.
            yield return null;
            Physics.SyncTransforms();
            Vector3 onScreen = View.WorldToScreenPoint(point);
            Assert.That(View.pixelRect.Contains(onScreen), Is.True, $"{point} is on the screen, but at {onScreen}");
            yield return Mouse.Click(button, onScreen);
        }

        /// <summary>Clicks the middle of an element of the interface.</summary>
        public IEnumerator Click(MouseButton button, VisualElement element)
        {
            yield return Mouse.Click(button, OnScreen(element));

            // The interface answers in the frame after the button is released.
            yield return null;
        }

        /// <summary>Middle of the element in pixels from the bottom left corner, like the mouse position.</summary>
        public static Vector2 OnScreen(VisualElement element)
        {
            float scale = Screen.width / element.panel.visualTree.worldBound.width;
            Vector2 center = element.worldBound.center * scale;
            return new Vector2(center.x, Screen.height - center.y);
        }

        /// <summary>Waits in game time. Fails when nothing happens for too long.</summary>
        public static IEnumerator Until(Func<bool> condition, float gameSeconds, string what)
        {
            float end = Time.time + gameSeconds;
            while (!condition())
            {
                Assert.That(Time.time, Is.LessThan(end), $"waited {gameSeconds} s for: {what}");
                yield return null;
            }
        }

        public float DistanceTo(Vector3 point)
        {
            Vector3 way = point - Hero.transform.position;
            way.y = 0f;
            return way.magnitude;
        }

        private GameObject Create(string prefab, Vector3 position)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}{prefab}.prefab");
            Assert.That(asset, Is.Not.Null, prefab);
            return Keep(Object.Instantiate(asset, position, Quaternion.identity));
        }

        private GameObject Block(string name, Vector3 center, Vector3 size, string layer)
        {
            GameObject block = Keep(GameObject.CreatePrimitive(PrimitiveType.Cube));
            block.name = name;
            block.layer = LayerMask.NameToLayer(layer);
            block.transform.position = center;
            block.transform.localScale = size;
            return block;
        }

        private GameObject Keep(GameObject item)
        {
            objects.Add(item);
            return item;
        }

        // Fields that a designer fills in the Inspector.
        private static void Set(Object target, string field, object value)
        {
            var data = new SerializedObject(target);
            SerializedProperty property = data.FindProperty(field);
            switch (value)
            {
                case int number when property.propertyType == SerializedPropertyType.Enum: property.enumValueIndex = number; break;
                case int number: property.intValue = number; break;
                case float number: property.floatValue = number; break;
                default: property.objectReferenceValue = (Object)value; break;
            }

            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PGK.EditorTools
{
    /// <summary>
    /// Fills the open island scene with places to gather from. What to place and how many comes from the files
    /// in Data/Resources/Nodes, so a new kind needs only a new file and running PGK/Populate Island again.
    /// Running it again replaces the previous set. The same data always gives the same result.
    /// </summary>
    public static class WorldPopulator
    {
        private const string DataFolder = "Assets/_Project/Data/World/";
        private const string ShapePath = StaticModels.ArtFolder + "Environment/IslandShape.asset";
        private const string NodePrefabPath = "Assets/_Project/Prefabs/Gathering/ResourceNode.prefab";
        private const string DecorationsPath = "Island/Decorations";
        private const string RootName = "ResourceNodes";
        private const int Seed = 808;

        // This part of every kind from the first biome stands near the start, so the player finds it without a long walk.
        private const float StartShare = 0.25f;

        [MenuItem("PGK/Populate Island")]
        public static void Populate()
        {
            var surface = Object.FindAnyObjectByType<NavMeshSurface>();
            GameObject decorations = GameObject.Find(DecorationsPath);
            if (surface == null || decorations == null)
            {
                Debug.LogError("This is not the island. Open Assets/_Project/Scenes/Island.unity and try again.");
                return;
            }

            var layout = AssetDatabase.LoadAssetAtPath<IslandLayout>(DataFolder + "IslandLayout.asset");
            var shape = AssetDatabase.LoadAssetAtPath<IslandShape>(ShapePath);
            shape.Prepare(layout);

            // Old trees would still cut holes in the new NavMesh, so they go first.
            Object.DestroyImmediate(GameObject.Find(RootName));
            Physics.SyncTransforms();
            BakeNavMesh(surface);
            PutOnGround(Object.FindAnyObjectByType<Hero>(), layout.HeroSpawn);
            PutOnGround(Object.FindAnyObjectByType<SupplyChest>(), layout.ChestPosition);

            Random.State previousRandom = Random.state;
            int count = PlaceNodes(new NodeSpots(layout, shape, decorations.transform), layout.BiomeAt(layout.HeroSpawn));
            Random.state = previousRandom;

            EditorSceneManager.MarkSceneDirty(surface.gameObject.scene);
            Debug.Log($"Island populated with {count} resource nodes. Save the scene to keep them.");
        }

        // Changes made while the game runs would be lost.
        [MenuItem("PGK/Populate Island", true)]
        private static bool CanPopulate() => !EditorApplication.isPlaying;

        private static int PlaceNodes(NodeSpots spots, Biome startBiome)
        {
            Transform root = new GameObject(RootName).transform;
            foreach (ResourceNodeDefinition definition in GameCatalog.Load().Nodes)
            {
                // A seed of its own keeps each kind mostly in place when the numbers of another kind change.
                Random.InitState(Seed + Animator.StringToHash(definition.Id));
                foreach (Biome biome in new[] { Biome.Spring, Biome.Snow })
                {
                    int count = biome == Biome.Spring ? definition.SpringCount : definition.SnowCount;
                    int countNearStart = biome == startBiome ? Mathf.CeilToInt(count * StartShare) : 0;
                    PlaceKind(definition, biome, count, countNearStart, spots, root);
                }
            }

            return root.childCount;
        }

        private static void PlaceKind(
            ResourceNodeDefinition definition, Biome biome, int count, int countNearStart, NodeSpots spots, Transform root)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(NodePrefabPath);
            for (int i = 0; i < count; i++)
            {
                if (!spots.TryTake(definition, biome, i < countNearStart, out Vector3 position))
                {
                    Debug.LogWarning($"Data file \"{definition.name}\": only {i} of {count} fit in the {biome} biome. Lower the number.", definition);
                    return;
                }

                var node = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
                node.name = $"{definition.name}_{biome}_{i + 1:00}";
                node.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                node.GetComponent<ResourceNode>().Setup(definition);
            }
        }

        /// <summary>Calculates where the hero can walk and saves it next to the scene.</summary>
        private static void BakeNavMesh(NavMeshSurface surface)
        {
            surface.BuildNavMesh();

            Scene scene = surface.gameObject.scene;
            string folder = Path.ChangeExtension(scene.path, null);
            Directory.CreateDirectory(folder);
            AssetDatabase.CreateAsset(surface.navMeshData, $"{folder}/NavMesh-{surface.name}.asset");
            EditorUtility.SetDirty(surface);
        }

        private static void PutOnGround(Component item, Vector3 position)
        {
            if (item != null && NodeSpots.TryGetGround(position, out RaycastHit ground))
            {
                item.transform.position = ground.point;
            }
        }
    }
}

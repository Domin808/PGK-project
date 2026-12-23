using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace PGK.Tests
{
    /// <summary>
    /// Walks over the generated island and checks what the rest of the game takes for granted.
    /// Run it after changing the shape of the island.
    /// </summary>
    public class IslandTests
    {
        private const string Root = "Assets/_Project/";
        private const float WalkableSlope = 35f;

        private static readonly Vector3 Meadow = new(0f, 0f, -55f);

        private GameObject island;
        private GameObject navigation;
        private IslandLayout layout;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            layout = AssetDatabase.LoadAssetAtPath<IslandLayout>(Root + "Data/World/IslandLayout.asset");
            island = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Art/Environment/Island.prefab"));
            Physics.SyncTransforms();
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(navigation);
            Object.DestroyImmediate(island);
        }

        [Test]
        public void GroundFitsInItsBudgetAndHasColliders()
        {
            List<MeshFilter> ground = island.GetComponentsInChildren<MeshFilter>()
                .Where(part => part.gameObject.layer == LayerMask.NameToLayer("Ground")).ToList();

            Assert.That(ground, Is.Not.Empty);
            Assert.That(ground.Sum(part => (long)part.sharedMesh.GetIndexCount(0) / 3), Is.LessThanOrEqualTo(60000));
            Assert.That(ground.Select(part => part.GetComponent<MeshCollider>()), Has.All.Not.Null);
            Assert.That(island.transform.Find("Decorations").GetComponentsInChildren<Collider>(), Is.Empty, "decorations");
        }

        [Test]
        public void GroundHasNoHoles()
        {
            // The bed of the sea ends in deep water, a few metres before the full radius.
            float edge = layout.Radius * 0.95f;

            // The edges of the chunks lie on round numbers, so the step is not one.
            for (float x = -edge; x <= edge; x += 1.37f)
            {
                for (float z = -edge; z <= edge; z += 1.37f)
                {
                    var place = new Vector3(x, 0f, z);
                    Assert.That(place.magnitude > edge || TryFindGround(place, out _), Is.True, $"ground at {place}");
                }
            }
        }

        [Test]
        public void StartPlacesLieOnTheFlatBeach()
        {
            foreach (Vector3 place in new[] { layout.HeroSpawn, layout.ChestPosition })
            {
                foreach (Vector2 side in new[] { Vector2.zero, Vector2.up, Vector2.down, Vector2.left, Vector2.right })
                {
                    Assert.That(TryFindGround(place + new Vector3(side.x, 0f, side.y), out RaycastHit ground), Is.True);
                    Assert.That(ground.point.y - layout.WaterLevel, Is.InRange(0.5f, 2f), $"height at {ground.point}");
                    Assert.That(SlopeOf(ground), Is.LessThan(10f), $"slope at {ground.point}");
                }
            }
        }

        [Test]
        public void GroundIsWhiteOnlyInTheSnowBiome()
        {
            var texture = new Texture2D(2, 2);
            texture.LoadImage(System.IO.File.ReadAllBytes(Root + "Art/Environment/TerrainColors.png"));
            var white = new Dictionary<Biome, int> { [Biome.Snow] = 0, [Biome.Spring] = 0 };
            var all = new Dictionary<Biome, int> { [Biome.Snow] = 0, [Biome.Spring] = 0 };
            for (float x = -100f; x <= 100f; x += 4f)
            {
                for (float z = -100f; z <= 100f; z += 4f)
                {
                    var place = new Vector3(x, 0f, z);
                    bool isOnLand = TryFindGround(place, out RaycastHit ground) && ground.point.y > 1f;
                    if (!isOnLand || SlopeOf(ground) > WalkableSlope || IsNearTheBorder(place))
                    {
                        continue;
                    }

                    Color color = texture.GetPixelBilinear(ground.textureCoord.x, ground.textureCoord.y);
                    Color.RGBToHSV(color, out _, out float saturation, out float brightness);
                    Biome biome = layout.BiomeAt(place);
                    all[biome]++;
                    white[biome] += saturation < 0.2f && brightness > 0.75f ? 1 : 0;
                }
            }

            Object.DestroyImmediate(texture);
            Assert.That(all.Values, Is.All.GreaterThan(100), "checked places");

            // The rest is what the plan of the island allows: rocks in the north and the last patches of snow in the south.
            Assert.That((float)white[Biome.Snow] / all[Biome.Snow], Is.GreaterThan(0.85f), "snow in the north");
            Assert.That((float)white[Biome.Spring] / all[Biome.Spring], Is.LessThan(0.05f), "snow in the south");
        }

        [UnityTest]
        public IEnumerator HeroCanWalkFromTheBeachToBothBiomesInTwoWays()
        {
            BuildNavigation();
            Vector3 lake = FindLake();
            Vector3 start = OnNavMesh(layout.HeroSpawn);

            Assert.That(FindPath(start, OnNavMesh(Meadow)).status, Is.EqualTo(NavMeshPathStatus.PathComplete), "meadow");
            NavMeshPath first = FindPath(start, lake);
            Assert.That(first.status, Is.EqualTo(NavMeshPathStatus.PathComplete), "lake");

            // Closes the first way between the biomes for as wide as a pass has to be.
            var wall = navigation.AddComponent<NavMeshObstacle>();
            wall.shape = NavMeshObstacleShape.Capsule;
            wall.radius = 7f;
            wall.height = 20f;
            wall.center = WhereItEntersTheSnow(first);
            wall.carving = true;
            yield return null;
            yield return null;
            yield return null;

            NavMeshPath second = FindPath(start, lake);
            Assert.That(second.status, Is.EqualTo(NavMeshPathStatus.PathComplete), "the second way to the lake");
            Assert.That(Vector3.Distance(WhereItEntersTheSnow(second), wall.center), Is.GreaterThan(wall.radius), "a different pass");
        }

        [UnityTest]
        public IEnumerator HeroCannotWalkIntoTheSea()
        {
            BuildNavigation();
            yield return null;

            Vector3[] walkable = NavMesh.CalculateTriangulation().vertices;
            Assert.That(walkable, Is.Not.Empty);
            Assert.That(walkable.Min(corner => corner.y), Is.GreaterThan(layout.WaterLevel));
        }

        private void BuildNavigation()
        {
            // A volume works only when its layer is one of the layers of the surface.
            navigation = new GameObject("NavMesh") { layer = LayerMask.NameToLayer("Ground") };
            var sea = navigation.AddComponent<NavMeshModifierVolume>();
            sea.center = new Vector3(0f, layout.WaterLevel - 19.85f, 0f);
            sea.size = new Vector3(600f, 40f, 600f);
            sea.area = NavMesh.GetAreaFromName("Not Walkable");

            var surface = navigation.AddComponent<NavMeshSurface>();
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = LayerMask.GetMask("Ground");
            surface.BuildNavMesh();
        }

        private Vector3 FindLake()
        {
            Transform ice = island.transform.Find("IceCracks");
            Assert.That(ice, Is.Not.Null, "frozen lake");
            Vector3 middle = ice.GetComponent<Renderer>().bounds.center;
            Assert.That(layout.BiomeAt(middle), Is.EqualTo(Biome.Snow));
            return OnNavMesh(middle);
        }

        private Vector3 WhereItEntersTheSnow(NavMeshPath path)
        {
            for (int i = 1; i < path.corners.Length; i++)
            {
                for (float part = 0f; part <= 1f; part += 0.02f)
                {
                    Vector3 place = Vector3.Lerp(path.corners[i - 1], path.corners[i], part);
                    if (layout.BiomeAt(place) == Biome.Snow)
                    {
                        return place;
                    }
                }
            }

            Assert.Fail("the path does not reach the snow");
            return default;
        }

        private static NavMeshPath FindPath(Vector3 from, Vector3 to)
        {
            var path = new NavMeshPath();
            NavMesh.CalculatePath(from, to, NavMesh.AllAreas, path);
            return path;
        }

        private static Vector3 OnNavMesh(Vector3 place)
        {
            Assert.That(TryFindGround(place, out RaycastHit ground), Is.True, $"ground at {place}");
            Assert.That(NavMesh.SamplePosition(ground.point, out NavMeshHit hit, 1f, NavMesh.AllAreas), Is.True, $"walkable at {place}");
            return hit.position;
        }

        private bool IsNearTheBorder(Vector3 place)
        {
            Biome biome = layout.BiomeAt(place);
            return layout.BiomeAt(place + Vector3.forward * 6f) != biome || layout.BiomeAt(place + Vector3.back * 6f) != biome;
        }

        private static bool TryFindGround(Vector3 place, out RaycastHit ground) =>
            Physics.Raycast(new Vector3(place.x, 100f, place.z), Vector3.down, out ground, 200f, LayerMask.GetMask("Ground"));

        private static float SlopeOf(RaycastHit ground) => Vector3.Angle(ground.normal, Vector3.up);
    }
}

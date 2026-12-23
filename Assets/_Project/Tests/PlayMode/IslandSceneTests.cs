using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace PGK.Tests
{
    /// <summary>Checks the island the way it is saved in the scene. Run it after PGK/Populate Island.</summary>
    public class IslandSceneTests
    {
        private const float StartArea = 45f;

        private IslandGame game;
        private IslandLayout layout;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            layout = AssetDatabase.LoadAssetAtPath<IslandLayout>("Assets/_Project/Data/World/IslandLayout.asset");
            game = new IslandGame();
            yield return game.Load();
        }

        [UnityTearDown]
        public IEnumerator TearDown() => game.Unload();

        [UnityTest]
        public IEnumerator SceneHasEverythingTheGameNeeds()
        {
            Assert.That(Object.FindObjectsByType<Light>().Count(light => light.type == LightType.Directional), Is.EqualTo(1), "suns");
            Assert.That(Flat(game.Hero.transform.position - layout.HeroSpawn), Is.LessThan(0.5f), "hero");
            Assert.That(Flat(game.Chest.Position - layout.ChestPosition), Is.LessThan(0.5f), "chest");
            Assert.That(game.Hero.GetComponent<NavMeshAgent>().isOnNavMesh, Is.True);
            yield return null;
        }

        [UnityTest]
        public IEnumerator EveryPlaceCanBeReachedFromTheBeach()
        {
            IEnumerable<string> unreachable = ResourceNode.All
                .Where(node => float.IsPositiveInfinity(game.Hero.WalkingDistanceTo(node)))
                .Select(node => $"{node.name} at {node.Position}");
            Assert.That(unreachable, Is.Empty);
            yield return null;
        }

        [UnityTest]
        public IEnumerator EveryKindIsPlacedInItsBiomeAndInItsNumber()
        {
            foreach (ResourceNodeDefinition kind in game.Session.Catalog.Nodes)
            {
                List<ResourceNode> places = ResourceNode.All.Where(node => node.Definition == kind).ToList();
                Assert.That(places.Count(node => layout.BiomeAt(node.Position) == Biome.Spring), Is.EqualTo(kind.SpringCount), $"{kind.name} in spring");
                Assert.That(places.Count(node => layout.BiomeAt(node.Position) == Biome.Snow), Is.EqualTo(kind.SnowCount), $"{kind.name} in snow");
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator FirstToolsCanBeMadeCloseToTheStart()
        {
            Assert.That(CountNearStart("TreeSpring"), Is.GreaterThanOrEqualTo(10), "trees");
            Assert.That(CountNearStart("LooseStones"), Is.GreaterThanOrEqualTo(8), "stones");
            Assert.That(CountNearStart("GrassTuft"), Is.GreaterThanOrEqualTo(6), "grass");
            Assert.That(CountNearStart("FishingSpot"), Is.GreaterThanOrEqualTo(1), "fishing spots");
            yield return null;
        }

        [UnityTest]
        public IEnumerator PlacesStandOnGoodGroundWithRoomBetweenThem()
        {
            var problems = new List<string>();
            foreach (ResourceNode node in ResourceNode.All)
            {
                Vector3 place = node.Position;
                Assert.That(TryGetGround(place, out RaycastHit ground), Is.True, node.name);
                if (Flat(place - layout.HeroSpawn) < 6f || Flat(place - layout.ChestPosition) < 6f)
                {
                    problems.Add($"{node.name} is too close to the start");
                }

                if (node.Definition.Zone == ScatterZone.Shoreline)
                {
                    if (ground.point.y >= layout.WaterLevel || !IsDryGroundWithin(place, 3f))
                    {
                        problems.Add($"{node.name} is not in shallow water by the shore");
                    }

                    continue;
                }

                if (Mathf.Abs(ground.point.y - place.y) > 0.05f)
                {
                    problems.Add($"{node.name} hangs {place.y - ground.point.y:0.00} m above the ground");
                }

                if (place.y < layout.WaterLevel + 0.5f || Vector3.Angle(ground.normal, Vector3.up) > 30f)
                {
                    problems.Add($"{node.name} is too low or on a steep slope");
                }

                if (ResourceNode.All.Any(other => other != node && Flat(other.Position - place) < 2f))
                {
                    problems.Add($"{node.name} has a neighbour closer than 2 m");
                }
            }

            Assert.That(problems, Is.Empty, string.Join("\n", problems));
            yield return null;
        }

        [UnityTest]
        public IEnumerator MeadowHasRoomForASettlement()
        {
            // The middle of the meadow, 20 x 20 m.
            var center = new Vector3(0f, 0f, -60f);
            Assert.That(ResourceNode.All.Where(node =>
                Mathf.Abs(node.Position.x - center.x) <= 10f && Mathf.Abs(node.Position.z - center.z) <= 10f), Is.Empty);

            var path = new NavMeshPath();
            for (float x = -10f; x <= 10f; x += 5f)
            {
                for (float z = -10f; z <= 10f; z += 5f)
                {
                    Assert.That(TryGetGround(center + new Vector3(x, 0f, z), out RaycastHit ground), Is.True);
                    Assert.That(NavMesh.SamplePosition(ground.point, out NavMeshHit walkable, 0.6f, NavMesh.AllAreas), Is.True, $"{ground.point}");
                    NavMesh.CalculatePath(game.Hero.transform.position, walkable.position, NavMesh.AllAreas, path);
                    Assert.That(path.status, Is.EqualTo(NavMeshPathStatus.PathComplete), $"{ground.point}");
                }
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator WalkableGroundIsDry()
        {
            NavMeshTriangulation walkable = NavMesh.CalculateTriangulation();
            Assert.That(walkable.indices, Is.Not.Empty);
            for (int i = 0; i < walkable.indices.Length; i += 3)
            {
                Vector3 a = walkable.vertices[walkable.indices[i]];
                Vector3 b = walkable.vertices[walkable.indices[i + 1]];
                Vector3 c = walkable.vertices[walkable.indices[i + 2]];
                foreach (Vector3 place in new[] { a, b, c, (a + b) / 2f, (b + c) / 2f, (c + a) / 2f, (a + b + c) / 3f })
                {
                    Assert.That(TryGetGround(place, out RaycastHit ground), Is.True, $"ground at {place}");
                    Assert.That(ground.point.y, Is.GreaterThan(layout.WaterLevel), $"in the water at {place}");
                }
            }

            yield return null;
        }

        private bool IsDryGroundWithin(Vector3 place, float distance)
        {
            for (int angle = 0; angle < 360; angle += 5)
            {
                Vector3 side = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * distance;
                if (TryGetGround(place + side, out RaycastHit ground) && ground.point.y > layout.WaterLevel)
                {
                    return true;
                }
            }

            return false;
        }

        private int CountNearStart(string kind) => ResourceNode.All.Count(node =>
            node.Definition.name == kind && Flat(node.Position - layout.HeroSpawn) <= StartArea);

        private static float Flat(Vector3 vector) => new Vector2(vector.x, vector.z).magnitude;

        private static bool TryGetGround(Vector3 place, out RaycastHit ground) =>
            Physics.Raycast(new Vector3(place.x, 100f, place.z), Vector3.down, out ground, 200f, LayerMask.GetMask("Ground"));
    }
}

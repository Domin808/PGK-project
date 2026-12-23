using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace PGK.Tests
{
    public class NaturePrefabTests
    {
        private const string ArtFolder = "Assets/_Project/Art/";

        [TestCase("Nature/Tree_Spring_A", 1200, 5f, 6f)]
        [TestCase("Nature/Tree_Spring_B", 1200, 5f, 6f)]
        [TestCase("Nature/Tree_Snow_A", 1200, 5f, 6f)]
        [TestCase("Nature/Tree_Snow_B", 1200, 5f, 6f)]
        [TestCase("Nature/TreeStump", 800, 0.1f, 1f)]
        [TestCase("Nature/LooseStones", 800, 0.1f, 0.4f)]
        [TestCase("Nature/RockDeposit", 800, 1.2f, 1.8f)]
        [TestCase("Nature/RockDeposit_Depleted", 800, 0.1f, 1f)]
        [TestCase("Nature/GrassTuft", 800, 0.3f, 1f)]
        [TestCase("Nature/FishingSpot", 800, 0f, 0.3f)]
        [TestCase("Nature/Deco_Bush", 800, 0.3f, 1f)]
        [TestCase("Nature/Deco_Flowers", 800, 0.3f, 1f)]
        [TestCase("Nature/Deco_SnowPile", 800, 0.3f, 1f)]
        [TestCase("Nature/Deco_Ice", 800, 0.3f, 1f)]
        [TestCase("Props/SupplyChest", 800, 0.7f, 0.9f)]
        [TestCase("Props/Shipwreck_Hull", 3000, 1f, 10f)]
        [TestCase("Props/Shipwreck_Debris", 800, 0.1f, 2f)]
        public void ModelIsReadyToUse(string path, int triangleLimit, float minHeight, float maxHeight)
        {
            GameObject prefab = Load(path);
            Renderer[] renderers = prefab.GetComponentsInChildren<Renderer>(true);

            Assert.That(renderers, Is.Not.Empty);
            Assert.That(prefab.GetComponentsInChildren<MonoBehaviour>(true), Is.Empty, "scripts");
            Assert.That(prefab.GetComponentsInChildren<Collider>(true), Is.Empty, "colliders");
            Assert.That(renderers.SelectMany(r => r.sharedMaterials).Select(AssetDatabase.GetAssetPath),
                Is.All.EqualTo(ArtFolder + "Shared/M_Palette.mat"), "material");

            long triangles = prefab.GetComponentsInChildren<MeshFilter>(true).Sum(f => CountTriangles(f.sharedMesh));
            Assert.That(triangles, Is.InRange(1, triangleLimit), "triangles");

            Bounds bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers)
                bounds.Encapsulate(renderer.bounds);

            // The sizes come from docs/STYLE.md. A fifth of tolerance still catches a wrong scale in the export.
            Assert.That(bounds.max.y, Is.InRange(minHeight * 0.8f, maxHeight * 1.2f), "height above the ground");
            Assert.That(bounds.Contains(new Vector3(0f, bounds.center.y, 0f)), Is.True, "stands around its zero point");
            Assert.That(bounds.min.y, Is.LessThanOrEqualTo(0.05f), "does not hang in the air");
        }

        [TestCase("VFX/VFX_HitWood")]
        [TestCase("VFX/VFX_HitStone")]
        [TestCase("VFX/VFX_Splash")]
        public void EffectIsShortAndDoesNotRepeat(string path)
        {
            GameObject prefab = Load(path);

            Assert.That(prefab.GetComponentsInChildren<MonoBehaviour>(true), Is.Empty, "scripts");
            foreach (ParticleSystem particles in prefab.GetComponentsInChildren<ParticleSystem>(true))
            {
                ParticleSystem.MainModule main = particles.main;
                Assert.That(main.loop, Is.False, particles.name);
                Assert.That(main.startDelay.constantMax + main.startLifetime.constantMax, Is.LessThanOrEqualTo(0.6f), particles.name);
                Assert.That(particles.GetComponent<Renderer>().sharedMaterial != null, Is.True, particles.name + " material");
            }
        }

        [Test]
        public void ChestLidOpensAroundHingeAtBack()
        {
            GameObject chest = Object.Instantiate(Load("Props/SupplyChest"));
            try
            {
                Transform lid = chest.GetComponentsInChildren<Transform>().Single(t => t.name == "Lid");
                Bounds closed = lid.GetComponent<Renderer>().bounds;
                Bounds body = chest.GetComponentsInChildren<Renderer>().First(r => r.transform != lid).bounds;
                Assert.That(lid.position.z, Is.LessThan(body.center.z - body.extents.z * 0.5f), "hinge is at the back");
                Assert.That(closed.min.y, Is.LessThan(body.max.y + 0.05f), "closed lid lies on the chest");

                lid.localRotation *= Quaternion.Euler(-100f, 0f, 0f);
                Bounds open = lid.GetComponent<Renderer>().bounds;
                Assert.That(open.max.y, Is.GreaterThan(closed.max.y + 0.1f), "open lid is up");
                Assert.That(open.center.z, Is.LessThan(closed.center.z - 0.2f), "open lid does not cover the inside");
            }
            finally
            {
                Object.DestroyImmediate(chest);
            }
        }

        private static GameObject Load(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ArtFolder + path + ".prefab");
            Assert.That(prefab != null, Is.True, "missing " + path);
            return prefab;
        }

        private static long CountTriangles(Mesh mesh) =>
            Enumerable.Range(0, mesh.subMeshCount).Sum(i => (long)mesh.GetIndexCount(i)) / 3;
    }
}

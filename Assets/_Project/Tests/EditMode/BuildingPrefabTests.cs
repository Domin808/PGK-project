using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace PGK.Tests
{
    /// <summary>Checks the models of buildings against the ground they take up in the game.</summary>
    public class BuildingPrefabTests
    {
        private const string ArtFolder = "Assets/_Project/Art/Buildings/";
        private const int TriangleLimit = 4000;
        private const float RoofOverhang = 0.4f;

        [TestCase("Workshop_L1", 4f, 3f)]
        [TestCase("Workshop_L2", 4f, 3f)]
        [TestCase("Shelter_L1", 4f, 4f)]
        [TestCase("Shelter_L2", 4f, 4f)]
        [TestCase("Shelter_L3", 4f, 4f)]
        [TestCase("BuildingSite", 4f, 4f)]
        public void ModelFitsInItsFootprint(string name, float width, float depth)
        {
            GameObject prefab = Load<GameObject>(name + ".prefab");
            Assert.That(prefab.GetComponentsInChildren<MonoBehaviour>(true), Is.Empty, "scripts");
            Assert.That(prefab.GetComponentsInChildren<Collider>(true), Is.Empty, "colliders");

            MeshFilter[] parts = prefab.GetComponentsInChildren<MeshFilter>(true);
            Assert.That(parts, Is.Not.Empty);
            Assert.That(parts.Sum(part => TrianglesOf(part.sharedMesh)), Is.LessThanOrEqualTo(TriangleLimit), "triangles");
            Assert.That(parts.SelectMany(part => part.GetComponent<Renderer>().sharedMaterials), Has.All.Not.Null, "materials");

            Vector3[] points = parts.SelectMany(part => part.sharedMesh.vertices.Select(part.transform.TransformPoint)).ToArray();
            Assert.That(points.Max(point => Mathf.Abs(point.x)), Is.LessThanOrEqualTo(width / 2f + RoofOverhang), "width");
            Assert.That(points.Max(point => Mathf.Abs(point.z)), Is.LessThanOrEqualTo(depth / 2f + RoofOverhang), "depth");
            Assert.That(points.Min(point => point.y), Is.LessThanOrEqualTo(0.05f), "stands on the ground");
        }

        [TestCase("VFX_BuildDust", 0.8f)]
        [TestCase("VFX_BuildDone", 1f)]
        public void EffectIsShortAndDoesNotRepeat(string name, float longest)
        {
            ParticleSystem[] effects = Load<GameObject>(name + ".prefab").GetComponentsInChildren<ParticleSystem>(true);
            Assert.That(effects, Is.Not.Empty);
            foreach (ParticleSystem.MainModule main in effects.Select(effect => effect.main))
            {
                Assert.That(main.loop, Is.False);
                Assert.That(main.startDelay.constantMax + main.startLifetime.constantMax, Is.LessThanOrEqualTo(longest));
            }
        }

        [Test]
        public void PlacementMaterialsExist()
        {
            Assert.That(Load<Material>("M_PlacementOk.mat").renderQueue, Is.GreaterThanOrEqualTo(2501), "transparent");
            Assert.That(Load<Material>("M_PlacementBad.mat").renderQueue, Is.GreaterThanOrEqualTo(2501), "transparent");
        }

        [TestCase("Icon_Workshop")]
        [TestCase("Icon_Shelter")]
        public void IconIsATransparentSquare(string name)
        {
            Assert.That(Load<Sprite>($"Icons/{name}.png").rect.size, Is.EqualTo(new Vector2(256f, 256f)));

            var picture = new Texture2D(2, 2);
            picture.LoadImage(System.IO.File.ReadAllBytes($"{ArtFolder}Icons/{name}.png"));
            Color[] corners = { picture.GetPixel(0, 0), picture.GetPixel(255, 0), picture.GetPixel(0, 255), picture.GetPixel(255, 255) };
            float middle = picture.GetPixel(128, 128).a;
            Object.DestroyImmediate(picture);
            Assert.That(corners.Select(corner => corner.a), Is.All.EqualTo(0f), "corners");
            Assert.That(middle, Is.EqualTo(1f), "middle");
        }

        private static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(ArtFolder + path);
            Assert.That(asset != null, Is.True, "missing " + path);
            return asset;
        }

        private static long TrianglesOf(Mesh mesh) =>
            Enumerable.Range(0, mesh.subMeshCount).Sum(part => (long)mesh.GetIndexCount(part)) / 3;
    }
}

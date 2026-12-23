using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PGK.EditorTools
{
    /// <summary>
    /// Builds the whole island from Art/Environment/IslandShape.asset and saves it as Island.prefab.
    /// Change the numbers in that asset and run PGK/Generate Island again. The same numbers always give the same island,
    /// and the files are overwritten, so scenes keep their references.
    /// </summary>
    public static class IslandGenerator
    {
        private const string Folder = StaticModels.ArtFolder + "Environment/";
        private const string MeshFolder = Folder + "Meshes";
        private const string IceCracksPath = MeshFolder + "/IceCracks.asset";
        private const string CliffRimsPath = MeshFolder + "/CliffRims.asset";
        private const string ShapePath = Folder + "IslandShape.asset";
        private const string PrefabPath = Folder + "Island.prefab";
        private const string TexturePath = Folder + "TerrainColors.png";
        private const string TerrainMaterialPath = Folder + "M_Terrain.mat";
        private const string WaterMaterialPath = Folder + "M_Water.mat";
        private const string LayoutPath = "Assets/_Project/Data/World/IslandLayout.asset";

        // The camera shows at most about 100 m around the point it looks at, and the point stays on the island.
        private const float WaterSize = 800f;

        [MenuItem("PGK/Generate Island")]
        public static void Generate()
        {
            var layout = AssetDatabase.LoadAssetAtPath<IslandLayout>(LayoutPath);
            var shape = AssetDatabase.LoadAssetAtPath<IslandShape>(ShapePath);
            if (shape == null)
            {
                shape = ScriptableObject.CreateInstance<IslandShape>();
                Directory.CreateDirectory(MeshFolder);
                AssetDatabase.CreateAsset(shape, ShapePath);
            }

            shape.Prepare(layout);
            var terrain = new IslandTerrain(shape);

            var island = new GameObject("Island");
            try
            {
                BuildGround(shape, terrain, island.transform);
                BuildIceCracks(shape, island.transform);
                BuildCliffRims(shape, terrain, island.transform);
                BuildWater(layout, island.transform);
                new IslandDecorations(shape, terrain, AddChild(island.transform, "Decorations")).PlaceAll();
                PrefabUtility.SaveAsPrefabAsset(island, PrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(island);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"Island generated: {terrain.Triangles.Count} ground triangles in {shape.ChunksPerSide * shape.ChunksPerSide} chunks.");
        }

        private static void BuildGround(IslandShape shape, IslandTerrain terrain, Transform parent)
        {
            Material material = LoadTerrainMaterial();
            Transform ground = AddChild(parent, "Ground");
            var colors = new IslandColors(shape);
            var saved = new HashSet<string> { IceCracksPath, CliffRimsPath };

            foreach (KeyValuePair<Vector2Int, List<IslandTerrain.Triangle>> chunk in SplitIntoChunks(shape, terrain))
            {
                string chunkName = $"Ground_{chunk.Key.x}_{chunk.Key.y}";
                string path = $"{MeshFolder}/{chunkName}.asset";
                Mesh mesh = SaveMesh(path, chunk.Value, colors);
                saved.Add(path);

                GameObject part = AddChild(ground, chunkName).gameObject;
                part.layer = LayerMask.NameToLayer("Ground");
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = part.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                // Flat shaded triangles do not share normals, so the shadow bias opens thin gaps between them.
                // The far side of a cliff closes these gaps when it casts a shadow too.
                renderer.shadowCastingMode = ShadowCastingMode.TwoSided;
                part.AddComponent<MeshCollider>().sharedMesh = mesh;
            }

            // Chunks left from an earlier, larger number of chunks.
            foreach (string guid in AssetDatabase.FindAssets("t:Mesh", new[] { MeshFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!saved.Contains(path))
                    AssetDatabase.DeleteAsset(path);
            }
        }

        private static SortedDictionary<Vector2Int, List<IslandTerrain.Triangle>> SplitIntoChunks(IslandShape shape, IslandTerrain terrain)
        {
            var byRowThenColumn = Comparer<Vector2Int>.Create((a, b) => a.y != b.y ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x));
            var chunks = new SortedDictionary<Vector2Int, List<IslandTerrain.Triangle>>(byRowThenColumn);
            foreach (IslandTerrain.Triangle triangle in terrain.Triangles)
            {
                Vector2Int chunk = triangle.cell * shape.ChunksPerSide / terrain.CellsPerSide;
                if (!chunks.TryGetValue(chunk, out List<IslandTerrain.Triangle> triangles))
                    chunks.Add(chunk, triangles = new List<IslandTerrain.Triangle>());
                triangles.Add(triangle);
            }

            return chunks;
        }

        /// <summary>Every triangle has its own corners, which gives the faceted look.</summary>
        private static Mesh SaveMesh(string path, List<IslandTerrain.Triangle> triangles, IslandColors colors)
        {
            var vertices = new List<Vector3>(triangles.Count * 3);
            var normals = new List<Vector3>(triangles.Count * 3);
            var uvs = new List<Vector2>(triangles.Count * 3);
            var indices = new List<int>(triangles.Count * 3);
            foreach (IslandTerrain.Triangle triangle in triangles)
            {
                Vector3 normal = triangle.Normal;
                Vector2 uv = colors.PickUv(triangle);
                foreach (Vector3 corner in new[] { triangle.a, triangle.b, triangle.c })
                {
                    indices.Add(vertices.Count);
                    vertices.Add(corner);
                    normals.Add(normal);
                    uvs.Add(uv);
                }
            }

            return SaveMesh(path, vertices, normals, uvs, indices);
        }

        /// <summary>Overwrites the mesh file if it exists, so the prefab keeps its reference.</summary>
        private static Mesh SaveMesh(string path, List<Vector3> vertices, List<Vector3> normals, List<Vector2> uvs, List<int> indices)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;
            if (isNew)
                mesh = new Mesh();

            mesh.Clear();
            mesh.name = Path.GetFileNameWithoutExtension(path);
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateBounds();

            if (isNew)
                AssetDatabase.CreateAsset(mesh, path);
            else
                EditorUtility.SetDirty(mesh);

            return mesh;
        }

        private static void BuildIceCracks(IslandShape shape, Transform parent)
        {
            var cracks = new IceCracks(shape);
            int count = cracks.Vertices.Count;
            Mesh mesh = SaveMesh(IceCracksPath, cracks.Vertices, Repeat(Vector3.up, count), Repeat(IslandColors.IceCrackUv, count), cracks.Indices);

            AddOverlay(parent, "IceCracks", mesh);
        }

        private static void BuildCliffRims(IslandShape shape, IslandTerrain terrain, Transform parent)
        {
            var rims = new CliffRims(shape, terrain);
            Mesh mesh = SaveMesh(CliffRimsPath, rims.Vertices, Repeat(Vector3.up, rims.Vertices.Count), rims.Uvs, rims.Indices);
            AddOverlay(parent, "CliffRims", mesh);
        }

        /// <summary>A thin picture on the ground without a collider, so it changes neither paths nor clicks.</summary>
        private static void AddOverlay(Transform parent, string name, Mesh mesh)
        {
            GameObject overlay = AddChild(parent, name).gameObject;
            overlay.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = overlay.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = LoadTerrainMaterial();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static List<T> Repeat<T>(T value, int count) => new(System.Linq.Enumerable.Repeat(value, count));

        private static void BuildWater(IslandLayout layout, Transform parent)
        {
            GameObject water = AddChild(parent, "Water").gameObject;
            water.layer = LayerMask.NameToLayer("Water");
            water.transform.localPosition = new Vector3(0f, layout.WaterLevel, 0f);

            // The built-in plane is 10 x 10 m.
            water.transform.localScale = new Vector3(WaterSize / 10f, 1f, WaterSize / 10f);
            water.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("New-Plane.fbx");

            var renderer = water.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = LoadWaterMaterial();
            renderer.shadowCastingMode = ShadowCastingMode.Off;

            var box = water.AddComponent<BoxCollider>();
            box.size = new Vector3(10f, 1f, 10f);
            box.center = new Vector3(0f, -0.5f, 0f);
        }

        /// <summary>The same matte surface as all models, but with the terrain's own colours.</summary>
        private static Material LoadTerrainMaterial()
        {
            Texture2D texture = IslandColors.SaveTexture(TexturePath);
            var material = AssetDatabase.LoadAssetAtPath<Material>(TerrainMaterialPath);
            if (material == null)
            {
                material = new Material(AssetDatabase.LoadAssetAtPath<Material>(StaticModels.PalettePath));
                AssetDatabase.CreateAsset(material, TerrainMaterialPath);
            }

            if (material.mainTexture != texture)
                material.mainTexture = texture;

            return material;
        }

        private static Material LoadWaterMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(WaterMaterialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("PGK/Water"));
                AssetDatabase.CreateAsset(material, WaterMaterialPath);
            }

            return material;
        }

        private static Transform AddChild(Transform parent, string name)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }
    }
}

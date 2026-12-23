using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace PGK.EditorTools
{
    /// <summary>
    /// Imports flat-coloured models and turns them into prefabs.
    /// Put an FBX into any "Models" folder inside Assets/_Project/Art, for example Art/Buildings/Models,
    /// and run PGK/Art/Create Model Prefabs. The prefab appears one folder higher under the same name.
    /// Exporting the FBX again updates the prefab by itself, because it is a variant of the model.
    /// </summary>
    public class StaticModels : AssetPostprocessor
    {
        public const string ArtFolder = "Assets/_Project/Art/";
        public const string PalettePath = ArtFolder + "Shared/M_Palette.mat";

        // Raise after changing the settings below, so that Unity imports the models again.
        public override uint GetVersion() => 1;

        static bool IsStaticModel(string path) =>
            path.StartsWith(ArtFolder) && path.Contains("/Models/") && path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase);

        void OnPreprocessModel()
        {
            if (!IsStaticModel(assetPath))
                return;

            var importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importAnimation = false;
            importer.importBlendShapes = false;
            importer.importVisibility = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.None; // no normal maps on the palette material
            importer.isReadable = assetPath.Contains("/VFX/"); // particle systems copy the mesh on the CPU

            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            var palette = AssetDatabase.LoadAssetAtPath<Material>(PalettePath);
            if (palette != null)
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), palette.name), palette);
        }

        [MenuItem("PGK/Art/Create Model Prefabs")]
        public static void CreateMissingPrefabs()
        {
            var created = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { ArtFolder.TrimEnd('/') }))
            {
                var modelPath = AssetDatabase.GUIDToAssetPath(guid);
                if (!IsStaticModel(modelPath) || modelPath.Contains("/VFX/"))
                    continue;

                var folder = Path.GetDirectoryName(Path.GetDirectoryName(modelPath));
                var prefabPath = $"{folder}/{Path.GetFileNameWithoutExtension(modelPath)}.prefab".Replace('\\', '/');
                if (File.Exists(prefabPath))
                    continue;

                var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(modelPath));
                PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
                Object.DestroyImmediate(instance);
                created.Add(prefabPath);
            }

            Debug.Log(created.Count == 0 ? "Every model already has a prefab." : "Created prefabs:\n" + string.Join("\n", created));
        }
    }
}

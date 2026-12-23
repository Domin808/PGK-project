using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace PGK.EditorTools
{
    /// <summary>
    /// Imports the hero exported by ArtSource/Characters/hero.py and builds his material, animator and prefabs.
    /// A new export only needs a reimport. After changing this file run PGK/Art/Build Hero: it updates the
    /// existing assets in place, so references to them stay valid.
    /// </summary>
    public class HeroAssets : AssetPostprocessor
    {
        const string HeroFolder = "Assets/_Project/Art/Characters/Hero/";
        const string MarkerFolder = "Assets/_Project/Art/Characters/Markers/";
        const string ModelPath = HeroFolder + "Hero.fbx";
        const string MaterialPath = HeroFolder + "M_Hero.mat";
        const string SilhouettePath = HeroFolder + "M_HeroSilhouette.mat";
        const string ControllerPath = HeroFolder + "Hero.controller";
        const string PrefabPath = HeroFolder + "HeroVisual.prefab";

        const float BlendSeconds = 0.12f;
        const float HeroGlow = 0.14f;
        const float OrderMarkerSeconds = 0.8f;
        const float MarkerSpread = 1.8f; // margin around the picture, so it can bend on slopes; see GroundMarker.shader

        // The position in the list is the value of the Activity parameter. The first two ignore WorkSpeed.
        static readonly string[] Clips = { "Idle", "Walk", "Chop", "Mine", "Gather", "Fish", "Build" };

        // Raise after changing the import settings below, so that Unity imports the files again.
        public override uint GetVersion() => 4;

        void OnPreprocessTexture()
        {
            var importer = (TextureImporter)assetImporter;
            if (assetPath.StartsWith(MarkerFolder))
            {
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.anisoLevel = 4;
            }
            else if (assetPath == HeroFolder + "Hero_Normal.png")
            {
                importer.textureType = TextureImporterType.NormalMap;
            }
            else if (assetPath == HeroFolder + "Hero_Mask.png")
            {
                importer.sRGBTexture = false;
                importer.alphaIsTransparency = false;
            }
        }

        void OnPreprocessModel()
        {
            if (assetPath != ModelPath)
                return;

            var importer = (ModelImporter)assetImporter;
            importer.bakeAxisConversion = false; // the model already faces +Z
            importer.importBlendShapes = false;
            importer.importVisibility = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.CalculateMikk;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.optimizeGameObjects = false; // the tool socket needs the hand bone
            // tight limits keep the boots from sliding
            importer.animationCompression = ModelImporterAnimationCompression.KeyframeReduction;
            importer.animationRotationError = 0.05f;
            importer.animationPositionError = 0.05f;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material != null)
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), material.name), material);
        }

        void OnPreprocessAnimation()
        {
            if (assetPath != ModelPath)
                return;

            var importer = (ModelImporter)assetImporter;
            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips)
            {
                clip.name = clip.takeName.Substring(clip.takeName.LastIndexOf('|') + 1);
                clip.loopTime = true;
            }
            importer.clipAnimations = clips.Where(clip => Clips.Contains(clip.name)).ToArray(); // without the rest pose
        }

        [MenuItem("PGK/Art/Build Hero")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            BuildMaterial();
            BuildSilhouetteMaterial();
            AssetDatabase.ImportAsset(ModelPath, ImportAssetOptions.ForceUpdate);
            BuildPrefab(BuildController());
            BuildSelectionRing();
            BuildOrderMarker();
            AssetDatabase.SaveAssets();
            Debug.Log("The hero and his markers are ready.");
        }

        static T Load<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            return asset != null ? asset : throw new InvalidOperationException("Missing " + path);
        }

        static Material MaterialAt(string path, string shader)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find(shader));
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = Shader.Find(shader);
            EditorUtility.SetDirty(material);
            return material;
        }

        static void BuildMaterial()
        {
            var material = MaterialAt(MaterialPath, "Universal Render Pipeline/Lit");
            var mask = Load<Texture2D>(HeroFolder + "Hero_Mask.png");
            material.SetTexture("_BaseMap", Load<Texture2D>(HeroFolder + "Hero_BaseColor.png"));
            material.SetTexture("_BumpMap", Load<Texture2D>(HeroFolder + "Hero_Normal.png"));
            material.SetTexture("_MetallicGlossMap", mask); // metallic in R, smoothness in A
            material.SetTexture("_OcclusionMap", mask); // occlusion in G
            material.SetFloat("_Smoothness", 1);
            material.SetFloat("_OcclusionStrength", 1);
            // A little of his own light: under trees and in the shadow of a house he stays brighter than what is around him.
            material.SetTexture("_EmissionMap", Load<Texture2D>(HeroFolder + "Hero_BaseColor.png"));
            material.SetColor("_EmissionColor", new Color(HeroGlow, HeroGlow, HeroGlow));
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            material.EnableKeyword("_EMISSION");
            material.EnableKeyword("_NORMALMAP");
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            material.EnableKeyword("_OCCLUSIONMAP");
        }

        /// <summary>Used by the two Render Objects features in PGK_Renderer.asset, which draw the covered hero.</summary>
        static void BuildSilhouetteMaterial()
        {
            var material = MaterialAt(SilhouettePath, "PGK/Hero Silhouette");
            ColorUtility.TryParseHtmlString("#2E9BF0F2", out var color); // stands out from snow, roofs and trees
            material.SetColor("_BaseColor", color);
            material.SetFloat("_MinCover", 0.6f);
        }

        static AnimatorController BuildController()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
                controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);

            foreach (var parameter in controller.parameters)
                controller.RemoveParameter(parameter);
            controller.AddParameter("Activity", AnimatorControllerParameterType.Int);
            controller.AddParameter(new AnimatorControllerParameter
            {
                name = "WorkSpeed", type = AnimatorControllerParameterType.Float, defaultFloat = 1
            });

            var machine = controller.layers[0].stateMachine;
            foreach (var transition in machine.anyStateTransitions)
                machine.RemoveAnyStateTransition(transition);
            foreach (var old in machine.states)
                machine.RemoveState(old.state);

            var clips = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<AnimationClip>().ToArray();
            machine.entryPosition = new Vector3(0, -60);
            machine.anyStatePosition = new Vector3(0, 120);
            for (var i = 0; i < Clips.Length; i++)
            {
                var state = machine.AddState(Clips[i], new Vector3(320, i * 60));
                state.motion = clips.FirstOrDefault(c => c.name == Clips[i])
                    ?? throw new InvalidOperationException("Hero.fbx has no animation " + Clips[i]);
                if (i >= 2)
                {
                    state.speedParameter = "WorkSpeed";
                    state.speedParameterActive = true;
                }

                var transition = machine.AddAnyStateTransition(state);
                transition.AddCondition(AnimatorConditionMode.Equals, i, "Activity");
                transition.hasExitTime = false;
                transition.hasFixedDuration = true;
                transition.duration = BlendSeconds;
                transition.canTransitionToSelf = false;
            }
            machine.defaultState = machine.states.First(s => s.state.name == Clips[0]).state;
            EditorUtility.SetDirty(controller);
            return controller;
        }

        static void BuildPrefab(AnimatorController controller)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(ModelPath));
                PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
                UnityEngine.Object.DestroyImmediate(instance);
            }

            using var scope = new PrefabUtility.EditPrefabContentsScope(PrefabPath);
            var root = scope.prefabContentsRoot;
            var animator = root.GetComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            var bones = root.GetComponentsInChildren<Transform>(true);
            Transform Find(string name) => bones.FirstOrDefault(t => t.name == name)
                ?? throw new InvalidOperationException("Hero.fbx has no " + name);

            Find("Worn_SatchelPack").gameObject.SetActive(false);
            foreach (var renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                renderer.updateWhenOffscreen = true; // keeps the bounds right when he leans far out with a tool
                renderer.gameObject.layer = LayerMask.NameToLayer("Hero"); // only this layer has a silhouette
            }

            var hand = Find("Hand_R");
            var socket = hand.Find("Socket_HandR");
            if (socket == null)
            {
                socket = new GameObject("Socket_HandR").transform;
                socket.SetParent(hand, false);
            }

            // The Y axis of the hand bone runs along the fingers and Z along the shaft, towards the thumb.
            // The shaft lies 11.5 cm from the wrist and 5.5 cm into the palm. The blade looks along the fingers.
            socket.SetLocalPositionAndRotation(new Vector3(0.055f, 0.115f, 0), Quaternion.LookRotation(Vector3.up, Vector3.forward));
        }

        static void BuildSelectionRing()
        {
            var material = MarkerMaterial("Selection");
            material.SetFloat("_Pulse", 0.03f);

            EditMarker("SelectionRing", root =>
            {
                var picture = root.transform.Find("Picture");
                if (picture == null)
                {
                    picture = new GameObject("Picture", typeof(MeshFilter), typeof(MeshRenderer)).transform;
                    picture.SetParent(root.transform, false);
                }
                picture.SetLocalPositionAndRotation(new Vector3(0, 0.03f, 0), Quaternion.Euler(90, 0, 0));
                picture.localScale = new Vector3(2 * MarkerSpread, 2 * MarkerSpread, 1); // the picture covers 2 x 2 m
                picture.GetComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
                SetUp(picture.GetComponent<MeshRenderer>(), material);
            });
        }

        static void BuildOrderMarker()
        {
            var material = MarkerMaterial("Order");

            EditMarker("OrderMarker", root =>
            {
                var particles = root.GetComponent<ParticleSystem>();
                if (particles == null)
                    particles = root.AddComponent<ParticleSystem>();
                particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

                var main = particles.main;
                main.duration = OrderMarkerSeconds;
                main.startLifetime = OrderMarkerSeconds;
                main.loop = false;
                main.playOnAwake = true;
                main.startSpeed = 0;
                main.startSize = 2.4f * MarkerSpread;
                main.startRotation = Mathf.PI / 4; // the arrows point along the edges of the player's screen
                main.maxParticles = 1;
                main.stopAction = ParticleSystemStopAction.Destroy;

                var emission = particles.emission;
                emission.rateOverTime = 0;
                emission.SetBursts(new[] { new ParticleSystem.Burst(0, 1) });
                var shape = particles.shape;
                shape.enabled = false;

                // the arrows jump to the target, bounce back a little and fade out
                var size = particles.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(
                    new Keyframe(0, 1), new Keyframe(0.30f, 0.55f), new Keyframe(0.50f, 0.68f), new Keyframe(1, 0.60f)));
                var color = particles.colorOverLifetime;
                color.enabled = true;
                var fade = new Gradient();
                fade.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[]
                {
                    new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.08f), new GradientAlphaKey(1, 0.65f), new GradientAlphaKey(0, 1)
                });
                color.color = fade;

                var renderer = root.GetComponent<ParticleSystemRenderer>();
                renderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
                renderer.maxParticleSize = 2; // never made smaller when the camera is close
                SetUp(renderer, material);
            });
        }

        static Material MarkerMaterial(string name)
        {
            var material = MaterialAt(MarkerFolder + "M_Marker" + name + ".mat", "PGK/Ground Marker");
            material.SetTexture("_BaseMap", Load<Texture2D>(MarkerFolder + "Marker_" + name + ".png"));
            material.SetFloat("_Spread", MarkerSpread);
            return material;
        }

        static void SetUp(Renderer renderer, Material material)
        {
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }

        static void EditMarker(string name, Action<GameObject> edit)
        {
            var path = MarkerFolder + name + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                var empty = new GameObject(name);
                PrefabUtility.SaveAsPrefabAsset(empty, path);
                UnityEngine.Object.DestroyImmediate(empty);
            }
            using var scope = new PrefabUtility.EditPrefabContentsScope(path);
            edit(scope.prefabContentsRoot);
        }
    }
}

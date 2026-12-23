using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Unity.Collections;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace PGK.Tests
{
    public class HeroVisualTests
    {
        private const string HeroFolder = "Assets/_Project/Art/Characters/Hero/";
        private const string MarkerFolder = "Assets/_Project/Art/Characters/Markers/";
        private const int TriangleLimit = 10000;
        private const float WalkSpeed = 4.5f;

        private GameObject hero;

        [SetUp]
        public void SetUp()
        {
            hero = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(HeroFolder + "HeroVisual.prefab"));
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(hero);

        [Test]
        public void HeroStandsOnGroundWithRightHeight()
        {
            Sample("Idle", 0f);
            Bounds bounds = PosedBounds();

            Assert.That(bounds.size.y, Is.EqualTo(1.8f).Within(0.03f), "height");
            Assert.That(bounds.min.y, Is.EqualTo(0f).Within(0.02f), "soles");
            Assert.That(bounds.center.x, Is.EqualTo(0f).Within(0.1f), "middle");
        }

        [Test]
        public void HeroFacesForward()
        {
            Sample("Idle", 0f);
            Vector3 right = Part("Hand_R").position;
            Vector3 left = Part("Hand_L").position;

            Assert.That(right.x, Is.GreaterThan(0.1f), "right hand");
            Assert.That(left.x, Is.LessThan(-0.1f), "left hand");
        }

        [Test]
        public void HeroFitsTriangleLimitWithSatchel()
        {
            long triangles = hero.GetComponentsInChildren<SkinnedMeshRenderer>(true).Sum(r => CountTriangles(r.sharedMesh));

            Assert.That(triangles, Is.InRange(1, TriangleLimit));
        }

        [Test]
        public void HeroHasNoScriptsAndNoMissingMaterials()
        {
            Assert.That(hero.GetComponentsInChildren<MonoBehaviour>(true), Is.Empty);
            foreach (Renderer renderer in hero.GetComponentsInChildren<Renderer>(true))
                Assert.That(renderer.sharedMaterials.Select(m => m != null ? m.name : "missing"), Is.All.EqualTo("M_Hero"), renderer.name);
        }

        [Test]
        public void SatchelIsHiddenUntilHeroFindsIt()
        {
            Transform satchel = Part("Worn_SatchelPack");
            Assert.That(satchel.gameObject.activeSelf, Is.False);

            satchel.gameObject.SetActive(true);
            Assert.That(satchel.GetComponentInChildren<Renderer>().bounds.size.y, Is.GreaterThan(0.2f), "visible when worn");
        }

        [Test]
        public void EveryActivityHasOwnLoopedAnimation()
        {
            Dictionary<int, AnimationClip> clips = ClipsByActivity();

            Assert.That(clips.Keys, Is.EquivalentTo(System.Enum.GetValues(typeof(HeroActivity)).Cast<HeroActivity>().Select(a => (int)a)));
            Assert.That(clips.Values.Distinct().Count(), Is.EqualTo(clips.Count), "each is different");
            foreach (KeyValuePair<int, AnimationClip> clip in clips)
            {
                Assert.That(clip.Value.name, Is.EqualTo(((HeroActivity)clip.Key).ToString()));
                Assert.That(clip.Value.isLooping, Is.True, clip.Value.name);
            }
        }

        [Test]
        public void TransitionsAreShortAndStartAtOnce()
        {
            foreach (AnimatorStateTransition transition in StateMachine().anyStateTransitions)
            {
                string name = transition.destinationState.name;
                Assert.That(transition.hasExitTime, Is.False, name);
                Assert.That(transition.hasFixedDuration, Is.True, name);
                Assert.That(transition.duration, Is.LessThanOrEqualTo(0.15f), name);
            }
        }

        [Test]
        public void WorkSpeedChangesOnlyWork()
        {
            AnimatorController controller = Controller();
            AnimatorControllerParameter speed = controller.parameters.Single(p => p.name == "WorkSpeed");
            Assert.That(speed.type, Is.EqualTo(AnimatorControllerParameterType.Float));
            Assert.That(speed.defaultFloat, Is.EqualTo(1f));

            foreach (ChildAnimatorState child in StateMachine().states)
            {
                bool isWork = child.state.name != "Idle" && child.state.name != "Walk";
                Assert.That(child.state.speedParameterActive && child.state.speedParameter == "WorkSpeed",
                    Is.EqualTo(isWork), child.state.name);
            }
        }

        [TestCase("Chop")]
        [TestCase("Mine")]
        [TestCase("Build")]
        public void BlowsTakeOneSecond(string activity)
        {
            Assert.That(Clip(activity).length, Is.EqualTo(1f).Within(0.02f));
        }

        [Test]
        public void LoopsCloseWithoutJump([Values] HeroActivity activity)
        {
            AnimationClip clip = Clip(activity.ToString());
            Dictionary<Transform, Vector3> start = Pose(clip, 0f);
            Dictionary<Transform, Vector3> end = Pose(clip, clip.length);

            foreach (Transform part in start.Keys)
                Assert.That(Vector3.Distance(start[part], end[part]), Is.LessThan(0.01f), $"{part.name} jumps");
        }

        [Test]
        public void ToolFollowsHand([Values] HeroActivity activity)
        {
            var tool = new GameObject("Tool").transform;
            tool.SetParent(Part("Socket_HandR"), false);
            Transform hand = Part("Hand_R");

            AnimationClip clip = Clip(activity.ToString());
            Pose(clip, 0f);
            Vector3 inHand = hand.InverseTransformPoint(tool.position);
            for (float time = 0f; time <= clip.length; time += 0.05f)
            {
                Pose(clip, time);
                Assert.That(Vector3.Distance(hand.InverseTransformPoint(tool.position), inHand), Is.LessThan(0.001f));
                Assert.That(Vector3.Distance(hand.position, tool.position), Is.LessThan(0.2f), "tool is at the hand");
            }
        }

        [Test]
        public void WalkingFeetDoNotSlide()
        {
            AnimationClip clip = Clip("Walk");
            foreach (string name in new[] { "Foot_L", "Foot_R" })
            {
                Transform foot = Part(name);
                float lowest = float.MaxValue;
                const float step = 1f / 60f;
                for (float time = 0f; time < clip.length; time += step)
                {
                    Pose(clip, time);
                    lowest = Mathf.Min(lowest, foot.position.y);
                }

                // While the foot is on the ground it has to move back as fast as the hero moves forward.
                float slide = 0f;
                int grounded = 0;
                for (float time = 0f; time < clip.length; time += step)
                {
                    Pose(clip, time);
                    Vector3 before = foot.position;
                    Pose(clip, (time + step) % clip.length);
                    if (before.y > lowest + 0.01f || foot.position.y > lowest + 0.01f)
                        continue;

                    slide += Mathf.Abs(foot.position.z - before.z + WalkSpeed * step);
                    grounded++;
                }

                Assert.That(grounded, Is.GreaterThan(0), name + " touches the ground");
                Assert.That(slide / grounded, Is.LessThan(0.02f), $"{name} slides in {grounded} frames");
            }
        }

        [TestCase("SelectionRing")]
        [TestCase("OrderMarker")]
        public void MarkerHasMaterialAndNoScripts(string marker)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MarkerFolder + marker + ".prefab");

            Assert.That(prefab.GetComponentsInChildren<MonoBehaviour>(true), Is.Empty);
            var renderer = prefab.GetComponentInChildren<Renderer>();
            Assert.That(renderer.sharedMaterial != null, Is.True);
            Assert.That(renderer.sharedMaterial.shader.name, Is.EqualTo("PGK/Ground Marker"));
            Assert.That(ShaderUtil.ShaderHasError(renderer.sharedMaterial.shader), Is.False);
        }

        private Transform Part(string name)
        {
            Transform part = hero.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
            Assert.That(part != null, Is.True, "no part called " + name);
            return part;
        }

        private void Sample(string clip, float time) => Clip(clip).SampleAnimation(hero, time);

        private Dictionary<Transform, Vector3> Pose(AnimationClip clip, float time)
        {
            clip.SampleAnimation(hero, time);
            return hero.GetComponentsInChildren<Transform>(true).ToDictionary(t => t, t => t.position);
        }

        private Bounds PosedBounds()
        {
            var points = new List<Vector3>();
            foreach (SkinnedMeshRenderer renderer in hero.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mesh = new Mesh();
                renderer.BakeMesh(mesh, true);
                using (Mesh.MeshDataArray data = MeshUtility.AcquireReadOnlyMeshData(mesh))
                using (var vertices = new NativeArray<Vector3>(data[0].vertexCount, Allocator.Temp))
                {
                    data[0].GetVertices(vertices);
                    points.AddRange(vertices.Select(renderer.transform.TransformPoint));
                }

                Object.DestroyImmediate(mesh);
            }

            var bounds = new Bounds(points[0], Vector3.zero);
            foreach (Vector3 point in points)
                bounds.Encapsulate(point);

            return bounds;
        }

        private static long CountTriangles(Mesh mesh) =>
            Enumerable.Range(0, mesh.subMeshCount).Sum(i => (long)mesh.GetIndexCount(i)) / 3;

        private static AnimatorController Controller() =>
            AssetDatabase.LoadAssetAtPath<AnimatorController>(HeroFolder + "Hero.controller");

        private static AnimatorStateMachine StateMachine() => Controller().layers[0].stateMachine;

        private static AnimationClip Clip(string name) =>
            StateMachine().states.Select(s => s.state.motion).OfType<AnimationClip>().Single(c => c.name == name);

        private static Dictionary<int, AnimationClip> ClipsByActivity() =>
            StateMachine().anyStateTransitions.ToDictionary(
                transition => (int)transition.conditions.Single(c => c.parameter == "Activity").threshold,
                transition => (AnimationClip)transition.destinationState.motion);
    }
}

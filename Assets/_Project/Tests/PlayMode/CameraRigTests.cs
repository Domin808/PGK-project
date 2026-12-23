using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace PGK.Tests
{
    /// <summary>Steers the camera with a keyboard and a mouse and checks what the player sees.</summary>
    public class CameraRigTests
    {
        private const string PrefabPath = "Assets/_Project/Prefabs/Cameras/CameraRig.prefab";
        private const float IslandRadius = 115f;

        private VirtualInput input;
        private GameObject ground;
        private GameObject target;
        private CameraRig rig;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            input = new VirtualInput();

            ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.layer = LayerMask.NameToLayer("Ground");
            ground.transform.localScale = Vector3.one * 40f;

            target = new GameObject("Target");
            rig = CreateRig();
            yield return null;
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            input.Dispose();
            Object.Destroy(rig.gameObject);
            Object.Destroy(ground);
            Object.Destroy(target);
        }

        [UnityTest]
        public IEnumerator KeysMoveViewInTheirDirectionOnScreen(
            [Values(Key.W, Key.S, Key.A, Key.D, Key.UpArrow, Key.DownArrow, Key.LeftArrow, Key.RightArrow)] Key key)
        {
            Vector3 start = LookPoint();
            Transform view = rig.Camera.transform;

            input.Hold(key);
            yield return new WaitForSeconds(0.3f);
            input.Hold();

            Vector3 onScreen = Quaternion.Inverse(view.rotation) * (LookPoint() - start);
            Vector2 expected = DirectionOf(key);
            Assert.That(LookPoint() - start, Has.Property("magnitude").GreaterThan(1f), "the view moved");
            Assert.That(Vector2.Angle(new Vector2(onScreen.x, onScreen.y), expected), Is.LessThan(1f), $"moved by {onScreen}");
        }

        [UnityTest]
        public IEnumerator ScreenEdgeMovesViewOnlyInActiveWindow()
        {
            var middleOfRightEdge = new Vector2(Screen.width - 3f, Screen.height * 0.5f);

            rig.SendMessage("OnApplicationFocus", false);
            input.MovePointer(middleOfRightEdge);
            yield return null;
            Vector3 start = LookPoint();
            yield return new WaitForSeconds(0.2f);
            Assert.That(Vector3.Distance(LookPoint(), start), Is.LessThan(0.01f), "another window is active");

            rig.SendMessage("OnApplicationFocus", true);
            yield return new WaitForSeconds(0.2f);
            Vector3 onScreen = Quaternion.Inverse(rig.Camera.transform.rotation) * (LookPoint() - start);
            Assert.That(onScreen.x, Is.GreaterThan(1f), "the game is active");
            Assert.That(onScreen.y, Is.EqualTo(0f).Within(0.01f));

            input.MovePointer(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
            yield return null;
            yield return null;
            start = LookPoint();
            yield return new WaitForSeconds(0.2f);
            Assert.That(Vector3.Distance(LookPoint(), start), Is.LessThan(0.01f), "the pointer left the edge");
        }

        [UnityTest]
        public IEnumerator WheelZoomsBetween14And45MetersAtFixedAngle()
        {
            Assert.That(Distance(), Is.EqualTo(26f).Within(0.05f), "start");

            float previous = Distance();
            for (int i = 0; i < 20; i++)
            {
                input.Scroll(-1f);
                yield return null;
                input.Scroll(0f);
                yield return null;
                Assert.That(Distance(), Is.InRange(previous - 0.001f, 45.001f), "zooming out");
                AssertAngle();
                previous = Distance();
            }

            yield return new WaitForSeconds(1f);
            Assert.That(Distance(), Is.EqualTo(45f).Within(0.05f), "farthest");

            input.Scroll(50f);
            yield return null;
            input.Scroll(0f);
            yield return new WaitForSeconds(1f);
            Assert.That(Distance(), Is.EqualTo(14f).Within(0.05f), "nearest");
            AssertAngle();
        }

        [UnityTest]
        public IEnumerator SpaceReturnsToTargetInTime([Values(5f, 110f)] float metersAway)
        {
            target.transform.position = new Vector3(metersAway, 0f, 0f);
            yield return null;

            input.Hold(Key.Space);
            yield return null;
            float pressed = Time.time;
            input.Hold();
            while (Vector3.Distance(LookPoint(), target.transform.position) > 0.05f && Time.time - pressed < 2f)
                yield return null;

            Assert.That(Time.time - pressed, Is.LessThanOrEqualTo(0.4f));
        }

        [UnityTest]
        public IEnumerator SpaceFindsTargetThatKeepsWalking()
        {
            target.transform.position = new Vector3(40f, 0f, 0f);
            input.Hold(Key.Space);
            float end = Time.time + 0.4f;
            while (Time.time < end)
            {
                target.transform.position += Vector3.forward * (4.5f * Time.deltaTime);
                yield return null;
            }

            Assert.That(Vector3.Distance(LookPoint(), target.transform.position), Is.LessThan(0.5f));
        }

        [UnityTest]
        public IEnumerator ViewStaysWithinIsland()
        {
            foreach (Key[] keys in new[] { new[] { Key.W }, new[] { Key.D }, new[] { Key.S, Key.A } })
            {
                input.Hold(keys);
                float end = Time.time + 6f;
                float farthest = 0f;
                while (Time.time < end)
                {
                    yield return null;
                    farthest = Mathf.Max(farthest, new Vector2(LookPoint().x, LookPoint().z).magnitude);
                }

                Assert.That(farthest, Is.InRange(IslandRadius - 5f, IslandRadius + 0.05f), string.Join("+", keys));
            }
        }

        [UnityTest]
        public IEnumerator TargetOutsideIslandDoesNotPullViewAfterIt()
        {
            target.transform.position = new Vector3(300f, 0f, 0f);
            input.Hold(Key.Space);
            yield return new WaitForSeconds(0.5f);

            Assert.That(LookPoint().x, Is.EqualTo(IslandRadius).Within(0.05f));
        }

        [UnityTest]
        public IEnumerator PausedCameraIgnoresInput()
        {
            Time.timeScale = 0f;
            Vector3 position = rig.Camera.transform.position;

            input.Hold(Key.W);
            input.Scroll(3f);
            yield return new WaitForSecondsRealtime(0.2f);
            input.Hold(Key.Space);
            yield return new WaitForSecondsRealtime(0.2f);
            input.Hold();
            input.Scroll(0f);
            yield return null;
            Assert.That(rig.Camera.transform.position, Is.EqualTo(position), "during the pause");

            Time.timeScale = 1f;
            yield return new WaitForSeconds(0.2f);
            Assert.That(rig.Camera.transform.position, Is.EqualTo(position), "after the pause");
        }

        [UnityTest]
        public IEnumerator NewRigWorksAfterOldOneIsGone()
        {
            Object.Destroy(rig.gameObject);
            yield return null;
            rig = CreateRig();
            yield return null;

            Vector3 start = LookPoint();
            input.Hold(Key.D);
            yield return new WaitForSeconds(0.2f);
            Assert.That(Vector3.Distance(LookPoint(), start), Is.GreaterThan(1f));
        }

        [UnityTest]
        public IEnumerator CameraStaysAboveSteepHill()
        {
            GameObject hill = GameObject.CreatePrimitive(PrimitiveType.Cube);
            hill.layer = LayerMask.NameToLayer("Ground");
            hill.transform.SetPositionAndRotation(new Vector3(-25f, 15f, -25f), Quaternion.Euler(0f, 45f, 0f));
            hill.transform.localScale = new Vector3(80f, 30f, 30f);
            Physics.SyncTransforms();

            foreach (Key[] keys in new[] { new[] { Key.S }, new[] { Key.W } })
            {
                input.Hold(keys);
                float end = Time.time + 4f;
                while (Time.time < end)
                {
                    yield return null;
                    Vector3 camera = rig.Camera.transform.position;
                    bool isHit = Physics.Raycast(new Vector3(camera.x, 200f, camera.z), Vector3.down, out RaycastHit hit);
                    Assert.That(isHit && camera.y < hit.point.y + 1f, Is.False, $"camera {camera} is inside the hill");
                    AssertAngle();
                }
            }

            Object.Destroy(hill);
        }

        private CameraRig CreateRig()
        {
            var created = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath)).GetComponent<CameraRig>();
            created.SetFocus(target.transform);
            return created;
        }

        private float Distance() => Vector3.Distance(rig.Camera.transform.position, rig.transform.position);

        /// <summary>Point of the flat ground in the middle of the screen.</summary>
        private Vector3 LookPoint()
        {
            Transform view = rig.Camera.transform;
            return view.position - view.forward * (view.position.y / view.forward.y);
        }

        private void AssertAngle()
        {
            Vector3 angles = rig.Camera.transform.eulerAngles;
            Assert.That(angles.x, Is.EqualTo(50f).Within(0.01f), "down");
            Assert.That(angles.y, Is.EqualTo(45f).Within(0.01f), "around");
            Assert.That(angles.z, Is.EqualTo(0f).Within(0.01f), "roll");
        }

        private static Vector2 DirectionOf(Key key)
        {
            switch (key)
            {
                case Key.W:
                case Key.UpArrow:
                    return Vector2.up;
                case Key.S:
                case Key.DownArrow:
                    return Vector2.down;
                case Key.A:
                case Key.LeftArrow:
                    return Vector2.left;
                default:
                    return Vector2.right;
            }
        }
    }
}

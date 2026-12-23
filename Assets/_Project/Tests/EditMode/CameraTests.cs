using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace PGK.Tests
{
    public class CameraTests
    {
        private const float Tolerance = 0.001f;
        private const float Pitch = 50f;
        private const float Yaw = 45f;
        private const float MinDistance = 14f;
        private const float MaxDistance = 45f;

        private static readonly Vector2 ScreenSize = new Vector2(1920f, 1080f);

        [TestCase(0f, 1f)]
        [TestCase(0f, -1f)]
        [TestCase(1f, 0f)]
        [TestCase(-1f, 0f)]
        public void PanFollowsDirectionOnScreen(float x, float y)
        {
            Vector3 movement = CameraMath.PanDirection(new Vector2(x, y), Yaw);

            Vector3 inView = Quaternion.Inverse(Quaternion.Euler(Pitch, Yaw, 0f)) * movement;
            Assert.That(movement.y, Is.EqualTo(0f).Within(Tolerance), "stays level");
            Assert.That(movement.magnitude, Is.EqualTo(1f).Within(Tolerance), "full speed");
            Assert.That(System.Math.Sign(System.Math.Round(inView.x, 3)), Is.EqualTo((int)x), "right on the screen");
            Assert.That(System.Math.Sign(System.Math.Round(inView.y, 3)), Is.EqualTo((int)y), "up on the screen");
        }

        [Test]
        public void PanUpGoesNorthEast()
        {
            Vector3 movement = CameraMath.PanDirection(Vector2.up, Yaw);

            Assert.That(movement.x, Is.EqualTo(movement.z).Within(Tolerance));
            Assert.That(movement.z, Is.GreaterThan(0f));
        }

        [Test]
        public void DiagonalPanIsNotFaster()
        {
            Vector3 movement = CameraMath.PanDirection(new Vector2(1f, 1f), Yaw);

            Assert.That(movement.magnitude, Is.EqualTo(1f).Within(Tolerance));
        }

        [Test]
        public void PanWithoutInputStands()
        {
            Assert.That(CameraMath.PanDirection(Vector2.zero, Yaw), Is.EqualTo(Vector3.zero));
        }

        [TestCase(0f, 540f, -1f, 0f)]
        [TestCase(12f, 540f, -1f, 0f)]
        [TestCase(13f, 540f, 0f, 0f)]
        [TestCase(1907f, 540f, 0f, 0f)]
        [TestCase(1908f, 540f, 1f, 0f)]
        [TestCase(1920f, 540f, 1f, 0f)]
        [TestCase(960f, 5f, 0f, -1f)]
        [TestCase(960f, 1075f, 0f, 1f)]
        [TestCase(5f, 1075f, -1f, 1f)]
        [TestCase(960f, 540f, 0f, 0f)]
        [TestCase(-1f, 540f, 0f, 0f)]
        [TestCase(1921f, 540f, 0f, 0f)]
        [TestCase(960f, -1f, 0f, 0f)]
        [TestCase(960f, 1081f, 0f, 0f)]
        public void ScreenEdgeGivesDirection(float pointerX, float pointerY, float expectedX, float expectedY)
        {
            Vector2 direction = CameraMath.EdgeDirection(new Vector2(pointerX, pointerY), ScreenSize, 12f);

            Assert.That(direction, Is.EqualTo(new Vector2(expectedX, expectedY)));
        }

        [TestCase(14f, 12f)]
        [TestCase(29.5f, 21f)]
        [TestCase(45f, 30f)]
        public void PanSpeedGrowsWithDistance(float distance, float expectedSpeed)
        {
            float speed = CameraMath.PanSpeed(distance, MinDistance, MaxDistance, 12f, 30f);

            Assert.That(speed, Is.EqualTo(expectedSpeed).Within(Tolerance));
        }

        [TestCase(26f, 1f, 23f)]
        [TestCase(26f, -1f, 29f)]
        [TestCase(26f, 0f, 26f)]
        [TestCase(15f, 1f, 14f)]
        [TestCase(26f, 100f, 14f)]
        [TestCase(26f, -100f, 45f)]
        public void WheelChangesDistanceWithinLimits(float distance, float scroll, float expectedDistance)
        {
            float zoomed = CameraMath.ZoomedDistance(distance, scroll, 3f, MinDistance, MaxDistance);

            Assert.That(zoomed, Is.EqualTo(expectedDistance).Within(Tolerance));
        }

        [Test]
        public void PointInsideCircleStays()
        {
            var point = new Vector3(60f, 7f, -80f);

            Assert.That(CameraMath.ClampToCircle(point, Vector2.zero, 115f), Is.EqualTo(point));
        }

        [Test]
        public void PointOutsideCircleReturnsToItsEdge()
        {
            Vector3 clamped = CameraMath.ClampToCircle(new Vector3(300f, 7f, -400f), Vector2.zero, 115f);

            Assert.That(clamped.x, Is.EqualTo(69f).Within(Tolerance));
            Assert.That(clamped.y, Is.EqualTo(7f), "height");
            Assert.That(clamped.z, Is.EqualTo(-92f).Within(Tolerance));
        }

        [Test]
        public void CircleCanHaveAnotherCenter()
        {
            Vector3 clamped = CameraMath.ClampToCircle(new Vector3(50f, 0f, 20f), new Vector2(10f, 20f), 15f);

            Assert.That(clamped, Is.EqualTo(new Vector3(25f, 0f, 20f)));
        }

        [Test]
        public void SmoothingReachesTargetWithoutOvershooting()
        {
            float value = 14f;
            for (int i = 0; i < 60; i++)
            {
                float next = CameraMath.Smooth(value, 45f, 0.08f, 1f / 60f);
                Assert.That(next, Is.GreaterThanOrEqualTo(value).And.LessThanOrEqualTo(45f));
                value = next;
            }

            Assert.That(value, Is.EqualTo(45f).Within(0.01f));
        }

        [Test]
        public void SmoothingDoesNotDependOnFrameRate()
        {
            float oneLongFrame = CameraMath.Smooth(14f, 45f, 0.08f, 0.1f);

            float shortFrames = 14f;
            for (int i = 0; i < 10; i++)
                shortFrames = CameraMath.Smooth(shortFrames, 45f, 0.08f, 0.01f);

            Assert.That(shortFrames, Is.EqualTo(oneLongFrame).Within(Tolerance));
        }

        [Test]
        public void PrefabHoldsMainCamera()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Cameras/CameraRig.prefab");
            Camera camera = prefab.GetComponent<CameraRig>().Camera;

            Assert.That(camera, Is.Not.Null);
            Assert.That(camera.CompareTag("MainCamera"), Is.True, "MainCamera tag");
            Assert.That(camera.fieldOfView, Is.EqualTo(35f));
            Assert.That(camera.transform.eulerAngles.x, Is.EqualTo(Pitch).Within(Tolerance));
            Assert.That(camera.transform.eulerAngles.y, Is.EqualTo(Yaw).Within(Tolerance));
        }
    }
}

using UnityEngine;

namespace PGK
{
    /// <summary>Camera rules that can be calculated without a scene.</summary>
    public static class CameraMath
    {
        /// <summary>
        /// Turns a direction on the screen (x right, y up) into a direction on the ground.
        /// The result is never longer than 1, so moving diagonally is not faster.
        /// </summary>
        public static Vector3 PanDirection(Vector2 screenDirection, float yaw)
        {
            Vector2 direction = Vector2.ClampMagnitude(screenDirection, 1f);
            return Quaternion.Euler(0f, yaw, 0f) * new Vector3(direction.x, 0f, direction.y);
        }

        /// <summary>
        /// Direction to pan in when the pointer is within the margin of a screen edge.
        /// A pointer outside the screen gives no direction.
        /// </summary>
        public static Vector2 EdgeDirection(Vector2 pointer, Vector2 screenSize, float margin)
        {
            bool isOutside = pointer.x < 0f || pointer.y < 0f
                || pointer.x > screenSize.x || pointer.y > screenSize.y;
            if (isOutside)
                return Vector2.zero;

            return new Vector2(
                EdgeAxis(pointer.x, screenSize.x, margin),
                EdgeAxis(pointer.y, screenSize.y, margin));
        }

        /// <summary>Pan speed grows evenly from the nearest to the farthest camera distance.</summary>
        public static float PanSpeed(float distance, float minDistance, float maxDistance, float nearSpeed, float farSpeed)
        {
            return Mathf.Lerp(nearSpeed, farSpeed, Mathf.InverseLerp(minDistance, maxDistance, distance));
        }

        /// <summary>Distance after turning the wheel. Scrolling up (positive) brings the camera closer.</summary>
        public static float ZoomedDistance(float distance, float scroll, float step, float minDistance, float maxDistance)
        {
            return Mathf.Clamp(distance - scroll * step, minDistance, maxDistance);
        }

        /// <summary>Moves a point back to the edge of the circle when it is outside. Height does not change.</summary>
        public static Vector3 ClampToCircle(Vector3 point, Vector2 center, float radius)
        {
            var offset = new Vector2(point.x - center.x, point.z - center.y);
            offset = Vector2.ClampMagnitude(offset, radius);
            return new Vector3(center.x + offset.x, point.y, center.y + offset.y);
        }

        /// <summary>
        /// Moves a value towards the target: fast at first, then slower. It never overshoots
        /// and takes the same time at any frame rate.
        /// </summary>
        public static float Smooth(float current, float target, float smoothTime, float deltaTime)
        {
            return Mathf.Lerp(current, target, 1f - Mathf.Exp(-deltaTime / smoothTime));
        }

        private static float EdgeAxis(float position, float size, float margin)
        {
            if (position <= margin)
                return -1f;

            return position >= size - margin ? 1f : 0f;
        }
    }
}

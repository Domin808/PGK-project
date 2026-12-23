using System;
using UnityEngine;
using UnityEngine.AI;

namespace PGK
{
    /// <summary>Looks at a place in the scene: is the ground good, is it free and can the hero come to work there.</summary>
    [Serializable]
    public class PlaceCheck
    {
        private const float SampleSpacing = 1f;
        private const float RayHeight = 100f;

        // Things that only touch the edge of the building do not stand in its way.
        private const float EdgeMargin = 0.05f;

        // The NavMesh keeps the hero half a metre away from walls. The rest is a margin for its uneven edges.
        private const float HeroClearance = 0.6f;
        private const float PathTolerance = 0.4f;

        [SerializeField] private GroundRules ground = new();
        [SerializeField] private LayerMask groundLayers;
        [SerializeField] private LayerMask waterLayers;
        [Tooltip("Anything solid on these layers blocks the place: trees, rocks, chests, buildings and the hero.")]
        [SerializeField] private LayerMask blockingLayers;

        // Not created here, because Unity does not allow it while the scene is loading.
        private NavMeshPath path;

        /// <param name="place">The middle of the building. Its height does not matter.</param>
        /// <param name="highest">Height of the highest point of the ground. Has no meaning when the ground is not good.</param>
        /// <returns>False when the ground is missing, too wet or too steep.</returns>
        public bool IsGroundGood(Vector3 place, Vector2 footprint, out float highest)
        {
            highest = float.NegativeInfinity;
            float lowest = float.PositiveInfinity;
            int columns = Mathf.Max(1, Mathf.CeilToInt(footprint.x / SampleSpacing));
            int rows = Mathf.Max(1, Mathf.CeilToInt(footprint.y / SampleSpacing));
            for (int column = 0; column <= columns; column++)
            {
                for (int row = 0; row <= rows; row++)
                {
                    var offset = new Vector3(
                        footprint.x * ((float)column / columns - 0.5f), 0f, footprint.y * ((float)row / rows - 0.5f));
                    if (!TryGetHeight(place + offset, groundLayers, out float height))
                    {
                        return false;
                    }

                    lowest = Mathf.Min(lowest, height);
                    highest = Mathf.Max(highest, height);
                }
            }

            float waterLevel = TryGetHeight(place, waterLayers, out float water) ? water : float.NegativeInfinity;
            return ground.Allow(lowest, highest, waterLevel);
        }

        /// <param name="place">The middle of the building at the level of its floor.</param>
        public bool IsTaken(Vector3 place, Vector2 footprint)
        {
            // Reaches two metres up and down, so it also finds low things standing where the ground drops.
            var halfSize = new Vector3(footprint.x / 2f - EdgeMargin, 2f, footprint.y / 2f - EdgeMargin);
            return Physics.CheckBox(place, halfSize, Quaternion.identity, blockingLayers, QueryTriggerInteraction.Ignore);
        }

        /// <summary>Can the hero walk up to at least one of the four walls?</summary>
        public bool IsReachable(Vector3 place, Vector2 footprint, Vector3 from)
        {
            float x = footprint.x / 2f + HeroClearance;
            float z = footprint.y / 2f + HeroClearance;
            return IsPathTo(place + new Vector3(0f, 0f, -z), from)
                || IsPathTo(place + new Vector3(0f, 0f, z), from)
                || IsPathTo(place + new Vector3(-x, 0f, 0f), from)
                || IsPathTo(place + new Vector3(x, 0f, 0f), from);
        }

        private bool IsPathTo(Vector3 spot, Vector3 from)
        {
            if (!TryGetHeight(spot, groundLayers, out spot.y)
                || !NavMesh.SamplePosition(spot, out NavMeshHit walkable, PathTolerance, NavMesh.AllAreas))
            {
                return false;
            }

            path ??= new NavMeshPath();
            return NavMesh.CalculatePath(from, walkable.position, NavMesh.AllAreas, path)
                && path.status == NavMeshPathStatus.PathComplete;
        }

        private static bool TryGetHeight(Vector3 point, LayerMask layers, out float height)
        {
            var ray = new Ray(point + Vector3.up * RayHeight, Vector3.down);
            bool isFound = Physics.Raycast(ray, out RaycastHit hit, 2f * RayHeight, layers, QueryTriggerInteraction.Ignore);
            height = hit.point.y;
            return isFound;
        }
    }
}

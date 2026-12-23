using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace PGK.EditorTools
{
    /// <summary>
    /// Looks for places on the island where a resource node may stand: on good ground, away from other things
    /// and where the hero can walk to. Uses <see cref="Random"/>, so a fixed seed gives the same places every time.
    /// </summary>
    public class NodeSpots
    {
        private const int TriesPerSpot = 3000;
        private const float RayHeight = 100f;

        // Distances, in metres.
        private const float StartAreaRadius = 42f;
        private const float StartClearance = 6f;
        private const float DecorationClearance = 1.5f;
        private const float MinSpacing = 2.2f;
        private const float BlockingSpacing = 3.2f;
        private const float ShorelineSpacing = 12f;
        private const float CliffClearance = 1.5f;
        private const float LakeClearance = 1f;
        private const float GroveSize = 22f;

        private const float MinHeightOverWater = 0.5f;
        private const float MaxSlope = 30f;
        private const float MinShoreDistance = 1.6f;
        private const float MaxShoreDistance = 3f;

        // How far from the spot the NavMesh may be. On the shore the hero must not need his whole reach.
        private const float WalkableTolerance = 0.5f;
        private const float ReachMargin = 0.3f;

        // An open place in the meadow, big enough for the first buildings.
        private static readonly Vector2 MeadowCenter = new(0f, -60f);
        private const float MeadowRadius = 15f;

        private readonly IslandLayout layout;
        private readonly IslandShape shape;
        private readonly IslandShape.Point point = new();
        private readonly List<Bounds> decorations;
        private readonly List<(ResourceNodeDefinition definition, Vector3 position)> taken = new();
        private readonly NavMeshPath path = new();
        private readonly Vector3 start;

        /// <summary>The NavMesh of the scene has to be ready.</summary>
        /// <param name="shape">Prepared with the same layout.</param>
        /// <param name="decorations">The parent of everything that only decorates the island.</param>
        public NodeSpots(IslandLayout layout, IslandShape shape, Transform decorations)
        {
            this.layout = layout;
            this.shape = shape;
            this.decorations = decorations.Cast<Transform>().Select(FlatBoundsOf).ToList();
            NavMesh.SamplePosition(layout.HeroSpawn, out NavMeshHit walkable, StartClearance, NavMesh.AllAreas);
            start = walkable.position;
        }

        /// <summary>Finds a place for one node and remembers that it is taken.</summary>
        /// <param name="isNearStart">Look only around the place where the game starts.</param>
        public bool TryTake(ResourceNodeDefinition definition, Biome biome, bool isNearStart, out Vector3 spot)
        {
            Vector2 center = isNearStart ? Flat(layout.HeroSpawn) : Vector2.zero;
            float radius = isNearStart ? StartAreaRadius : layout.Radius + MaxShoreDistance;
            for (int i = 0; i < TriesPerSpot; i++)
            {
                Vector2 position = center + Random.insideUnitCircle * radius;
                if (IsGood(definition, biome, position, out spot))
                {
                    taken.Add((definition, spot));
                    return true;
                }
            }

            spot = default;
            return false;
        }

        /// <summary>Finds the ground below or above the point.</summary>
        public static bool TryGetGround(Vector3 position, out RaycastHit hit)
        {
            var origin = new Vector3(position.x, RayHeight, position.z);
            return Physics.Raycast(origin, Vector3.down, out hit, 2f * RayHeight, LayerMask.GetMask("Ground"));
        }

        // The quick questions go first, because most of the picked places are wrong.
        private bool IsGood(ResourceNodeDefinition definition, Biome biome, Vector2 position, out Vector3 spot)
        {
            spot = IslandShape.ToWorld(position);
            if (layout.BiomeAt(spot) != biome || !IsFree(definition, position))
            {
                return false;
            }

            shape.Sample(position, point);
            return definition.Zone == ScatterZone.Shoreline
                ? IsGoodShore(definition, ref spot)
                : IsGoodLand(definition, position, ref spot);
        }

        private bool IsGoodLand(ResourceNodeDefinition definition, Vector2 position, ref Vector3 spot)
        {
            // Snow lies up to the edge of the cliff between the biomes, a little south of the snow line.
            bool isSnowyEdge = point.isAboveBorderCliff && layout.BiomeAt(spot) == Biome.Spring;
            bool isWild = point.trail <= 0f && point.lake < -LakeClearance && point.rim > CliffClearance;
            bool isOnBeach = point.beachEdge < 0f;
            if (!isWild || isSnowyEdge || (isOnBeach && definition.BlocksPath) || !IsInGrove(definition, position)
                || !TryGetGround(spot, out RaycastHit ground))
            {
                return false;
            }

            spot = ground.point;
            return spot.y >= layout.WaterLevel + MinHeightOverWater
                && Vector3.Angle(ground.normal, Vector3.up) <= MaxSlope
                && IsReachable(spot, WalkableTolerance);
        }

        private bool IsGoodShore(ResourceNodeDefinition definition, ref Vector3 spot)
        {
            spot.y = layout.WaterLevel;
            float shoreDistance = -point.coast;
            return !point.isRockyCoast
                && shoreDistance >= MinShoreDistance
                && shoreDistance <= MaxShoreDistance
                && IsReachable(spot, definition.InteractionRange - ReachMargin);
        }

        /// <summary>Every kind keeps to its own parts of the island, so it grows in groups with open places between them.</summary>
        private bool IsInGrove(ResourceNodeDefinition definition, Vector2 position)
        {
            int salt = 100 + Mathf.Abs(Animator.StringToHash(definition.Id) % 500);
            return shape.Noise(position, GroveSize, salt) > 0f;
        }

        private bool IsFree(ResourceNodeDefinition definition, Vector2 position)
        {
            if (Vector2.Distance(position, Flat(layout.HeroSpawn)) < StartClearance
                || Vector2.Distance(position, Flat(layout.ChestPosition)) < StartClearance
                || Vector2.Distance(position, MeadowCenter) < MeadowRadius)
            {
                return false;
            }

            Vector3 flatPosition = IslandShape.ToWorld(position);
            return taken.All(other => Vector2.Distance(position, Flat(other.position)) >= Spacing(definition, other.definition))
                && decorations.All(bounds => bounds.SqrDistance(flatPosition) >= DecorationClearance * DecorationClearance);
        }

        private bool IsReachable(Vector3 spot, float tolerance)
        {
            return NavMesh.SamplePosition(spot, out NavMeshHit walkable, tolerance, NavMesh.AllAreas)
                && NavMesh.CalculatePath(start, walkable.position, NavMesh.AllAreas, path)
                && path.status == NavMeshPathStatus.PathComplete;
        }

        // Between two trees or rocks the hero still has to squeeze through.
        private static float Spacing(ResourceNodeDefinition a, ResourceNodeDefinition b)
        {
            if (a.Zone == ScatterZone.Shoreline && b.Zone == ScatterZone.Shoreline)
            {
                return ShorelineSpacing;
            }

            return a.BlocksPath && b.BlocksPath ? BlockingSpacing : MinSpacing;
        }

        private static Bounds FlatBoundsOf(Transform decoration)
        {
            var bounds = new Bounds(decoration.position, Vector3.zero);
            foreach (Renderer part in decoration.GetComponentsInChildren<Renderer>())
            {
                bounds.Encapsulate(part.bounds);
            }

            bounds.center = new Vector3(bounds.center.x, 0f, bounds.center.z);
            return bounds;
        }

        private static Vector2 Flat(Vector3 position) => new(position.x, position.z);
    }
}

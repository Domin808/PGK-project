using System.Collections.Generic;
using UnityEngine;

namespace PGK.EditorTools
{
    /// <summary>
    /// A narrow edge of stone on top of every cliff. The camera never turns, so it cannot see cliffs that face away
    /// from it, and without the edge the ground would just seem to end there.
    /// </summary>
    public class CliffRims
    {
        private const float Width = 0.34f;
        private const float Overhang = 0.06f;
        private const float Thickness = 0.12f;
        private const float HeightAboveGround = 0.05f;

        // A lower step does not need a warning, and a short piece of rim looks like a lost plank.
        private const float LowestDrop = 0.6f;
        private const float SteepestRim = 0.9f;
        private const float ShortestRim = 8f;

        private readonly IslandShape shape;
        private readonly IslandTerrain terrain;

        public List<Vector3> Vertices { get; } = new();
        public List<Vector2> Uvs { get; } = new();
        public List<int> Indices { get; } = new();

        public CliffRims(IslandShape shape, IslandTerrain terrain)
        {
            this.shape = shape;
            this.terrain = terrain;

            List<(Vector3 start, Vector3 end, Vector2 inland)> edges = WithoutShortPieces(FindTopEdges());

            // Neighbouring edges share the direction in their common corner, so the rim has no gaps on bends.
            // Where it ends, it gets narrow.
            var inlandAt = new Dictionary<Vector3, Vector2>();
            var edgesAt = new Dictionary<Vector3, int>();
            foreach ((Vector3 start, Vector3 end, Vector2 inland) in edges)
            {
                foreach (Vector3 corner in new[] { start, end })
                {
                    inlandAt[corner] = inlandAt.GetValueOrDefault(corner) + inland;
                    edgesAt[corner] = edgesAt.GetValueOrDefault(corner) + 1;
                }
            }

            Vector2 InlandAt(Vector3 corner) => inlandAt[corner].normalized * (edgesAt[corner] > 1 ? 1f : 0.25f);
            foreach ((Vector3 start, Vector3 end, Vector2 _) in edges)
                AddStrip(start, InlandAt(start), end, InlandAt(end));
        }

        /// <summary>Leaves only edges that together make a line of a reasonable length.</summary>
        private static List<(Vector3 start, Vector3 end, Vector2 inland)> WithoutShortPieces(List<(Vector3 start, Vector3 end, Vector2 inland)> edges)
        {
            var next = new Dictionary<Vector3, Vector3>();
            Vector3 Root(Vector3 corner)
            {
                while (next.TryGetValue(corner, out Vector3 other))
                    corner = other;
                return corner;
            }

            foreach ((Vector3 start, Vector3 end, Vector2 _) in edges)
            {
                if (Root(start) != Root(end))
                    next[Root(start)] = Root(end);
            }

            var lengths = new Dictionary<Vector3, float>();
            foreach ((Vector3 start, Vector3 end, Vector2 _) in edges)
                lengths[Root(start)] = lengths.GetValueOrDefault(Root(start)) + Vector3.Distance(start, end);

            return edges.FindAll(edge => lengths[Root(edge.start)] >= ShortestRim);
        }

        /// <summary>Edges between ground the hero can walk on and rock that falls away from it.</summary>
        private List<(Vector3 start, Vector3 end, Vector2 inland)> FindTopEdges()
        {
            var open = new Dictionary<(Vector3, Vector3), IslandTerrain.Triangle>();
            var found = new List<(Vector3, Vector3, Vector2)>();
            foreach (IslandTerrain.Triangle triangle in terrain.Triangles)
            {
                foreach ((Vector3 from, Vector3 to) in new[] { (triangle.a, triangle.b), (triangle.b, triangle.c), (triangle.c, triangle.a) })
                {
                    // Both triangles go around clockwise, so the neighbour has the same edge the other way round.
                    if (!open.TryGetValue((to, from), out IslandTerrain.Triangle neighbour))
                    {
                        open[(from, to)] = triangle;
                        continue;
                    }

                    bool isRock = IslandColors.IsRock(triangle);
                    if (isRock == IslandColors.IsRock(neighbour))
                        continue;

                    IslandTerrain.Triangle rock = isRock ? triangle : neighbour;
                    IslandTerrain.Triangle ground = isRock ? neighbour : triangle;
                    float edgeHeight = Mathf.Min(from.y, to.y);
                    float drop = edgeHeight - Mathf.Min(rock.a.y, rock.b.y, rock.c.y);
                    var along = new Vector2(to.x - from.x, to.z - from.z);
                    bool isLevel = Mathf.Abs(to.y - from.y) < SteepestRim * along.magnitude;
                    if (drop < LowestDrop || !isLevel || ground.Center.y < 0.3f)
                        continue;

                    var inland = new Vector2(-along.y, along.x).normalized;
                    var toGround = new Vector2(ground.Center.x - from.x, ground.Center.z - from.z);
                    bool isOtherSide = Vector2.Dot(inland, toGround) < 0f;
                    found.Add(isOtherSide ? (to, from, -inland) : (from, to, inland));
                }
            }

            return found;
        }

        /// <summary>The ground is on the left when looking from the start to the end.</summary>
        private void AddStrip(Vector3 start, Vector2 startInland, Vector3 end, Vector2 endInland)
        {
            int first = Vertices.Count;
            Vertices.Add(Outer(start, startInland) + Vector3.down * Thickness);
            Vertices.Add(Outer(end, endInland) + Vector3.down * Thickness);
            Vertices.Add(Outer(start, startInland));
            Vertices.Add(Outer(end, endInland));
            Vertices.Add(Inner(start, startInland));
            Vertices.Add(Inner(end, endInland));

            bool isSnow = shape.Layout.BiomeAt((start + end) / 2f) == Biome.Snow;
            for (int i = 0; i < 6; i++)
                Uvs.Add(IslandColors.RimUv(isSnow));

            for (int row = 0; row < 2; row++)
            {
                int left = first + 2 * row;
                Indices.AddRange(new[] { left, left + 2, left + 1, left + 1, left + 2, left + 3 });
            }
        }

        private static Vector3 Outer(Vector3 corner, Vector2 inland) =>
            corner + new Vector3(-Overhang * inland.x, HeightAboveGround, -Overhang * inland.y);

        private Vector3 Inner(Vector3 corner, Vector2 inland)
        {
            Vector2 position = new Vector2(corner.x, corner.z) + Width * inland;
            float ground = terrain.TryGetGround(position, out float height, out _) ? height : corner.y;
            return new Vector3(position.x, ground + 0.4f * HeightAboveGround, position.y);
        }
    }
}

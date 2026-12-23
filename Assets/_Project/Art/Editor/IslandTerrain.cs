using System.Collections.Generic;
using UnityEngine;

namespace PGK.EditorTools
{
    /// <summary>
    /// The low-poly surface of the island. It starts as a square grid. Then the corners next to a sharp line
    /// (waterline, cliff edge, lake shore) move onto that line, so cliffs and shores are clean instead of jagged.
    /// Neighbouring triangles share their corners, so the surface cannot have holes.
    /// </summary>
    public class IslandTerrain
    {
        public struct Triangle
        {
            public Vector3 a;
            public Vector3 b;
            public Vector3 c;
            public Vector2Int cell;

            public Vector3 Center => (a + b + c) / 3f;
            public Vector3 Normal => Vector3.Cross(b - a, c - a).normalized;
            /// <summary>Difference between the highest and the lowest corner.</summary>
            public float Rise => Mathf.Max(a.y, b.y, c.y) - Mathf.Min(a.y, b.y, c.y);
            /// <summary>Angle from flat ground, in degrees.</summary>
            public float Slope => Vector3.Angle(Normal, Vector3.up);
        }

        private const int NotSnapped = -1;
        private static readonly Vector2Int[] Neighbours = { new(1, 0), new(0, 1), new(1, 1), new(1, -1) };

        private readonly IslandShape shape;
        private readonly int size;
        private readonly Vector2[] home;
        private readonly Vector2[] corners;
        private readonly float[] heights;
        private readonly float[] coast;
        private readonly float[][] lines;
        private readonly int[] snappedTo;
        private readonly IslandShape.Point point = new();
        private readonly Dictionary<Vector2Int, List<Triangle>> trianglesByCell = new();

        public List<Triangle> Triangles { get; } = new();

        /// <summary>Number of grid cells along one side.</summary>
        public int CellsPerSide => size - 1;

        public IslandTerrain(IslandShape shape)
        {
            this.shape = shape;
            size = Mathf.CeilToInt(2f * shape.Extent / shape.CellSize) + 1;
            home = new Vector2[size * size];
            corners = new Vector2[home.Length];
            heights = new float[home.Length];
            coast = new float[home.Length];
            lines = new float[home.Length][];
            snappedTo = new int[home.Length];

            PlaceCorners();
            SnapToLines();
            Untangle();
            BuildTriangles();
        }

        /// <summary>Finds the ground under a point of the map.</summary>
        public bool TryGetGround(Vector2 position, out float height, out float slope)
        {
            Vector2Int cell = CellAt(position);
            for (int y = cell.y - 1; y <= cell.y + 1; y++)
            {
                for (int x = cell.x - 1; x <= cell.x + 1; x++)
                {
                    if (!trianglesByCell.TryGetValue(new Vector2Int(x, y), out List<Triangle> triangles))
                        continue;

                    foreach (Triangle triangle in triangles)
                    {
                        if (!TryGetHeight(triangle, position, out height))
                            continue;

                        slope = triangle.Slope;
                        return true;
                    }
                }
            }

            height = 0f;
            slope = 0f;
            return false;
        }

        private void PlaceCorners()
        {
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int index = Index(x, y);
                    var jitter = new Vector2(shape.Hash(x, y, 1) - 0.5f, shape.Hash(x, y, 2) - 0.5f);
                    home[index] = (new Vector2(x, y) + 0.45f * jitter) * shape.CellSize - Vector2.one * shape.Extent;
                    MoveCorner(index, home[index]);
                    snappedTo[index] = NotSnapped;
                }
            }
        }

        private void MoveCorner(int index, Vector2 position)
        {
            corners[index] = position;
            shape.Sample(position, point);
            heights[index] = point.height + Unevenness(index);
            coast[index] = point.coast;
            lines[index] = point.lines.ToArray();
        }

        /// <summary>Small random bumps that give every triangle its own shade.</summary>
        private float Unevenness(int index)
        {
            if (point.lake > 0f)
                return 0f;

            float strength = point.beachEdge < 0f ? 0.045f : 0.07f;
            if (point.isCliffFace)
                strength = 0.35f;
            else if (Mathf.Abs(point.coast) < 3f)
                strength = 0.02f;

            return strength * (2f * shape.Hash(index, 0, 3) - 1f);
        }

        private void SnapToLines()
        {
            var targets = new Vector2[corners.Length];
            var distances = new float[corners.Length];
            int lineCount = lines[0].Length;
            for (int line = 0; line < lineCount; line++)
            {
                System.Array.Fill(distances, float.MaxValue);
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        foreach (Vector2Int step in Neighbours)
                        {
                            if (IsOnGrid(x + step.x, y + step.y))
                                FindCrossing(line, Index(x, y), Index(x + step.x, y + step.y), targets, distances);
                        }
                    }
                }

                for (int i = 0; i < corners.Length; i++)
                {
                    if (distances[i] == float.MaxValue)
                        continue;

                    MoveCorner(i, targets[i]);
                    snappedTo[i] = line;
                }
            }
        }

        /// <summary>When the line passes between two corners, asks the nearer one to move onto it.</summary>
        private void FindCrossing(int line, int first, int second, Vector2[] targets, float[] distances)
        {
            float start = lines[first][line];
            float end = lines[second][line];
            bool isCrossed = start < 0f != end < 0f && !float.IsNaN(start) && !float.IsNaN(end);
            if (!isCrossed || (snappedTo[first] == line) || (snappedTo[second] == line))
                return;

            float along = start / (start - end);
            int nearer = along <= 0.5f ? first : second;
            if (snappedTo[nearer] != NotSnapped)
                nearer = nearer == first ? second : first;
            if (snappedTo[nearer] != NotSnapped)
                return;

            Vector2 crossing = Vector2.Lerp(corners[first], corners[second], along);
            float limit = 0.75f * shape.CellSize;
            float distance = Vector2.Distance(crossing, corners[nearer]);
            if (distance < distances[nearer] && distance < limit)
            {
                distances[nearer] = distance;
                targets[nearer] = crossing;
            }
        }

        /// <summary>Moves corners back towards their place in the grid wherever a cell got folded.</summary>
        private void Untangle()
        {
            for (int pass = 0; pass < 6; pass++)
            {
                bool isTangled = false;
                for (int y = 0; y < size - 1; y++)
                {
                    for (int x = 0; x < size - 1; x++)
                    {
                        if (CanSplit(x, y, true) || CanSplit(x, y, false))
                            continue;

                        isTangled = true;
                        foreach (int index in new[] { Index(x, y), Index(x + 1, y), Index(x, y + 1), Index(x + 1, y + 1) })
                            MoveCorner(index, Vector2.Lerp(corners[index], home[index], 0.4f));
                    }
                }

                if (!isTangled)
                    return;
            }
        }

        private void BuildTriangles()
        {
            for (int y = 0; y < size - 1; y++)
            {
                for (int x = 0; x < size - 1; x++)
                {
                    int southWest = Index(x, y);
                    int southEast = Index(x + 1, y);
                    int northWest = Index(x, y + 1);
                    int northEast = Index(x + 1, y + 1);
                    float farthest = -shape.SeabedWidth;
                    if (coast[southWest] < farthest && coast[southEast] < farthest && coast[northWest] < farthest && coast[northEast] < farthest)
                        continue;

                    var cell = new Vector2Int(x, y);
                    if (SplitsNorthEast(x, y))
                    {
                        AddTriangle(cell, southWest, northWest, northEast);
                        AddTriangle(cell, southWest, northEast, southEast);
                    }
                    else
                    {
                        AddTriangle(cell, southWest, northWest, southEast);
                        AddTriangle(cell, southEast, northWest, northEast);
                    }
                }
            }
        }

        /// <summary>Chooses the diagonal of a cell. True for the one from the south-west to the north-east corner.</summary>
        private bool SplitsNorthEast(int x, int y)
        {
            if (!CanSplit(x, y, true))
                return false;
            if (!CanSplit(x, y, false))
                return true;

            int southWest = Index(x, y);
            int southEast = Index(x + 1, y);
            int northWest = Index(x, y + 1);
            int northEast = Index(x + 1, y + 1);

            // A sharp line should run along the diagonal, not across it.
            bool isFirstOnLine = snappedTo[southWest] != NotSnapped && snappedTo[southWest] == snappedTo[northEast];
            bool isSecondOnLine = snappedTo[southEast] != NotSnapped && snappedTo[southEast] == snappedTo[northWest];
            if (isFirstOnLine != isSecondOnLine)
                return isFirstOnLine;

            float first = Mathf.Abs(heights[southWest] - heights[northEast]);
            float second = Mathf.Abs(heights[southEast] - heights[northWest]);
            return Mathf.Abs(first - second) > 0.3f ? first < second : shape.Hash(x, y, 4) < 0.5f;
        }

        /// <summary>Both triangles made by the diagonal have to face up and must not be needles.</summary>
        private bool CanSplit(int x, int y, bool northEastDiagonal)
        {
            Vector2 southWest = corners[Index(x, y)];
            Vector2 southEast = corners[Index(x + 1, y)];
            Vector2 northWest = corners[Index(x, y + 1)];
            Vector2 northEast = corners[Index(x + 1, y + 1)];
            float smallest = 0.06f * shape.CellSize * shape.CellSize;
            return northEastDiagonal
                ? Area(southWest, northWest, northEast) > smallest && Area(southWest, northEast, southEast) > smallest
                : Area(southWest, northWest, southEast) > smallest && Area(southEast, northWest, northEast) > smallest;
        }

        private void AddTriangle(Vector2Int cell, int a, int b, int c)
        {
            var triangle = new Triangle { a = Corner(a), b = Corner(b), c = Corner(c), cell = cell };
            Triangles.Add(triangle);

            if (!trianglesByCell.TryGetValue(cell, out List<Triangle> triangles))
                trianglesByCell.Add(cell, triangles = new List<Triangle>());
            triangles.Add(triangle);
        }

        private Vector3 Corner(int index) => new(corners[index].x, heights[index], corners[index].y);

        private int Index(int x, int y) => y * size + x;

        private bool IsOnGrid(int x, int y) => x >= 0 && y >= 0 && x < size && y < size;

        private Vector2Int CellAt(Vector2 position)
        {
            Vector2 cell = (position + Vector2.one * shape.Extent) / shape.CellSize;
            return new Vector2Int(Mathf.FloorToInt(cell.x), Mathf.FloorToInt(cell.y));
        }

        /// <summary>Area of a clockwise triangle. Negative when it is counter-clockwise.</summary>
        private static float Area(Vector2 a, Vector2 b, Vector2 c) =>
            0.5f * ((b.y - a.y) * (c.x - a.x) - (b.x - a.x) * (c.y - a.y));

        private static bool TryGetHeight(Triangle triangle, Vector2 position, out float height)
        {
            var a = new Vector2(triangle.a.x, triangle.a.z);
            var b = new Vector2(triangle.b.x, triangle.b.z);
            var c = new Vector2(triangle.c.x, triangle.c.z);
            float area = Area(a, b, c);
            float weightA = Area(position, b, c) / area;
            float weightB = Area(a, position, c) / area;
            float weightC = 1f - weightA - weightB;
            height = weightA * triangle.a.y + weightB * triangle.b.y + weightC * triangle.c.y;
            return weightA >= -0.001f && weightB >= -0.001f && weightC >= -0.001f;
        }
    }
}

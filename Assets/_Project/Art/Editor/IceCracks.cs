using System.Collections.Generic;
using UnityEngine;

namespace PGK.EditorTools
{
    /// <summary>
    /// Pale cracks lying on the lake. Without them the ice looks like open water from the game camera.
    /// </summary>
    public class IceCracks
    {
        private const float HeightAboveIce = 0.02f;
        private const float StepLength = 1.7f;
        private const float MiddleWidth = 0.26f;
        private const float TipWidth = 0.07f;
        private const int MainCracks = 5;

        private readonly IslandShape shape;
        private readonly IslandShape.Point point = new();
        private int randomIndex;

        public List<Vector3> Vertices { get; } = new();
        public List<int> Indices { get; } = new();

        public IceCracks(IslandShape shape)
        {
            this.shape = shape;
            for (int i = 0; i < MainCracks; i++)
            {
                Vector2 start = shape.LakeCenter + 7f * new Vector2(Random(-1f, 1f), Random(-1f, 1f));
                float direction = 180f * i / MainCracks + Random(-20f, 20f);
                AddCrack(start, direction, 14, true);
                AddCrack(start, direction + 180f + Random(-25f, 25f), 14, true);
            }
        }

        private void AddCrack(Vector2 position, float direction, int steps, bool hasBranches)
        {
            var path = new List<Vector2> { position };
            for (int i = 0; i < steps; i++)
            {
                direction += Random(-32f, 32f);
                position += StepLength * new Vector2(Mathf.Sin(direction * Mathf.Deg2Rad), Mathf.Cos(direction * Mathf.Deg2Rad));
                shape.Sample(position, point);
                if (point.lake < 0.8f)
                    break;

                path.Add(position);
                if (hasBranches && Random(0f, 1f) < 0.3f)
                    AddCrack(position, direction + (Random(0f, 1f) < 0.5f ? 50f : -50f), 3, false);
            }

            if (path.Count > 1)
                AddStrip(path, hasBranches ? MiddleWidth : 0.6f * MiddleWidth);
        }

        private void AddStrip(List<Vector2> path, float width)
        {
            for (int i = 0; i < path.Count; i++)
            {
                Vector2 along = path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)];
                Vector2 side = 0.5f * Mathf.Lerp(width, TipWidth, i / (path.Count - 1f)) * new Vector2(-along.y, along.x).normalized;
                Vertices.Add(ToIce(path[i] + side));
                Vertices.Add(ToIce(path[i] - side));
                if (i == 0)
                    continue;

                int left = Vertices.Count - 4;
                Indices.AddRange(new[] { left, left + 2, left + 1, left + 1, left + 2, left + 3 });
            }
        }

        private Vector3 ToIce(Vector2 position) => new(position.x, shape.IceHeight + HeightAboveIce, position.y);

        private float Random(float min, float max) => Mathf.Lerp(min, max, shape.Hash(randomIndex++, 0, 60));
    }
}

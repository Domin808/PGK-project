using System;
using System.Collections.Generic;
using UnityEngine;

namespace PGK.EditorTools
{
    /// <summary>
    /// Describes the landforms of the island and calculates the height of any point.
    /// All directions are compass angles: 0 is north (+Z), 90 is east (+X), 180 is south.
    /// </summary>
    [CreateAssetMenu(menuName = "PGK/Island Shape", fileName = "IslandShape")]
    public class IslandShape : ScriptableObject
    {
        /// <summary>A bend of the coast. Positive depth cuts into the land, negative pushes it out.</summary>
        [Serializable]
        public struct Bay
        {
            public float direction;
            public float halfWidth;
            public float depth;
        }

        /// <summary>A range of directions, clockwise.</summary>
        [Serializable]
        public struct Sector
        {
            public float from;
            public float to;
            [Tooltip("Length of a walkable slope at the clockwise end of a rocky coast. 0 means a steep wall.")]
            public float rampAtEnd;
        }

        /// <summary>A walkable ramp through the cliff between the biomes.</summary>
        [Serializable]
        public struct Pass
        {
            public float x;
            public float halfWidth;
        }

        /// <summary>A flat-topped landform: a cliff in the given sector and a gentle slope on the other sides.</summary>
        [Serializable]
        public struct Mesa
        {
            public string name;
            public Vector2 center;
            [Tooltip("Radius of the flat top.")]
            public float radius;
            public float height;
            [Tooltip("Length of the walkable slope outside the cliff sector. 0 means cliffs all around.")]
            public float slopeLength;
            public Sector cliffs;
            [Tooltip("How uneven the outline is, as a part of the radius.")]
            [Range(0f, 0.5f)] public float roughness;
            [Tooltip("Rise of the top towards the middle, in metres per metre.")]
            [Range(0f, 1f)] public float topSlope;

            public Mesa(string name, float x, float z, float radius, float height, float slopeLength = 0f,
                float cliffFrom = 0f, float cliffTo = 360f, float roughness = 0.2f, float topSlope = 0f)
            {
                this.name = name;
                center = new Vector2(x, z);
                this.radius = radius;
                this.height = height;
                this.slopeLength = slopeLength;
                cliffs = new Sector { from = cliffFrom, to = cliffTo };
                this.roughness = roughness;
                this.topSlope = topSlope;
            }
        }

        /// <summary>Everything the mesh, the colours and the decorations need to know about one point.</summary>
        public class Point
        {
            public float height;
            /// <summary>Distance from the waterline. Positive on land.</summary>
            public float coast;
            /// <summary>Distance from the inner edge of the wet strip. Negative where waves reach. NaN under a cliff.</summary>
            public float wetEdge;
            /// <summary>Distance from the inner edge of the beach. Negative on the beach.</summary>
            public float beachEdge;
            /// <summary>0 where the coast is a beach, 1 where it is a cliff.</summary>
            public float coastCliff;
            public bool isRockyCoast;
            /// <summary>Distance from the lake shore. Positive on the ice.</summary>
            public float lake;
            /// <summary>1 in the middle of a pass between the biomes, 0 outside.</summary>
            public float pass;
            /// <summary>Distance from the nearest cliff edge, measured on the high side.</summary>
            public float rim;
            /// <summary>1 on the bare trail that leads through a pass, 0 outside.</summary>
            public float trail;
            /// <summary>The point is on top of the cliff between the biomes, so it is snowy up to the very edge.</summary>
            public bool isAboveBorderCliff;
            /// <summary>The point lies on the face of a cliff.</summary>
            public bool isCliffFace;
            /// <summary>
            /// Values that are zero on a line worth keeping sharp, such as the waterline or a cliff edge.
            /// NaN where the line does not exist.
            /// </summary>
            public readonly List<float> lines = new();
        }

        private const float CliffSteepness = 2f; // metres up per metre: about 63 degrees
        private const float LowestCliff = 1f;
        private const float HeadlandWallLength = 2.6f;
        private const int CoastSegments = 720;
        private const float TrailHalfWidth = 5.5f;
        private const float WetWidth = 2.2f;

        [Header("Mesh")]
        [SerializeField] private int seed = 7;
        [SerializeField, Range(1f, 4f)] private float cellSize = 1.3f;
        [SerializeField, Range(1, 8)] private int chunksPerSide = 4;

        [Header("Coast")]
        [SerializeField] private float coastRadius = 104.5f;
        [SerializeField] private float coastRoughness = 3f;
        [SerializeField] private float beachWidth = 19f;
        [Tooltip("Width of the beach outside the south coast.")]
        [SerializeField] private float narrowBeachWidth = 7f;
        [SerializeField] private float seabedDepth = 6f;
        [SerializeField] private List<Bay> bays = new()
        {
            new Bay { direction = 180f, halfWidth = 30f, depth = -3f },
            new Bay { direction = 238f, halfWidth = 13f, depth = 16f },
            new Bay { direction = 111f, halfWidth = 12f, depth = 13f },
            new Bay { direction = 77f, halfWidth = 9f, depth = 8f },
            new Bay { direction = 353f, halfWidth = 13f, depth = 9f },
        };
        [SerializeField] private List<Sector> coastCliffs = new()
        {
            new Sector { from = 262f, to = 334f, rampAtEnd = 24f },
            new Sector { from = 10f, to = 60f },
            new Sector { from = 131f, to = 146f },
            new Sector { from = 206f, to = 222f },
        };

        [Header("Spring, south")]
        [SerializeField] private float meadowHeight = 2.2f;
        [SerializeField] private List<Mesa> hills = new()
        {
            new Mesa("West hill", -58f, -28f, 8f, 7.5f, 21f, 155f, 300f, 0.12f),
            new Mesa("East hill", 52f, -24f, 7f, 7f, 19f, 150f, 290f, 0.12f),
            new Mesa("West headland", -53f, -75f, 7f, 4f, 13f, 135f, 275f, 0.12f),
            new Mesa("East headland", 62f, -70f, 7f, 4f, 13f, 120f, 250f, 0.12f),
            new Mesa("Knoll", 13f, -21f, 5f, 3.6f, 11f, 140f, 280f, 0.12f),
            new Mesa("Boulder west", -27f, -36f, 2.2f, 2.6f, roughness: 0.35f, topSlope: 0.25f),
            new Mesa("Boulder west small", -24f, -38.5f, 1.4f, 1.5f, roughness: 0.35f, topSlope: 0.25f),
            new Mesa("Boulder east", 36f, -46f, 2.6f, 3f, roughness: 0.35f, topSlope: 0.25f),
        };

        [Header("Snow, north")]
        [SerializeField] private float snowHeight = 8f;
        [Tooltip("The cliff between the biomes starts this far south of the snow line.")]
        [SerializeField] private float cliffOffset = 4f;
        [SerializeField] private float rampLength = 17f;
        [SerializeField] private List<Pass> passes = new()
        {
            new Pass { x = -30f, halfWidth = 6.5f },
            new Pass { x = 38f, halfWidth = 6.5f },
            new Pass { x = 90f, halfWidth = 26f },
        };
        [SerializeField] private Vector2 lakeCenter = new(-36f, 40f);
        [SerializeField] private Vector2 lakeRadii = new(18f, 13f);
        [SerializeField] private float lakeDirection = 115f;
        [SerializeField] private float iceDepth = 0.9f;
        [SerializeField] private List<Mesa> rocks = new()
        {
            new Mesa("Mountain foot", 45f, 71f, 27f, 4f, roughness: 0.22f, topSlope: 0.08f),
            new Mesa("Mountain west spur", 20f, 68f, 8f, 4f, roughness: 0.3f, topSlope: 0.15f),
            new Mesa("Mountain south spur", 52f, 47f, 7.5f, 3.6f, roughness: 0.3f, topSlope: 0.15f),
            new Mesa("Mountain shoulder", 47f, 75f, 19f, 4.2f, roughness: 0.28f, topSlope: 0.08f),
            new Mesa("Mountain ridge", 40f, 70f, 12f, 3.8f, roughness: 0.3f, topSlope: 0.1f),
            new Mesa("Mountain crest", 42f, 72f, 6f, 2.6f, roughness: 0.3f, topSlope: 0.15f),
            new Mesa("Mountain peak", 43.5f, 73.5f, 1.8f, 2.5f, roughness: 0.2f, topSlope: 0.5f),
            new Mesa("Outcrop lake", -58f, 52f, 4f, 3.6f, roughness: 0.35f, topSlope: 0.25f),
            new Mesa("Outcrop lake small", -53.5f, 56f, 2f, 1.9f, roughness: 0.35f, topSlope: 0.25f),
            new Mesa("Outcrop west", -66f, 24f, 4.5f, 3.2f, roughness: 0.35f, topSlope: 0.25f),
            new Mesa("Outcrop middle", -6f, 29f, 3.2f, 3f, roughness: 0.35f, topSlope: 0.25f),
            new Mesa("Outcrop middle small", -2f, 32f, 1.8f, 1.7f, roughness: 0.35f, topSlope: 0.25f),
            new Mesa("Outcrop north", -12f, 62f, 4.2f, 4f, roughness: 0.35f, topSlope: 0.25f),
            new Mesa("Outcrop north small", -17f, 58f, 2.4f, 2f, roughness: 0.35f, topSlope: 0.25f),
            new Mesa("Outcrop east", 60f, 28f, 3.2f, 2.8f, roughness: 0.35f, topSlope: 0.25f),
        };

        [Header("Decorations")]
        [SerializeField] private Vector2 wreckPosition = new(9.5f, -99.5f);
        [SerializeField] private float wreckDirection = -105f;
        [Tooltip("Planks and barrels washed ashore.")]
        [SerializeField] private List<Vector2> debris = new() { new(-7f, -101f), new(-22f, -94f), new(24f, -95f) };
        [SerializeField, Min(0)] private int bushCount = 46;
        [SerializeField, Min(0)] private int flowerCount = 60;
        [SerializeField, Min(0)] private int snowPileCount = 44;
        [SerializeField, Min(0)] private int iceCount = 20;

        private IslandLayout layout;
        private Vector2[] coastline;

        public int Seed => seed;
        public float CellSize => cellSize;
        public int ChunksPerSide => chunksPerSide;
        public IslandLayout Layout => layout;
        public Vector2 LakeCenter => lakeCenter;
        public float IceHeight => layout.WaterLevel + snowHeight - iceDepth;
        public Vector2 WreckPosition => wreckPosition;
        public float WreckDirection => wreckDirection;
        public IReadOnlyList<Vector2> Debris => debris;
        public int BushCount => bushCount;
        public int FlowerCount => flowerCount;
        public int SnowPileCount => snowPileCount;
        public int IceCount => iceCount;

        /// <summary>The terrain reaches this far from the middle, including the seabed around the coast.</summary>
        public float Extent => layout.Radius + SeabedWidth;

        /// <summary>Beyond this distance from the coast there is only deep water, so the terrain ends.</summary>
        public float SeabedWidth => 15f;

        /// <summary>Must be called before the first <see cref="Sample"/> and after every change of the settings.</summary>
        public void Prepare(IslandLayout islandLayout)
        {
            layout = islandLayout;
            coastline = new Vector2[CoastSegments];
            for (int i = 0; i < CoastSegments; i++)
            {
                float direction = i * 360f / CoastSegments;
                coastline[i] = ToDirection(direction) * CoastRadiusAt(direction);
            }
        }

        public void Sample(Vector2 position, Point point)
        {
            point.lines.Clear();
            point.rim = float.MaxValue;
            point.isCliffFace = false;

            float direction = DirectionOf(position);
            point.coast = DistanceFromCoast(position, direction);
            float headland = DistanceIntoCoastCliffs(position, direction, out float wallLength);
            point.coastCliff = Mathf.Clamp01(headland / wallLength + 0.5f);
            point.isRockyCoast = point.coastCliff > (wallLength > HeadlandWallLength ? 0.1f : 0.5f);
            point.beachEdge = point.coast - BeachWidthAt(position, direction);
            point.lines.Add(point.coast);
            point.wetEdge = !point.isRockyCoast ? point.coast - WetWidth - 0.7f * Noise(position, 5f, 12) : float.NaN;
            point.lines.Add(point.wetEdge);

            // The wall between a headland and the beach next to it.
            bool isNearCoast = point.coast > 0f && point.coast < 22f;
            point.lines.Add(isNearCoast ? headland - 0.5f * wallLength : float.NaN);
            point.lines.Add(isNearCoast ? headland + 0.5f * wallLength : float.NaN);

            float inland = InlandHeight(position, point, out float hill);
            point.height = ShapeCoast(inland, hill, point) + layout.WaterLevel;

            bool hasBeachLine = !point.isRockyCoast && layout.BiomeAt(ToWorld(position)) == Biome.Spring;
            point.lines.Add(hasBeachLine ? point.beachEdge : float.NaN);
        }

        /// <summary>Smooth noise from -1 to 1.</summary>
        public float Noise(Vector2 position, float wavelength, int salt)
        {
            float offset = 37.7f * salt + 11.3f * seed;
            float value = Mathf.PerlinNoise(position.x / wavelength + 500.5f + offset, position.y / wavelength + 700.5f - offset);
            return Mathf.Clamp(value * 2f - 1f, -1f, 1f);
        }

        /// <summary>A number from 0 to 1 that looks random but is always the same for the same arguments.</summary>
        public float Hash(int x, int y, int salt)
        {
            unchecked
            {
                uint hash = (uint)(x * 374761393 + y * 668265263 + salt * 1274126177 + seed * 974711);
                hash = (hash ^ (hash >> 13)) * 1274126177u;
                hash = (hash ^ (hash >> 16)) * 2246822519u;
                hash ^= hash >> 15;
                return (hash & 0xFFFFFF) / (float)0x1000000;
            }
        }

        public static Vector3 ToWorld(Vector2 position) => new(position.x, 0f, position.y);

        /// <summary>Height without the influence of the sea. Hills, rocks and the mountain are returned separately.</summary>
        private float InlandHeight(Vector2 position, Point point, out float hill)
        {
            float spring = meadowHeight + 1f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-45f, -8f, position.y))
                + 0.3f * Noise(position, 19f, 1);
            hill = 0f;
            foreach (Mesa mesa in hills)
                hill += MesaHeight(mesa, position, point);

            float snow = snowHeight + 0.7f * Noise(position, 27f, 2) + 0.25f * Noise(position, 11f, 3);
            float north = CrossBorder(position, spring, snow, point);
            hill *= 1f - north;
            foreach (Mesa rock in rocks)
                hill += MesaHeight(rock, position, point);

            return FreezeLake(position, Mathf.Lerp(spring, snow, north), point);
        }

        /// <summary>
        /// Joins both biomes with a cliff, or with a ramp in a pass. Returns 0 on the spring side, 1 on the snow side.
        /// </summary>
        private float CrossBorder(Vector2 position, float spring, float snow, Point point)
        {
            float border = SnowLineAt(position.x);
            float edge = border - cliffOffset
                + 1.6f * Noise(new Vector2(position.x, 0f), 9f, 4) + 0.6f * Noise(position, 4f, 5);
            float north = position.y - edge;
            float cliffLength = Mathf.Max(1f, (snow - spring) / CliffSteepness);

            float pass = 0f;
            foreach (Pass way in passes)
            {
                float beside = Mathf.Abs(position.x - way.x) - way.halfWidth;
                pass = Mathf.Max(pass, 1f - Mathf.Clamp01(beside / 1.8f));
            }

            float ramp = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.45f * rampLength, 0.55f * rampLength, north));
            float cliff = Mathf.Clamp01(north / cliffLength);
            bool isPass = pass > 0.5f;

            point.pass = Mathf.Abs(north) < 0.75f * rampLength ? pass : 0f;
            point.trail = isPass ? TrailAt(position, position.y - border) : 0f;
            point.isAboveBorderCliff = !isPass && north >= cliffLength;
            point.lines.Add(isPass ? position.y - border : north);
            point.lines.Add(isPass ? float.NaN : north - cliffLength);
            if (!isPass)
                AddCliff(point, north - cliffLength, cliffLength);

            return Mathf.Lerp(cliff, ramp, pass);
        }

        private float TrailAt(Vector2 position, float northOfBorder)
        {
            float aside = float.MaxValue;
            foreach (Pass way in passes)
                aside = Mathf.Min(aside, Mathf.Abs(position.x - way.x));

            float uneven = 0.35f * Noise(position, 6f, 13) + 0.2f * Noise(position, 2.5f, 14);
            float across = 1f - aside / TrailHalfWidth;
            float along = 1f - Mathf.Abs(northOfBorder + 3f) / 9f;
            return Mathf.Clamp01(2f * (Mathf.Min(across, along) + uneven));
        }

        /// <summary>Finds the snow line with the shared biome function, so the terrain always agrees with it.</summary>
        private float SnowLineAt(float x)
        {
            float south = -2f * layout.Radius;
            float north = 2f * layout.Radius;
            for (int i = 0; i < 20; i++)
            {
                float middle = 0.5f * (south + north);
                if (layout.BiomeAt(new Vector3(x, 0f, middle)) == Biome.Snow)
                    north = middle;
                else
                    south = middle;
            }

            return north;
        }

        private float MesaHeight(Mesa mesa, Vector2 position, Point point)
        {
            Vector2 offset = position - mesa.center;
            float cliffLength = mesa.height / CliffSteepness;
            if (offset.magnitude > 1.6f * mesa.radius + Mathf.Max(cliffLength, mesa.slopeLength))
            {
                point.lines.Add(float.NaN);
                point.lines.Add(float.NaN);
                return 0f;
            }

            float direction = DirectionOf(offset);
            float outline = 1f + mesa.roughness * (Noise(mesa.center + 1.3f * offset.normalized, 1f, 6)
                + 0.6f * Noise(mesa.center + 3.7f * offset.normalized, 1f, 7));
            float inside = mesa.radius * outline - offset.magnitude;

            // Towards the ends of the sector the cliff gets lower but stays just as steep.
            float cliffPart = mesa.slopeLength <= 0f ? 1f : Mathf.InverseLerp(0.3f, 1f, Inside(mesa.cliffs, direction, 80f));
            bool isCliff = cliffPart * mesa.height > LowestCliff;
            cliffLength = Mathf.Max(cliffLength * cliffPart, 0.1f);
            point.lines.Add(isCliff ? inside : float.NaN);
            point.lines.Add(isCliff ? inside + cliffLength : float.NaN);
            if (isCliff)
                AddCliff(point, inside, cliffLength);

            float cliff = Mathf.Clamp01(1f + inside / cliffLength);
            float slope = mesa.slopeLength <= 0f ? 0f : Mathf.SmoothStep(0f, 1f, 1f + inside / mesa.slopeLength);
            return mesa.height * Mathf.Lerp(slope, cliff, cliffPart) + mesa.topSlope * Mathf.Clamp(inside, 0f, 8f);
        }

        private float FreezeLake(Vector2 position, float height, Point point)
        {
            Vector2 offset = position - lakeCenter;
            Vector2 along = ToDirection(lakeDirection);
            var local = new Vector2(Vector2.Dot(offset, along) / lakeRadii.x, (offset.x * along.y - offset.y * along.x) / lakeRadii.y);
            point.lake = (1f - local.magnitude) * lakeRadii.y + 1.5f * Noise(position, 8f, 8);
            point.lines.Add(point.lake > -6f ? point.lake : float.NaN);

            float ice = snowHeight - iceDepth;
            float bank = Mathf.SmoothStep(0f, 1f, -point.lake / 5f);
            return Mathf.Lerp(ice, height, bank);
        }

        /// <summary>Lowers the land to the water: gently on a beach, at once on a cliff.</summary>
        private float ShapeCoast(float inland, float hill, Point point)
        {
            float coast = point.coast;
            if (coast <= 0f)
            {
                point.lines.Add(float.NaN);
                float shallow = 0.2f * coast;
                float deep = -1.2f - (seabedDepth - 1.2f) * Mathf.InverseLerp(6f, 14f, -coast);
                return coast > -6f ? shallow : deep;
            }

            float width = coast - point.beachEdge;
            float beach = 0.95f * (1f - Mathf.Exp(-coast / 4.5f)) + 0.35f * Mathf.InverseLerp(0.5f * width, width, coast);
            float rise = Mathf.Max(9f, 3.2f * (inland - beach));
            float gentle = Mathf.Lerp(beach, inland, Mathf.SmoothStep(0f, 1f, (point.beachEdge + 1f) / rise))
                + hill * Mathf.SmoothStep(0f, 1f, point.beachEdge / 7f);

            float cliffLength = Mathf.Max(1f, (inland + hill) / CliffSteepness);
            float steep = (inland + hill) * Mathf.Clamp01(coast / cliffLength);
            bool isCliff = point.isRockyCoast;
            point.lines.Add(isCliff ? coast - cliffLength : float.NaN);
            if (isCliff)
                AddCliff(point, coast - cliffLength, cliffLength);

            return Mathf.Lerp(gentle, steep, point.coastCliff);
        }

        private static void AddCliff(Point point, float insideTop, float cliffLength)
        {
            if (insideTop >= 0f)
                point.rim = Mathf.Min(point.rim, insideTop);
            else if (insideTop > -cliffLength)
                point.isCliffFace = true;
        }

        private float CoastRadiusAt(float direction)
        {
            Vector2 around = ToDirection(direction);
            float radius = coastRadius + coastRoughness * Noise(around, 0.33f, 9) + 0.4f * coastRoughness * Noise(around, 0.11f, 10);
            foreach (Bay bay in bays)
            {
                float away = Mathf.Abs(Mathf.DeltaAngle(direction, bay.direction)) / bay.halfWidth;
                if (away < 1f)
                    radius -= bay.depth * (0.5f + 0.5f * Mathf.Cos(away * Mathf.PI));
            }

            return Mathf.Min(radius, layout.Radius);
        }

        private float DistanceFromCoast(Vector2 position, float direction)
        {
            float nearest = float.MaxValue;
            for (int i = 0; i < CoastSegments; i++)
            {
                Vector2 start = coastline[i];
                Vector2 segment = coastline[(i + 1) % CoastSegments] - start;
                float along = Mathf.Clamp01(Vector2.Dot(position - start, segment) / segment.sqrMagnitude);
                nearest = Mathf.Min(nearest, (start + along * segment - position).sqrMagnitude);
            }

            bool isLand = position.magnitude < CoastRadiusAt(direction);
            return isLand ? Mathf.Sqrt(nearest) : -Mathf.Sqrt(nearest);
        }

        private float BeachWidthAt(Vector2 position, float direction)
        {
            float south = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(26f, 48f, Mathf.Abs(Mathf.DeltaAngle(direction, 180f))));
            return Mathf.Lerp(narrowBeachWidth, beachWidth, south) + 1.5f * Noise(position, 13f, 11);
        }

        /// <summary>Metres to the nearest end of a rocky coast. Positive inside it, negative on a beach.</summary>
        private float DistanceIntoCoastCliffs(Vector2 position, float direction, out float wallLength)
        {
            float inside = float.MinValue;
            wallLength = HeadlandWallLength;
            foreach (Sector sector in coastCliffs)
            {
                float degrees = DegreesInside(sector, direction);
                if (degrees <= inside)
                    continue;
                inside = degrees;
                bool isAtEnd = Mathf.Abs(Mathf.DeltaAngle(direction, sector.to)) < Mathf.Abs(Mathf.DeltaAngle(direction, sector.from));
                wallLength = isAtEnd ? Mathf.Max(HeadlandWallLength, sector.rampAtEnd) : HeadlandWallLength;
            }

            return inside * Mathf.Deg2Rad * position.magnitude + 3f * Noise(position, 10f, 15);
        }

        /// <summary>1 inside the sector, 0 outside, with a soft edge of the given width in degrees.</summary>
        private static float Inside(Sector sector, float direction, float softness) =>
            Mathf.Clamp01(DegreesInside(sector, direction) / softness + 0.5f);

        private static float DegreesInside(Sector sector, float direction)
        {
            float halfWidth = 0.5f * Mathf.Repeat(sector.to - sector.from - 0.001f, 360f);
            return halfWidth - Mathf.Abs(Mathf.DeltaAngle(direction, sector.from + halfWidth));
        }

        private static float DirectionOf(Vector2 offset) => Mathf.Repeat(Mathf.Atan2(offset.x, offset.y) * Mathf.Rad2Deg, 360f);

        private static Vector2 ToDirection(float degrees) =>
            new(Mathf.Sin(degrees * Mathf.Deg2Rad), Mathf.Cos(degrees * Mathf.Deg2Rad));
    }
}

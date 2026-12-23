using System.IO;
using UnityEditor;
using UnityEngine;

namespace PGK.EditorTools
{
    /// <summary>
    /// Picks the colour of every terrain triangle. The colours come from the shared palette. The terrain uses its own
    /// small texture, in which each row blends two of them, so the ground can have soft shades without new colours.
    /// </summary>
    public class IslandColors
    {
        /// <summary>Rows of the texture. Each one goes from the first colour to the second.</summary>
        private enum Blend
        {
            GrassToDry,
            GrassToDark,
            SandToWet,
            PathToSand,
            SoilToGrass,
            SnowToShade,
            ShadeToFrozenSoil,
            CliffToMoss,
            StoneToDark,
            IceToDeep,
            MeltSnowToShade,
            LightStoneToStone,
        }

        // Column and row of each colour in Art/Shared/Palette.png, counted from the top left corner.
        private static readonly Vector2Int Grass = new(0, 2);
        private static readonly Vector2Int DryGrass = new(1, 2);
        private static readonly Vector2Int DarkGrass = new(2, 2);
        private static readonly Vector2Int Soil = new(3, 2);
        private static readonly Vector2Int MeltSnow = new(7, 2);
        private static readonly Vector2Int Path = new(8, 2);
        private static readonly Vector2Int Snow = new(0, 3);
        private static readonly Vector2Int SnowShade = new(1, 3);
        private static readonly Vector2Int Ice = new(4, 3);
        private static readonly Vector2Int DeepIce = new(5, 3);
        private static readonly Vector2Int FrozenSoil = new(6, 3);
        private static readonly Vector2Int Sand = new(0, 4);
        private static readonly Vector2Int WetSand = new(1, 4);
        private static readonly Vector2Int LightStone = new(0, 6);
        private static readonly Vector2Int Stone = new(1, 6);
        private static readonly Vector2Int DarkStone = new(2, 6);
        private static readonly Vector2Int Moss = new(3, 6);
        private static readonly Vector2Int Cliff = new(4, 6);

        private static readonly (Vector2Int from, Vector2Int to)[] Blends =
        {
            (Grass, DryGrass), (Grass, DarkGrass), (Sand, WetSand), (Path, Sand), (Soil, Grass), (Snow, SnowShade),
            (SnowShade, FrozenSoil), (Cliff, Moss), (Stone, DarkStone), (Ice, DeepIce), (MeltSnow, SnowShade),
            (LightStone, Stone),
        };

        private const string PaletteImagePath = StaticModels.ArtFolder + "Shared/Palette.png";
        private const int PaletteCells = 16;
        private const int TextureWidth = 32;
        private const int RowHeight = 4;

        // Steeper ground is drawn as rock. Agents climb up to 45 degrees, so rock always means "no way through".
        private const float RockSlope = 41f;

        // Agents step over ledges up to 0.75 m, so a small steep triangle is not an obstacle and stays green or white.
        private const float LowestRock = 0.9f;

        private readonly IslandShape shape;
        private readonly IslandShape.Point point = new();

        public IslandColors(IslandShape shape)
        {
            this.shape = shape;
        }

        public static Vector2 IceCrackUv => Uv(Blend.SnowToShade, 0.1f);

        /// <summary>Colour of the edge on top of a cliff: light among grass, dark on snow.</summary>
        public static Vector2 RimUv(bool isSnow) => Uv(Blend.LightStoneToStone, isSnow ? 1f : 0.3f);

        /// <summary>True for ground too steep to walk on.</summary>
        public static bool IsRock(IslandTerrain.Triangle triangle) =>
            triangle.Center.y > 0.05f && triangle.Slope > RockSlope && triangle.Rise > LowestRock;

        /// <summary>Position of the triangle's colour in the texture.</summary>
        public Vector2 PickUv(IslandTerrain.Triangle triangle)
        {
            Vector3 center = triangle.Center;
            var position = new Vector2(center.x, center.z);
            shape.Sample(position, point);

            float random = shape.Hash(Mathf.RoundToInt(100f * center.x), Mathf.RoundToInt(100f * center.z), 20);
            bool isSnow = shape.Layout.BiomeAt(center) == Biome.Snow;
            if (IsRock(triangle))
                return isSnow ? Uv(Blend.StoneToDark, 0.35f + 0.3f * random) : Uv(Blend.CliffToMoss, 0.06f + 0.12f * random);

            if (point.lake > -0.1f && triangle.Slope < 10f)
                return PickIce(position, random);
            if (point.trail > 0.46f + 0.08f * random)
                return Uv(Blend.PathToSand, 0.38f + 0.16f * random);

            return isSnow || point.isAboveBorderCliff ? PickSnow(position, random) : PickSpring(position, center.y, random);
        }

        // Patches change slowly from one shade to the next, and the random part is small. Triangles that differ too much
        // from their neighbours turn the ground into camouflage, in which the hero and plants get lost.
        private Vector2 PickSpring(Vector2 position, float height, float random)
        {
            if (point.coast < 0f)
                return Uv(Blend.SandToWet, Mathf.Clamp01(0.55f - 0.1f * point.coast));
            if (IsWet())
                return Uv(Blend.SandToWet, 0.72f + 0.12f * random);
            if (point.beachEdge < 0f && !point.isRockyCoast)
                return Uv(Blend.SandToWet, 0.09f * random);

            float patches = shape.Noise(position, 16f, 21) + 0.3f * shape.Noise(position, 6f, 22);
            float thaw = shape.Noise(position, 10f, 23) + 0.2f * shape.Noise(position, 4f, 24);
            // The last snow lies on the high ground and close to the other biome.
            float nearSnow = Mathf.InverseLerp(9f, 0f, DistanceToSnow(position));
            float cold = Mathf.Clamp(0.09f * (height - 4.5f), 0f, 0.3f) + 0.45f * nearSnow;
            if (cold > 0f && thaw + cold > 0.62f && point.beachEdge > 6f)
                return Uv(Blend.MeltSnowToShade, 0.1f + 0.25f * random);
            if (point.rim < 1f)
                return Uv(Blend.GrassToDry, 0.7f + 0.1f * random);

            float soil = Mathf.InverseLerp(-0.6f, -1f, thaw);
            if (soil > 0f)
                return Uv(Blend.SoilToGrass, 1f - 0.5f * soil + 0.08f * (random - 0.5f));

            // From dark grass (below zero) through fresh grass to dry grass.
            float dryness = patches > 0f ? 0.75f * Mathf.InverseLerp(0.05f, 0.75f, patches) : -0.4f * Mathf.InverseLerp(-0.2f, -0.85f, patches);
            dryness += 0.1f * random;
            return dryness > 0f ? Uv(Blend.GrassToDry, dryness) : Uv(Blend.GrassToDark, -dryness);
        }

        private Vector2 PickSnow(Vector2 position, float random)
        {
            if (point.coast < 0f)
                return Uv(Blend.ShadeToFrozenSoil, Mathf.Clamp01(0.5f - 0.1f * point.coast));
            // Lighter than rock, because the hero can walk here.
            if (IsWet())
                return Uv(Blend.ShadeToFrozenSoil, 0.3f + 0.1f * random);

            float drifts = shape.Noise(position, 14f, 25) + 0.35f * shape.Noise(position, 4f, 26);
            float thaw = shape.Noise(position, 6f, 27);
            bool isNearSpring = shape.Layout.BiomeAt(new Vector3(position.x, 0f, position.y - 4f)) == Biome.Spring;
            if (point.rim > 1.5f && isNearSpring && thaw > 0.25f)
                return Uv(Blend.ShadeToFrozenSoil, 0.05f + 0.1f * random);

            float shade = point.rim > 1f ? 0.4f * Mathf.InverseLerp(0f, 0.8f, drifts) : 0f;
            return Uv(Blend.SnowToShade, 0.2f + shade + 0.12f * random);
        }

        private bool IsWet() => point.wetEdge < 0f || point.coast < 1f;

        private Vector2 PickIce(Vector2 position, float random)
        {
            float snowdrift = shape.Noise(position, 9f, 28) + 0.3f * shape.Noise(position, 3f, 29);
            if (snowdrift > 0.45f)
                return Uv(Blend.SnowToShade, 0.2f * random);

            float deep = Mathf.InverseLerp(1f, 8f, point.lake);
            return Uv(Blend.IceToDeep, Mathf.Clamp01(0.5f * deep + 0.25f * (random - 0.3f)));
        }

        /// <summary>Metres to the snow biome straight to the north, up to 9.</summary>
        private float DistanceToSnow(Vector2 position)
        {
            for (float distance = 0f; distance < 9f; distance += 1f)
            {
                if (shape.Layout.BiomeAt(new Vector3(position.x, 0f, position.y + distance)) == Biome.Snow)
                    return distance;
            }

            return 9f;
        }

        private static Vector2 Uv(Blend blend, float amount)
        {
            float u = Mathf.Lerp(0.5f, TextureWidth - 0.5f, amount) / TextureWidth;
            return new Vector2(u, ((int)blend + 0.5f) / Blends.Length);
        }

        /// <summary>Draws the texture again, so a change of the shared palette reaches the terrain.</summary>
        public static Texture2D SaveTexture(string path)
        {
            var palette = new Texture2D(2, 2);
            palette.LoadImage(File.ReadAllBytes(PaletteImagePath));

            var texture = new Texture2D(TextureWidth, RowHeight * Blends.Length, TextureFormat.RGB24, false);
            for (int row = 0; row < Blends.Length; row++)
            {
                Color from = ReadColor(palette, Blends[row].from).linear;
                Color to = ReadColor(palette, Blends[row].to).linear;
                for (int x = 0; x < TextureWidth; x++)
                {
                    Color color = Color.Lerp(from, to, x / (TextureWidth - 1f)).gamma;
                    for (int y = 0; y < RowHeight; y++)
                        texture.SetPixel(x, row * RowHeight + y, color);
                }
            }

            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(palette);
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Color ReadColor(Texture2D palette, Vector2Int cell)
        {
            int cellSize = palette.width / PaletteCells;
            return palette.GetPixel(cell.x * cellSize + cellSize / 2, palette.height - 1 - (cell.y * cellSize + cellSize / 2));
        }
    }
}

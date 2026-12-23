using NUnit.Framework;
using UnityEngine;

namespace PGK.Tests
{
    public class IslandLayoutTests
    {
        // The snow line is at z = 10 + 8 * sin(x * 0.06), so it passes through (0, 10) and (26.18, 18).
        [TestCase(0f, 10f, Biome.Spring)]
        [TestCase(0f, 10.1f, Biome.Snow)]
        [TestCase(26.18f, 17.9f, Biome.Spring)]
        [TestCase(26.18f, 18.1f, Biome.Snow)]
        [TestCase(-26.18f, 1.9f, Biome.Spring)]
        [TestCase(-26.18f, 2.1f, Biome.Snow)]
        public void SnowStartsNorthOfTheWavyLine(float x, float z, Biome expected)
        {
            var layout = ScriptableObject.CreateInstance<IslandLayout>();

            Assert.That(layout.BiomeAt(new Vector3(x, 5f, z)), Is.EqualTo(expected));

            Object.DestroyImmediate(layout);
        }
    }
}

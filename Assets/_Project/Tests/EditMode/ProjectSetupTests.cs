using NUnit.Framework;
using UnityEngine;

namespace PGK.Tests
{
    public class ProjectSetupTests
    {
        [TestCase(6, "Ground")]
        [TestCase(4, "Water")]
        [TestCase(8, "Hero")]
        [TestCase(9, "Interactable")]
        public void LayerHasExpectedName(int layer, string expectedName)
        {
            Assert.That(LayerMask.LayerToName(layer), Is.EqualTo(expectedName));
        }
    }
}

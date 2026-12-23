using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PGK.Tests
{
    public class IslandSceneTests
    {
        [UnityTest]
        public IEnumerator IslandSceneLoadsWithCameraAndLight()
        {
            yield return SceneManager.LoadSceneAsync("Island");

            Assert.That(Camera.main, Is.Not.Null, "main camera");
            Assert.That(Object.FindAnyObjectByType<Light>(), Is.Not.Null, "light");
        }
    }
}

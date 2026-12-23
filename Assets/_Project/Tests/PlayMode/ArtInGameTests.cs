using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace PGK.Tests
{
    /// <summary>Animations and effects as they run in the game.</summary>
    public class ArtInGameTests
    {
        private const string ArtFolder = "Assets/_Project/Art/";
        private static readonly int Activity = Animator.StringToHash("Activity");
        private static readonly int WorkSpeed = Animator.StringToHash("WorkSpeed");

        private GameObject created;

        [TearDown]
        public void TearDown()
        {
            if (created != null)
                Object.Destroy(created);
        }

        [UnityTest]
        public IEnumerator HeroPlaysAnimationOfActivity([Values] HeroActivity activity)
        {
            Animator animator = CreateHero();
            animator.SetInteger(Activity, (int)activity);
            yield return new WaitForSeconds(0.2f);

            Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName(activity.ToString()), Is.True);
            Assert.That(animator.IsInTransition(0), Is.False);
        }

        [UnityTest]
        public IEnumerator QuickOrdersEndInLastActivity()
        {
            Animator animator = CreateHero();
            foreach (HeroActivity activity in new[] { HeroActivity.Chop, HeroActivity.Walk, HeroActivity.Gather, HeroActivity.Walk })
            {
                animator.SetInteger(Activity, (int)activity);
                yield return new WaitForSeconds(0.05f);
            }

            yield return new WaitForSeconds(0.3f);
            Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Walk"), Is.True);
        }

        [UnityTest]
        public IEnumerator BetterToolMakesHeroWorkFasterButNotWalkFaster()
        {
            Animator animator = CreateHero();
            animator.SetFloat(WorkSpeed, 2f);

            animator.SetInteger(Activity, (int)HeroActivity.Chop);
            yield return new WaitForSeconds(0.2f);
            Assert.That(animator.GetCurrentAnimatorStateInfo(0).speedMultiplier, Is.EqualTo(2f), "work");

            animator.SetInteger(Activity, (int)HeroActivity.Walk);
            yield return new WaitForSeconds(0.2f);
            Assert.That(animator.GetCurrentAnimatorStateInfo(0).speedMultiplier, Is.EqualTo(1f), "walk");
        }

        [TestCase("VFX/VFX_HitWood", 0.6f, ExpectedResult = null)]
        [TestCase("VFX/VFX_HitStone", 0.6f, ExpectedResult = null)]
        [TestCase("VFX/VFX_Splash", 0.6f, ExpectedResult = null)]
        [TestCase("Characters/Markers/OrderMarker", 0.8f, ExpectedResult = null)]
        [UnityTest]
        public IEnumerator EffectEndsInTime(string path, float seconds)
        {
            created = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(ArtFolder + path + ".prefab"));
            var particles = created.GetComponent<ParticleSystem>();
            float start = Time.time;
            yield return null;
            Assert.That(particles.IsAlive(true), Is.True, "starts by itself");

            while (particles != null && particles.IsAlive(true) && Time.time - start < 3f)
                yield return null;

            // The end is noticed in the next frame, hence the small allowance.
            Assert.That(Time.time - start, Is.LessThanOrEqualTo(seconds + 0.05f));
        }

        [UnityTest]
        public IEnumerator OrderMarkerCleansUpAfterItself()
        {
            created = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(ArtFolder + "Characters/Markers/OrderMarker.prefab"));
            yield return new WaitForSeconds(0.9f);

            Assert.That(created == null, Is.True);
        }

        private Animator CreateHero()
        {
            created = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(ArtFolder + "Characters/Hero/HeroVisual.prefab"));
            return created.GetComponent<Animator>();
        }
    }
}

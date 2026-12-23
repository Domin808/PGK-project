using NUnit.Framework;

namespace PGK.Tests
{
    public class HealthTests
    {
        [Test]
        public void HealingStopsAtMaximum()
        {
            var health = new Health(100f, 90f);

            health.Heal(15f);

            Assert.That(health.Current, Is.EqualTo(100f));
        }

        [Test]
        public void DamageStopsAtZero()
        {
            var health = new Health(100f, 10f);

            health.Damage(25f);

            Assert.That(health.Current, Is.Zero);
        }

        [TestCase(150f, 100f)]
        [TestCase(-5f, 0f)]
        public void StartValueIsKeptInRange(float start, float expected)
        {
            Assert.That(new Health(100f, start).Current, Is.EqualTo(expected));
        }

        [Test]
        public void DeathIsReportedOnce()
        {
            var health = new Health(100f, 60f);
            int deaths = 0;
            health.Died += () => deaths++;

            health.Damage(59f);
            Assert.That(deaths, Is.Zero, "with 1 point left");

            health.Damage(1f);
            health.Damage(10f);
            health.Heal(50f);
            health.Damage(50f);

            Assert.That(deaths, Is.EqualTo(1));
            Assert.That(health.Current, Is.Zero, "healing after death");
        }

        [Test]
        public void ChangedIsRaisedOnlyWhenPointsChange()
        {
            var health = new Health(100f, 100f);
            int changes = 0;
            health.Changed += () => changes++;

            health.Heal(10f);
            health.Damage(0f);
            health.Damage(-5f);
            Assert.That(changes, Is.Zero);

            health.Damage(5f);
            Assert.That(changes, Is.EqualTo(1));
        }
    }
}

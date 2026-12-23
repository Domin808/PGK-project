using NUnit.Framework;

namespace PGK.Tests
{
    public class HealthEdgeCaseTests
    {
        [Test]
        public void DeathIsReportedOnceEvenWhenListenerDealsTheLastBlow()
        {
            var health = new Health(100f, 10f);
            int deaths = 0;
            health.Died += () => deaths++;
            health.Changed += () => health.Damage(10f);

            health.Damage(5f);

            Assert.That(health.Current, Is.Zero);
            Assert.That(deaths, Is.EqualTo(1));
        }

        [Test]
        public void ListenerOfDeathCannotReviveOrKillAgain()
        {
            var health = new Health(100f, 10f);
            int deaths = 0;
            health.Died += () =>
            {
                deaths++;
                health.Heal(50f);
                health.Damage(5f);
            };

            health.Damage(100f);

            Assert.That(health.Current, Is.Zero);
            Assert.That(deaths, Is.EqualTo(1));
        }

        [TestCase(-10f)]
        [TestCase(0f)]
        [TestCase(float.NaN)]
        public void WrongAmountsChangeNothing(float amount)
        {
            var health = new Health(100f, 50f);

            health.Heal(amount);
            health.Damage(amount);

            Assert.That(health.Current, Is.EqualTo(50f));
        }

        [Test]
        public void ManySmallHealsAddUpToTheMaximum()
        {
            var health = new Health(100f, 60f);
            const float secondsPerFrame = 1f / 60f;

            for (int frame = 0; frame < 60 * 41; frame++)
            {
                health.Heal(1f * secondsPerFrame);
            }

            Assert.That(health.Current, Is.EqualTo(100f));
        }
    }
}

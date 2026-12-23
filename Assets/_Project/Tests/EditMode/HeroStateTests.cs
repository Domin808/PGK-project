using NUnit.Framework;

namespace PGK.Tests
{
    public class HeroStateTests
    {
        [TearDown]
        public void TearDown() => TestDefinitions.DestroyAll();

        [Test]
        public void InventoryAndHealthExistWithoutScene()
        {
            Hero hero = TestDefinitions.Hero();

            Assert.That(hero.Inventory, Is.Not.Null.And.SameAs(hero.Inventory));
            Assert.That(hero.Health, Is.Not.Null.And.SameAs(hero.Health));
            Assert.That(hero.Health.Current, Is.GreaterThan(0f));
        }

        [Test]
        public void RefuseReportsOnlyRealRefusals()
        {
            Hero hero = TestDefinitions.Hero();
            int refusals = 0;
            hero.Refused += _ => refusals++;

            hero.Refuse(Refusal.None);
            Assert.That(refusals, Is.Zero);

            hero.Refuse(new Refusal(RefusalReason.Unreachable));
            Assert.That(refusals, Is.EqualTo(1));
        }

        [Test]
        public void RefusalWithoutDetailsIsSafeToRead()
        {
            Assert.That(Refusal.None.IsNone, Is.True);
            Assert.That(Refusal.None.Missing, Is.Empty);
            Assert.That(new Refusal(RefusalReason.MaxLevel).IsNone, Is.False);
            Assert.That(new Refusal(RefusalReason.MaxLevel).Missing, Is.Empty);
        }
    }
}

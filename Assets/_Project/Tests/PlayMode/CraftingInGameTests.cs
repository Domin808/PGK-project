using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace PGK.Tests
{
    /// <summary>The hero crafts tools next to a workshop in a running game.</summary>
    public class CraftingInGameTests
    {
        private static readonly Vector3 Place = new(7f, 0f, -3f);

        private SmallWorld world;
        private Hero hero;
        private RecipeDefinition pickaxe;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            world = new SmallWorld();
            hero = world.Hero;
            pickaxe = SmallWorld.Data<RecipeDefinition>("Recipes/PickaxeRecipe");
            yield return null;
            yield return null;
        }

        [TearDown]
        public void TearDown() => world.Dispose();

        [UnityTest]
        public IEnumerator HeroWalksUpAndPaysOnlyAtTheEnd()
        {
            Building workshop = world.AddBuilding("Workshop", 1, Place);
            GiveCost(pickaxe);
            float started = 0f;
            hero.WorkStarted += () => started = Time.time;

            Assert.That(hero.InteractWith(new CraftingOrder(pickaxe, workshop)), Is.True);
            yield return SmallWorld.Until(() => started > 0f, 6f, "work");
            Assert.That(hero.Activity, Is.EqualTo(HeroActivity.Build));
            yield return new WaitForSeconds(pickaxe.CraftSeconds - 0.3f);
            Assert.That(world.Count("Wood"), Is.EqualTo(5), "wood just before the end");
            Assert.That(world.Count("Pickaxe"), Is.Zero);

            yield return SmallWorld.Until(() => world.Count("Pickaxe") == 1, 1f, "pickaxe");
            Assert.That(Time.time - started, Is.EqualTo(pickaxe.CraftSeconds).Within(0.1f));
            Assert.That(world.Count("Wood") + world.Count("Stone"), Is.Zero, "paid");
            yield return null;
            Assert.That(hero.Activity, Is.EqualTo(HeroActivity.Idle));
            Assert.That(world.Refusals, Is.Empty);

            GiveCost(pickaxe);
            Assert.That(hero.InteractWith(new CraftingOrder(pickaxe, workshop)), Is.False, "the second one");
            Assert.That(world.Refusals.Single().Reason, Is.EqualTo(RefusalReason.AlreadyOwned));
        }

        [UnityTest]
        public IEnumerator InterruptedCraftingStartsFromTheBeginning()
        {
            Building workshop = world.AddBuilding("Workshop", 1, Place);
            GiveCost(pickaxe);
            hero.InteractWith(new CraftingOrder(pickaxe, workshop));
            yield return SmallWorld.Until(() => hero.Activity == HeroActivity.Build, 6f, "work");
            yield return new WaitForSeconds(3f);

            hero.MoveTo(Vector3.zero);
            yield return new WaitForSeconds(2f);
            Assert.That(world.Count("Pickaxe"), Is.Zero);
            Assert.That(world.Count("Wood"), Is.EqualTo(5));
            Assert.That(world.Count("Stone"), Is.EqualTo(5));

            hero.InteractWith(new CraftingOrder(pickaxe, workshop));
            yield return SmallWorld.Until(() => hero.Activity == HeroActivity.Build, 6f, "work again");
            yield return new WaitForSeconds(pickaxe.CraftSeconds - 0.3f);
            Assert.That(world.Count("Pickaxe"), Is.Zero, "the first attempt does not count");
            yield return SmallWorld.Until(() => world.Count("Pickaxe") == 1, 1f, "pickaxe");
        }

        [UnityTest]
        public IEnumerator CraftingWithoutEnoughItemsIsRefusedOnTheSpot()
        {
            Building workshop = world.AddBuilding("Workshop", 1, Place);
            world.Give("Wood", 5);
            world.Give("Stone", 4);

            Assert.That(hero.InteractWith(new CraftingOrder(pickaxe, workshop)), Is.False);
            yield return null;

            Refusal refusal = world.Refusals.Single();
            Assert.That(refusal.Reason, Is.EqualTo(RefusalReason.MissingItems));
            Assert.That(refusal.Missing.Single().Item, Is.EqualTo(SmallWorld.Item("Stone")));
            Assert.That(refusal.Missing.Single().Amount, Is.EqualTo(1));
            Assert.That(hero.Activity, Is.EqualTo(HeroActivity.Idle));
            Assert.That(world.Count("Wood"), Is.EqualTo(5));
        }

        [UnityTest]
        public IEnumerator SturdyAxeWaitsForTheBetterWorkshopAndWorksTwiceAsFast()
        {
            var recipe = SmallWorld.Data<RecipeDefinition>("Recipes/SturdyAxeRecipe");
            Building basic = world.AddBuilding("Workshop", 1, Place);
            Building better = world.AddBuilding("Workshop", 2, new Vector3(-7f, 0f, -6f));
            world.Give("Axe");
            GiveCost(recipe);

            Assert.That(hero.InteractWith(new CraftingOrder(recipe, basic)), Is.False);
            Assert.That(world.Refusals.Single().Reason, Is.EqualTo(RefusalReason.LevelTooLow));
            Assert.That(world.Refusals.Single().Subject, Is.EqualTo(basic.Definition));

            hero.InteractWith(new CraftingOrder(recipe, better));
            yield return SmallWorld.Until(() => world.Count("SturdyAxe") == 1, 7f + recipe.CraftSeconds, "sturdy axe");

            ResourceNode tree = world.AddNode("TreeSpring", new Vector3(0f, 0f, -8f));
            hero.InteractWith(tree);
            yield return SmallWorld.Until(() => hero.Activity == HeroActivity.Chop, 6f, "work");
            Assert.That(hero.HeldItem, Is.EqualTo(SmallWorld.Item("SturdyAxe")), "the better axe is taken");
            float started = Time.time;
            yield return SmallWorld.Until(() => world.Count("Wood") == 2, 3f, "two pieces");
            Assert.That(Time.time - started, Is.EqualTo(tree.Definition.SecondsPerCycle).Within(0.1f), "two pieces in the time of one");
        }

        [UnityTest]
        public IEnumerator WorkshopThatStopsBeingReadyOnTheWayTakesNothing([Values(true, false)] bool removed)
        {
            Building workshop = world.AddBuilding("Workshop", 1, Place);
            GiveCost(pickaxe);
            hero.InteractWith(new CraftingOrder(pickaxe, workshop));
            yield return new WaitForSeconds(0.4f);
            Assert.That(hero.Activity, Is.EqualTo(HeroActivity.Walk));

            if (removed)
            {
                Object.Destroy(workshop.gameObject);
            }
            else
            {
                workshop.Begin(workshop.Definition);
            }

            yield return new WaitForSeconds(3f);
            Assert.That(hero.Activity, Is.EqualTo(HeroActivity.Idle));
            Assert.That(world.Count("Wood"), Is.EqualTo(5));
            Assert.That(world.Refusals.Select(refusal => refusal.Reason),
                Is.EqualTo(removed ? new RefusalReason[0] : new[] { RefusalReason.NotReady }));
        }

        private void GiveCost(RecipeDefinition recipe)
        {
            foreach (ItemAmount line in recipe.Cost)
            {
                world.Give(line.Item.name, line.Amount);
            }
        }
    }
}

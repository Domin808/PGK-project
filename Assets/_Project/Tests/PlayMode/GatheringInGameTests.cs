using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace PGK.Tests
{
    /// <summary>The hero gathers resources in a running game: he walks up, works, and the places run out and grow back.</summary>
    public class GatheringInGameTests
    {
        private static readonly Vector3 East = new(4f, 0f, 0f);

        private SmallWorld world;
        private Hero hero;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            world = new SmallWorld();
            hero = world.Hero;
            yield return null;
            yield return null;
        }

        [TearDown]
        public void TearDown() => world.Dispose();

        [UnityTest]
        public IEnumerator TreeIsCutDownPieceByPieceAndGrowsBack()
        {
            world.Give("Axe");
            ResourceNode tree = world.AddNode("TreeSpring", East);
            ResourceNodeDefinition data = tree.Definition;
            Transform model = tree.transform.Find("Model");
            float started = 0f;
            hero.WorkStarted += () => started = Time.time;

            hero.InteractWith(tree);
            yield return SmallWorld.Until(() => started > 0f, 5f, "work");
            Assert.That(hero.HeldItem, Is.EqualTo(SmallWorld.Item("Axe")));
            Assert.That(hero.Activity, Is.EqualTo(HeroActivity.Chop));
            for (int piece = 1; piece <= data.TotalAmount; piece++)
            {
                yield return SmallWorld.Until(() => world.Count("Wood") >= piece, data.SecondsPerCycle + 0.5f, $"piece {piece}");
                Assert.That(Time.time - started, Is.EqualTo(piece * data.SecondsPerCycle).Within(0.1f), $"piece {piece}");
            }

            Assert.That(tree.IsAvailable, Is.False);
            Assert.That(ResourceNode.All, Has.Member(tree), "an empty place still exists");
            Assert.That(model.gameObject.activeSelf, Is.True, "the tree is falling");
            yield return null;
            Assert.That(hero.Activity, Is.EqualTo(HeroActivity.Idle));
            Assert.That(hero.HeldItem, Is.Null, "the axe is put away");
            yield return new WaitForSeconds(0.9f);
            Assert.That(model.gameObject.activeSelf, Is.False, "the tree has fallen");
            Assert.That(tree.transform.Find("TreeStump(Clone)").gameObject.activeSelf, Is.True, "stump");

            // The hero can now walk through the stump.
            hero.MoveTo(East);
            yield return UntilIdle(3f);
            Assert.That(world.DistanceTo(East), Is.LessThan(0.2f));

            // He stands on it when the time comes, so the tree has to wait.
            Time.timeScale = 30f;
            yield return new WaitForSeconds(data.RespawnSeconds + 5f);
            Time.timeScale = 1f;
            Assert.That(tree.IsAvailable, Is.False, "the hero stands in the way");

            hero.MoveTo(Vector3.zero);
            yield return SmallWorld.Until(() => tree.IsAvailable, 3f, "the tree after the hero left");
            Assert.That(tree.Remaining, Is.EqualTo(data.TotalAmount));
            Assert.That(tree.transform.Find("TreeStump(Clone)").gameObject.activeSelf, Is.False, "no stump");
            yield return UntilIdle(3f);
        }

        [UnityTest]
        public IEnumerator PlaceGrowsBackAfterItsTime()
        {
            ResourceNode stones = world.AddNode("LooseStones", East);
            hero.InteractWith(stones);
            yield return SmallWorld.Until(() => !stones.IsAvailable, 6f, "empty place");
            float emptied = Time.time;

            Time.timeScale = 30f;
            yield return SmallWorld.Until(() => stones.IsAvailable, stones.Definition.RespawnSeconds + 5f, "full place");
            Assert.That(Time.time - emptied, Is.EqualTo(stones.Definition.RespawnSeconds).Within(2f));
        }

        [UnityTest]
        public IEnumerator HeroGoesToTheNextPlaceUntilTheInventoryIsFull()
        {
            ResourceNode[] places =
            {
                world.AddNode("LooseStones", East),
                world.AddNode("LooseStones", East + Vector3.forward * 4f),
                world.AddNode("LooseStones", East + Vector3.back * 5f)
            };
            world.Give("Stone", 5);
            Time.timeScale = 3f;

            hero.InteractWith(places[0]);
            yield return SmallWorld.Until(() => world.Refusals.Count > 0, 30f, "full inventory");

            Assert.That(world.Refusals.Single().Reason, Is.EqualTo(RefusalReason.InventoryFull));
            Assert.That(world.Refusals.Single().Subject, Is.EqualTo(SmallWorld.Item("Stone")));
            Assert.That(world.Count("Stone"), Is.EqualTo(10));
            Assert.That(places.Select(place => place.Remaining), Is.EqualTo(new[] { 0, 0, 1 }), "nothing is lost");
            Assert.That(hero.Activity, Is.EqualTo(HeroActivity.Idle));

            // One piece spent makes room for exactly one more.
            hero.Inventory.TrySpend(new[] { new ItemAmount(SmallWorld.Item("Stone"), 1) });
            Assert.That(hero.InteractWith(places[2]), Is.True);
            yield return SmallWorld.Until(() => world.Count("Stone") == 10, 5f, "the last piece");
            yield return null;
            Assert.That(hero.Activity, Is.EqualTo(HeroActivity.Idle));
        }

        [UnityTest]
        public IEnumerator LastPieceThatFitsEndsTheWorkWithAReason()
        {
            world.Give("SatchelPack");
            world.Give("Axe");
            world.Give("Wood", 49);
            ResourceNode tree = world.AddNode("TreeSpring", East);

            hero.InteractWith(tree);
            yield return SmallWorld.Until(() => world.Refusals.Count > 0, 6f, "refusal");

            Assert.That(world.Count("Wood"), Is.EqualTo(50));
            Assert.That(tree.Remaining, Is.EqualTo(tree.Definition.TotalAmount - 1));
            Assert.That(world.Refusals.Single().Reason, Is.EqualTo(RefusalReason.InventoryFull));
            Assert.That(hero.InteractWith(tree), Is.False, "the next try");
            Assert.That(world.Count("Wood"), Is.EqualTo(50));
        }

        [UnityTest]
        public IEnumerator PlaceTakenAwayDuringWorkGivesNothing()
        {
            world.Give("Axe");
            ResourceNode tree = world.AddNode("TreeSpring", East);
            world.AddNode("TreeSpring", East + Vector3.forward * 4f);
            hero.InteractWith(tree);
            yield return SmallWorld.Until(() => hero.Activity == HeroActivity.Chop, 5f, "work");
            yield return new WaitForSeconds(0.5f);

            Object.Destroy(tree.gameObject);
            yield return new WaitForSeconds(1.5f);

            Assert.That(world.Count("Wood"), Is.Zero);
            Assert.That(hero.Activity, Is.EqualTo(HeroActivity.Idle));
            Assert.That(ResourceNode.All, Has.Count.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator EveryKindOfPlaceIsWithinReachAndGivesItsItem(
            [Values("TreeSpring", "TreeSnow", "LooseStones", "RockDeposit", "GrassTuft", "FishingSpot")] string kind)
        {
            foreach (string tool in new[] { "Axe", "Pickaxe", "OldRod" })
            {
                world.Give(tool);
            }

            ResourceNode place = world.AddNode(kind, East);
            Assert.That(hero.InteractWith(place), Is.True);
            yield return SmallWorld.Until(() => hero.Inventory.CountOf(place.Definition.Item) > 0,
                4f + place.Definition.SecondsPerCycle, place.Definition.Item.name);

            Assert.That(world.Refusals, Is.Empty);
            Assert.That(hero.HeldItem, Is.EqualTo(hero.Inventory.BestTool(place.RequiredTool)));
        }

        [UnityTest]
        public IEnumerator UnreachableNeighbourDoesNotEndTheGathering()
        {
            // The nearest one lies on top of the plateau, the other one a bit further on the same ground as the hero.
            ResourceNode first = world.AddNode("LooseStones", new Vector3(-1.5f, 0f, 5f));
            world.AddNode("LooseStones", SmallWorld.Plateau);
            ResourceNode reachable = world.AddNode("LooseStones", new Vector3(5f, 0f, 5f));

            hero.InteractWith(first);
            Time.timeScale = 3f;
            yield return SmallWorld.Until(() => !first.IsAvailable, 8f, "empty first place");
            yield return SmallWorld.Until(() => !reachable.IsAvailable, 10f, "the reachable neighbour, not \"" +
                string.Join(", ", world.Refusals.Select(refusal => refusal.Reason)) + "\"");
        }

        [UnityTest]
        public IEnumerator ChestOpensOnceEvenWithManyOrders()
        {
            SupplyChest chest = world.AddChest(East);
            Transform lid = chest.GetComponentsInChildren<Transform>().First(part => part.name == "Lid");
            Quaternion closed = lid.localRotation;

            hero.InteractWith(chest);
            yield return SmallWorld.Until(() => hero.Activity == HeroActivity.Gather, 5f, "opening");
            yield return new WaitForSeconds(0.6f);
            hero.MoveTo(Vector3.zero);
            yield return new WaitForSeconds(1f);
            Assert.That(chest.IsOpened, Is.False, "interrupted");
            Assert.That(hero.Inventory.Items, Is.Empty);

            hero.InteractWith(chest);
            yield return SmallWorld.Until(() => chest.IsOpened, 6f, "open chest");
            yield return new WaitForSeconds(0.7f);
            Assert.That(hero.Inventory.Items.Select(owned => owned.Item.name), Is.EqualTo(new[] { "SatchelPack", "Axe", "OldRod" }));
            Assert.That(Quaternion.Angle(lid.localRotation, closed), Is.GreaterThan(60f), "lid");

            Assert.That(hero.InteractWith(chest), Is.False, "the second time");
            Assert.That(hero.Inventory.Items, Has.Count.EqualTo(3));
        }

        [UnityTest]
        public IEnumerator BagIsVisibleOnTheHeroOnlyWhenOwned()
        {
            Transform bag = hero.GetComponentsInChildren<Transform>(true).First(part => part.name == "Worn_SatchelPack");
            Assert.That(bag.gameObject.activeInHierarchy, Is.False, "at the start");
            world.Give("SatchelPack");
            yield return null;
            Assert.That(bag.gameObject.activeInHierarchy, Is.True);
        }

        [UnityTest]
        public IEnumerator ModelWalksThenChopsWithTheAxeInHand()
        {
            world.Give("Axe");
            var animator = hero.GetComponentInChildren<Animator>();
            Transform hand = hero.GetComponentsInChildren<Transform>(true).First(part => part.name == "Socket_HandR");
            ResourceNode tree = world.AddNode("TreeSpring", new Vector3(6f, 0f, 0f));

            hero.InteractWith(tree);
            yield return new WaitForSeconds(0.5f);
            Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Walk"), Is.True, "walks");
            Assert.That(VisibleIn(hand), Is.Empty, "empty hand on the way");

            yield return SmallWorld.Until(() => hero.Activity == HeroActivity.Chop, 5f, "work");
            yield return new WaitForSeconds(0.5f);
            Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Chop"), Is.True, "chops");
            Assert.That(VisibleIn(hand), Is.EqualTo(new[] { "Tool_Axe(Clone)" }));

            hero.Stop();
            yield return new WaitForSeconds(0.5f);
            Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"), Is.True, "stands");
            Assert.That(VisibleIn(hand), Is.Empty, "the axe is put away");
        }

        [UnityTest]
        public IEnumerator TreeBlocksTheWayAndTheStumpDoesNot()
        {
            world.Give("Axe");
            ResourceNode tree = world.AddNode("TreeSpring", East);
            yield return null;
            yield return null;
            Assert.That(NavMesh.SamplePosition(East, out _, 0.3f, NavMesh.AllAreas), Is.False, "tree");

            Time.timeScale = 5f;
            hero.InteractWith(tree);
            yield return SmallWorld.Until(() => !tree.IsAvailable, 12f, "empty tree");
            yield return new WaitForSeconds(1f);
            Assert.That(NavMesh.SamplePosition(East, out _, 0.3f, NavMesh.AllAreas), Is.True, "stump");
        }

        private static string[] VisibleIn(Transform hand) =>
            hand.Cast<Transform>().Where(item => item.gameObject.activeInHierarchy).Select(item => item.name).ToArray();

        private IEnumerator UntilIdle(float seconds) =>
            SmallWorld.Until(() => hero.Activity == HeroActivity.Idle, seconds, "the hero stops");
    }
}

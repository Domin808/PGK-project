using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace PGK.Tests
{
    public class GatheringTests
    {
        private const string NodePrefabPath = "Assets/_Project/Prefabs/Gathering/ResourceNode.prefab";
        private const string ChestPrefabPath = "Assets/_Project/Prefabs/Gathering/SupplyChest.prefab";

        private readonly List<GameObject> sceneObjects = new();

        private ItemDefinition wood;
        private ItemDefinition axe;
        private ItemDefinition sturdyAxe;
        private ToolKind axeKind;
        private ResourceNodeDefinition tree;
        private Inventory inventory;

        [SetUp]
        public void SetUp()
        {
            axeKind = TestDefinitions.ToolKind("AxeKind");
            wood = TestDefinitions.Resource("Wood");
            axe = TestDefinitions.Tool("Axe", axeKind);
            sturdyAxe = TestDefinitions.Tool("SturdyAxe", axeKind, 2f);
            tree = TestDefinitions.Node("Tree", wood, axeKind, 5, 1.2f);
            inventory = new Inventory(10);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject sceneObject in sceneObjects)
            {
                Object.DestroyImmediate(sceneObject);
            }

            sceneObjects.Clear();
            TestDefinitions.DestroyAll();
        }

        [Test]
        public void StrongerToolShortensTheCycle()
        {
            var stock = new NodeStock(tree);

            inventory.Add(axe, 1);
            Assert.That(stock.CycleSeconds(inventory), Is.EqualTo(1.2f).Within(0.001f), "power 1");

            inventory.Add(sturdyAxe, 1);
            Assert.That(stock.CycleSeconds(inventory), Is.EqualTo(0.6f).Within(0.001f), "power 2, both axes owned");
        }

        [Test]
        public void ToolDoesNotChangeTheTimeOfHandWork()
        {
            var stock = new NodeStock(TestDefinitions.Node("Grass", wood, null, 3, 0.8f));
            inventory.Add(sturdyAxe, 1);

            Assert.That(stock.CycleSeconds(inventory), Is.EqualTo(0.8f).Within(0.001f));
        }

        [Test]
        public void NothingIsGatheredWithoutTheRightTool()
        {
            var stock = new NodeStock(tree);
            inventory.Add(TestDefinitions.Tool("Rod", TestDefinitions.ToolKind("RodKind")), 1);

            Refusal refusal = stock.Check(inventory);

            Assert.That(refusal.Reason, Is.EqualTo(RefusalReason.MissingTool));
            Assert.That(refusal.Subject, Is.EqualTo(axeKind));
            Assert.That(stock.Gather(inventory), Is.Zero);
            Assert.That(inventory.CountOf(wood), Is.Zero);
            Assert.That(stock.Remaining, Is.EqualTo(5));
        }

        [Test]
        public void HandWorkNeedsNoTool()
        {
            var stock = new NodeStock(TestDefinitions.Node("Grass", wood, null, 3));

            Assert.That(stock.Check(inventory).IsNone, Is.True);
            Assert.That(stock.Gather(inventory), Is.EqualTo(1));
        }

        [Test]
        public void AlmostFullInventoryTakesWhatFitsIn()
        {
            Set(tree, "amountPerCycle", 3);
            var stock = new NodeStock(tree);
            inventory.Add(axe, 1);
            inventory.Add(wood, 9);

            Assert.That(stock.Gather(inventory), Is.EqualTo(1));
            Assert.That(stock.Remaining, Is.EqualTo(4), "the rest stays in the tree");

            Refusal refusal = stock.Check(inventory);
            Assert.That(refusal.Reason, Is.EqualTo(RefusalReason.InventoryFull));
            Assert.That(refusal.Subject, Is.EqualTo(wood));
            Assert.That(stock.Gather(inventory), Is.Zero);
            Assert.That(stock.Remaining, Is.EqualTo(4));
        }

        [Test]
        public void MissingToolComesBeforeFullInventory()
        {
            inventory.Add(wood, 10);

            Assert.That(new NodeStock(tree).Check(inventory).Reason, Is.EqualTo(RefusalReason.MissingTool));
        }

        [Test]
        public void NodeRunsOutAndCanBeRefilled()
        {
            Set(tree, "amountPerCycle", 2);
            var stock = new NodeStock(tree);
            inventory.Add(axe, 1);

            Assert.That(stock.Gather(inventory), Is.EqualTo(2));
            Assert.That(stock.Gather(inventory), Is.EqualTo(2));
            Assert.That(stock.Gather(inventory), Is.EqualTo(1), "only one piece was left");

            Assert.That(stock.IsDepleted, Is.True);
            Assert.That(stock.Check(inventory).Reason, Is.EqualTo(RefusalReason.NotReady));
            Assert.That(stock.Gather(inventory), Is.Zero);
            Assert.That(inventory.CountOf(wood), Is.EqualTo(5));

            stock.Refill();
            Assert.That(stock.IsDepleted, Is.False);
            Assert.That(stock.Remaining, Is.EqualTo(5));
        }

        [Test]
        public void NodeWithoutLimitNeverRunsOut()
        {
            var stock = new NodeStock(TestDefinitions.Node("FishingSpot", wood, null, 0));

            for (int i = 0; i < 10; i++)
            {
                Assert.That(stock.Gather(inventory), Is.EqualTo(1));
            }

            Assert.That(stock.IsDepleted, Is.False);
            Assert.That(stock.Check(inventory).Reason, Is.EqualTo(RefusalReason.InventoryFull));
        }

        [Test]
        public void TreeGivesAllItsWoodAndLeavesTheStump()
        {
            GameObject stump = CreateModel("Stump", new Vector3(1f, 0.5f, 1f));
            Set(tree, "blocksPath", true);
            Set(tree, "fallsWhenDepleted", true);
            Set(tree, "visualPrefabs", new List<GameObject> { CreateModel("Crown", new Vector3(3f, 5f, 3f)) });
            Set(tree, "depletedPrefab", stump);
            ResourceNode node = CreateNode(tree);
            Hero hero = TestDefinitions.Hero();
            hero.Inventory.Add(axe, 1);
            int changes = 0;
            node.Changed += _ => changes++;

            for (int cycle = 1; cycle <= 5; cycle++)
            {
                Assert.That(node.CanWork(hero).IsNone, Is.True, $"cycle {cycle}");
                Assert.That(node.GetWorkSeconds(hero), Is.EqualTo(1.2f).Within(0.001f));
                Assert.That(node.Work(hero), Is.EqualTo(cycle < 5), $"another cycle after {cycle}");
            }

            Assert.That(hero.Inventory.CountOf(wood), Is.EqualTo(5));
            Assert.That(changes, Is.EqualTo(5));
            Assert.That(node.IsAvailable, Is.False);
            Assert.That(node.CanWork(hero).Reason, Is.EqualTo(RefusalReason.NotReady));
            Assert.That(node.GetComponent<NavMeshObstacle>().enabled, Is.False, "blocks the way");
            Assert.That(node.GetComponent<Collider>().enabled, Is.False, "catches clicks");
            Assert.That(VisibleModels(node), Is.EqualTo(new[] { "Stump(Clone)" }));
        }

        [Test]
        public void FullInventoryStopsTheHeroWithAReason()
        {
            ResourceNode node = CreateNode(tree);
            Hero hero = TestDefinitions.Hero();
            hero.Inventory.Add(TestDefinitions.Bag("Bag", 40), 1);
            hero.Inventory.Add(axe, 1);
            hero.Inventory.Add(wood, 49);

            Assert.That(node.Work(hero), Is.True, "the hero tries again and learns why he cannot continue");
            Assert.That(hero.Inventory.CountOf(wood), Is.EqualTo(50));
            Assert.That(node.Remaining, Is.EqualTo(4));

            Assert.That(node.CanWork(hero).Reason, Is.EqualTo(RefusalReason.InventoryFull));
            Assert.That(node.CanWork(hero).Subject, Is.EqualTo(wood));
            Assert.That(node.Work(hero), Is.False);
            Assert.That(node.Remaining, Is.EqualTo(4));
        }

        [Test]
        public void ObstacleLeavesRoomForTheHeroToReachTheNode()
        {
            Set(tree, "visualPrefabs", new List<GameObject> { CreateModel("HugeRock", new Vector3(6f, 3f, 6f)) });
            var obstacle = CreateNode(tree).GetComponent<NavMeshObstacle>();
            Assert.That(obstacle.enabled, Is.False, "the definition does not block the path");

            Set(tree, "blocksPath", true);
            ResourceNode blocking = CreateNode(tree);
            obstacle = blocking.GetComponent<NavMeshObstacle>();
            float heroRadius = NavMesh.GetSettingsByID(0).agentRadius;

            Assert.That(obstacle.enabled, Is.True);
            Assert.That(obstacle.radius + heroRadius, Is.LessThan(blocking.InteractionRange));
        }

        [Test]
        public void HeroCanWalkUnderAHighCrown()
        {
            GameObject trunk = CreateModel("Trunk", new Vector3(0.6f, 4f, 0.6f));
            GameObject crown = CreateModel("Crown", new Vector3(4f, 2f, 4f));
            crown.transform.position = Vector3.up * 4f;
            crown.transform.SetParent(trunk.transform);
            Set(tree, "blocksPath", true);
            Set(tree, "visualPrefabs", new List<GameObject> { trunk });

            ResourceNode node = CreateNode(tree);

            Assert.That(node.GetComponent<NavMeshObstacle>().radius, Is.EqualTo(0.3f).Within(0.01f), "only the trunk blocks the way");
            Assert.That(node.GetComponent<BoxCollider>().size.x, Is.EqualTo(2.3f).Within(0.01f), "halfway between the trunk and the crown");
        }

        [Test]
        public void SetupReplacesThePreviousModel()
        {
            ResourceNode node = CreateNode(tree);
            Assert.That(VisibleModels(node), Is.EqualTo(new[] { "Placeholder" }), "a definition without models");

            Set(tree, "visualPrefabs", new List<GameObject> { null, CreateModel("Crown", Vector3.one) });
            node.Setup(tree);
            node.Setup(tree);

            Assert.That(VisibleModels(node), Is.EqualTo(new[] { "Crown(Clone)" }));
        }

        [Test]
        public void SetupExplainsMistakesInData()
        {
            var node = new GameObject("Lonely").AddComponent<ResourceNode>();
            sceneObjects.Add(node.gameObject);

            LogAssert.Expect(LogType.Error, "Resource node \"Lonely\" has no definition. Pick a file from Data/Resources/Nodes.");
            node.Setup(null);
            Assert.That(node.IsAvailable, Is.False);

            LogAssert.Expect(LogType.Error, "Data file \"Empty\": nothing can be gathered here. Fill in the Item field.");
            node.Setup(TestDefinitions.Node("Empty", null));
            Assert.That(node.CanWork(TestDefinitions.Hero()).Reason, Is.EqualTo(RefusalReason.NotReady));
        }

        [Test]
        public void NextNodeIsTheNearestAvailableOfTheSameKind()
        {
            ResourceNodeDefinition rock = TestDefinitions.Node("Rock", wood);
            ResourceNode first = CreateActiveNode(tree, 0f);
            ResourceNode empty = CreateActiveNode(tree, 1f);
            CreateActiveNode(rock, 2f);
            ResourceNode far = CreateActiveNode(tree, 12f);
            ResourceNode near = CreateActiveNode(tree, -5f);
            CreateActiveNode(tree, 12.5f);
            Hero hero = TestDefinitions.Hero();
            hero.Inventory.Add(axe, 1);

            Empty(empty, hero);
            Assert.That(first.FindNext(hero), Is.EqualTo(near));

            Empty(near, hero);
            Assert.That(first.FindNext(hero), Is.EqualTo(far), "exactly 12 m away");

            Empty(far, hero);
            Assert.That(first.FindNext(hero), Is.Null);
            Assert.That(ResourceNode.All, Has.Count.EqualTo(6), "empty nodes stay on the list");
        }

        [Test]
        public void EveryNodeFileShowsOneOfItsModels()
        {
            foreach (ResourceNodeDefinition definition in GameCatalog.Load().Nodes)
            {
                ResourceNode node = CreateNode(definition);
                string[] expected = definition.VisualPrefabs.Select(prefab => prefab.name).DefaultIfEmpty("Placeholder").ToArray();

                Assert.That(VisibleModels(node), Has.Length.EqualTo(1), definition.name);
                Assert.That(expected, Does.Contain(VisibleModels(node)[0]), definition.name);
                Assert.That(node.GetComponent<NavMeshObstacle>().enabled, Is.EqualTo(definition.BlocksPath), definition.name);
            }
        }

        [Test]
        public void ChestGivesItsContentsOnceAndInOrder()
        {
            SupplyChest chest = CreateChest();
            Hero hero = TestDefinitions.Hero();
            var received = new List<string>();
            int opened = 0;
            hero.Inventory.Added += (item, amount) => received.Add($"{item.Id} x{amount}");
            chest.Opened += _ => opened++;

            Assert.That(chest.Activity, Is.EqualTo(HeroActivity.Gather));
            Assert.That(chest.GetWorkSeconds(hero), Is.EqualTo(1f));
            Assert.That(chest.InteractionRange, Is.EqualTo(1.6f));
            Assert.That(chest.CanWork(hero).IsNone, Is.True);

            Assert.That(chest.Work(hero), Is.False, "one cycle is enough");
            chest.Work(hero);

            Assert.That(received, Is.EqualTo(new[] { "SatchelPack x1", "Axe x1", "OldRod x1" }));
            Assert.That(opened, Is.EqualTo(1));
            Assert.That(chest.IsAvailable, Is.False);
            Assert.That(chest.CanWork(hero).Reason, Is.EqualTo(RefusalReason.NotReady));
        }

        [Test]
        public void OpeningTheChestLiftsItsLid()
        {
            SupplyChest chest = CreateChest();
            Transform lid = chest.GetComponentsInChildren<Transform>().Single(part => part.name == "Lid");
            float closedHeight = lid.GetComponentInChildren<Renderer>().bounds.max.y;

            chest.Work(TestDefinitions.Hero());

            Assert.That(lid.GetComponentInChildren<Renderer>().bounds.max.y, Is.GreaterThan(closedHeight + 0.3f));
        }

        private static void Set(ResourceNodeDefinition definition, string field, object value) => TestDefinitions.Set(definition, field, value);

        private static void Empty(ResourceNode node, Hero hero)
        {
            while (node.Work(hero))
            {
            }

            hero.Inventory.TrySpend(new[] { new ItemAmount(node.Definition.Item, hero.Inventory.CountOf(node.Definition.Item)) });
            Assert.That(node.IsAvailable, Is.False);
        }

        private static string[] VisibleModels(ResourceNode node)
        {
            return node.GetComponentsInChildren<Renderer>()
                .Select(part => ModelOf(part.transform, node.transform).name)
                .Distinct()
                .ToArray();
        }

        // The model is a child of the node or of its "Model" object, which animations move.
        private static Transform ModelOf(Transform part, Transform node)
        {
            while (part.parent != node && part.parent.name != "Model")
            {
                part = part.parent;
            }

            return part;
        }

        private ResourceNode CreateNode(ResourceNodeDefinition definition)
        {
            ResourceNode node = Spawn(NodePrefabPath).GetComponent<ResourceNode>();
            node.Setup(definition);
            return node;
        }

        /// <summary>A node that also registers itself in <see cref="ResourceNode.All"/>, as it does in a running game.</summary>
        private ResourceNode CreateActiveNode(ResourceNodeDefinition definition, float x)
        {
            ResourceNode node = CreateNode(definition);
            node.transform.position = new Vector3(x, 0f, 0f);
            node.runInEditMode = true;
            return node;
        }

        private SupplyChest CreateChest() => Spawn(ChestPrefabPath).GetComponent<SupplyChest>();

        private GameObject CreateModel(string name, Vector3 size)
        {
            GameObject model = GameObject.CreatePrimitive(PrimitiveType.Cube);
            model.name = name;
            model.transform.localScale = size;
            sceneObjects.Add(model);
            return model;
        }

        private GameObject Spawn(string prefabPath)
        {
            GameObject sceneObject = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath));
            sceneObjects.Add(sceneObject);
            return sceneObject;
        }
    }
}

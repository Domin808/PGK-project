using System.Collections;
using System.Linq;
using NUnit.Framework;
using PGK.UI;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;

namespace PGK.Tests
{
    /// <summary>
    /// The promise of the project: a new resource, place, tool, recipe and building need only data.
    /// Everything here is made up in memory, and the player uses it like the rest of the game.
    /// </summary>
    public class NewContentTests
    {
        private static readonly Vector3 KilnPlace = new(5f, 0f, 5f);
        private static readonly Vector3 PitPlace = new(0f, 0f, 6f);

        private SmallWorld world;
        private Hero hero;
        private GameUI ui;

        private ItemDefinition clay;
        private ItemDefinition shovel;
        private ToolKind digging;
        private ResourceNodeDefinition clayPit;
        private BuildingDefinition kiln;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            ItemDefinition wood = SmallWorld.Item("Wood");
            clay = TestDefinitions.Resource("Glina");
            digging = TestDefinitions.ToolKind("Łopata");
            shovel = TestDefinitions.Tool("Drewniana łopata", digging);
            clayPit = TestDefinitions.Node("Glinianka", clay, digging, totalAmount: 5, secondsPerCycle: 0.5f);
            kiln = TestDefinitions.Building("Piec",
                TestDefinitions.Level("Mały piec", 2f, new ItemAmount(wood, 4)),
                TestDefinitions.Level("Duży piec", 3f, new ItemAmount(clay, 3)));
            RecipeDefinition recipe = TestDefinitions.Recipe("Przepis na łopatę", shovel, kiln, 1, 1f, new ItemAmount(wood, 2));

            world = new SmallWorld(withInterface: true);
            hero = world.Hero;
            ui = world.Interface;

            // The screens read the catalog in Start, so the new things are there as if they came from files.
            GameCatalog files = world.Session.Catalog;
            var catalog = new GameCatalog(
                files.Items.Concat(new[] { clay, shovel }),
                files.Recipes.Append(recipe),
                files.Buildings.Append(kiln),
                files.Nodes.Append(clayPit),
                files.Objectives);
            TestDefinitions.Set(world.Session, "<Catalog>k__BackingField", catalog);

            Time.captureDeltaTime = 0.02f;
            yield return Layout();
        }

        [TearDown]
        public void TearDown()
        {
            world.Dispose();
            TestDefinitions.DestroyAll();
        }

        [UnityTest]
        public IEnumerator NewThingsWorkTogetherWithoutNewCode()
        {
            ResourceNode pit = world.AddNode(clayPit, PitPlace);
            Assert.That(ui.StatusArea.Q<ItemTile>(clay.Id), Is.Not.Null, "counter of the new resource");
            var button = ui.BuildArea.Q<BuildButton>(kiln.Id);
            Assert.That(button, Is.Not.Null, "button of the new building");
            Assert.That(button.Query<Label>().ToList().Select(label => label.text), Has.Member("Mały piec"));

            yield return world.Click(MouseButton.Left, hero.transform.position + Vector3.up);
            yield return world.Click(MouseButton.Right, pit.Position + Vector3.up * 0.1f);
            Assert.That(world.Refusals.Single().Reason, Is.EqualTo(RefusalReason.MissingTool));
            Assert.That(world.Refusals.Single().Subject, Is.EqualTo(digging));
            yield return Layout();
            Assert.That(ui.MessageArea.Query<MessageBubble>().ToList().Select(bubble => bubble.Text),
                Is.EqualTo(new[] { "Potrzebujesz narzędzia: łopata" }));
            world.Refusals.Clear();

            world.Give("Wood", 6);
            yield return world.Click(MouseButton.Left, button);
            yield return world.Click(MouseButton.Right, KilnPlace);
            Building building = world.Session.Buildings.All.Single();
            yield return SmallWorld.Until(() => building.Level == 1, 8f, "first level");

            yield return OpenWindow(building, "Mały piec");
            ActionCard recipeCard = ui.WindowArea.Q("recipe-place").Query<ActionCard>().ToList().Single();
            yield return world.Click(MouseButton.Left, recipeCard.Q<GameButton>());
            yield return SmallWorld.Until(() => hero.Inventory.CountOf(shovel) == 1, 4f, "new tool");
            yield return Layout();
            Assert.That(ui.StatusArea.Q("tools").Q<ItemTile>(shovel.Id), Is.Not.Null, "picture of the new tool");

            yield return world.Click(MouseButton.Right, pit.Position + Vector3.up * 0.1f);
            yield return SmallWorld.Until(() => hero.Inventory.CountOf(clay) == 3, 8f, "new resource");
            Assert.That(hero.HeldItem, Is.EqualTo(shovel));
            Assert.That(ui.StatusArea.Q<ItemTile>(clay.Id).Count, Is.EqualTo(3));

            yield return OpenWindow(building, "Mały piec");
            yield return world.Click(MouseButton.Left, ui.WindowArea.Q("upgrade-place").Q<GameButton>());
            yield return SmallWorld.Until(() => building.Level == 2, 5f, "second level");
            Assert.That(building.CheckUpgrade(hero.Inventory).Reason, Is.EqualTo(RefusalReason.MaxLevel));
            Assert.That(ui.WindowArea.Q<GamePanel>("building-window").Title, Is.EqualTo("Duży piec"));
            Assert.That(world.Refusals, Is.Empty);
        }

        private IEnumerator OpenWindow(Building building, string title)
        {
            var window = ui.WindowArea.Q<GamePanel>("building-window");
            yield return world.Click(MouseButton.Right, building.Position + Vector3.up * 0.5f);
            yield return SmallWorld.Until(() => window.resolvedStyle.display == DisplayStyle.Flex, 6f, "open window");
            yield return Layout();
            Assert.That(window.Title, Is.EqualTo(title));
        }

        private static IEnumerator Layout()
        {
            yield return null;
            yield return null;
            yield return null;
        }
    }
}

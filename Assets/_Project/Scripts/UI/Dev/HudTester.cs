using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace PGK.UI
{
    /// <summary>
    /// Buttons that do to the hero what the game would do, so the HUD can be tried out in an empty scene.
    /// Not used in the game.
    /// </summary>
    public class HudTester : MonoBehaviour
    {
        private const float HealthStep = 10f;
        private const float ButtonGap = 6f;

        [SerializeField] private GameUI gameUI;

        private Hero hero;
        private GameCatalog catalog;
        private VisualElement list;

        // The interface looks for the session in Start, and it runs before this script.
        private void Start()
        {
            hero = gameUI.Session.Hero;
            catalog = gameUI.Session.Catalog;

            var panel = new GamePanel { name = "hud-tester", Title = "Próba" };
            list = new GameScrollView();
            panel.Add(list);
            gameUI.WindowArea.Add(panel);

            AddCaption("Zdrowie");
            AddButton($"-{HealthStep}", () => hero.Health.Damage(HealthStep));
            AddButton($"+{HealthStep}", () => hero.Health.Heal(HealthStep));

            AddCaption("Zdobycie");
            foreach (ItemDefinition item in catalog.Items)
                AddButton(item.DisplayName, () => hero.Inventory.Add(item, 1));

            AddCaption("Odmowa");
            foreach (RefusalReason reason in Enum.GetValues(typeof(RefusalReason)))
            {
                if (reason != RefusalReason.None)
                    AddButton(reason.ToString(), () => hero.Refuse(SampleOf(reason)));
            }
        }

        private Refusal SampleOf(RefusalReason reason)
        {
            switch (reason)
            {
                case RefusalReason.MissingTool:
                    return new Refusal(reason, catalog.Nodes.First(node => node.RequiredTool != null).RequiredTool);
                case RefusalReason.MissingItems:
                    return new Refusal(reason, missing: catalog.Recipes[0].Cost);
                case RefusalReason.InventoryFull:
                    return new Refusal(reason, catalog.Items.First(item => !item.Unique));
                case RefusalReason.AlreadyOwned:
                    return new Refusal(reason, catalog.Items.First(item => item.Unique));
                case RefusalReason.LevelTooLow:
                    return new Refusal(reason, catalog.Buildings[0]);
                default:
                    return new Refusal(reason);
            }
        }

        private void AddCaption(string text)
        {
            var caption = new Label(text);
            caption.AddToClassList("pgk-text");
            caption.AddToClassList("pgk-text--strong");
            list.Add(caption);

            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.flexWrap = Wrap.Wrap;
            list.Add(row);
        }

        private void AddButton(string text, Action onClick)
        {
            var button = new GameButton(text, onClick);
            button.style.marginRight = ButtonGap;
            button.style.marginBottom = ButtonGap;
            list.contentContainer.Children().Last().Add(button);
        }
    }
}

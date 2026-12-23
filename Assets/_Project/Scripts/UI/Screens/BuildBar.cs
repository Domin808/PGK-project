using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace PGK.UI
{
    /// <summary>
    /// Buttons with all the buildings at the bottom of the screen. A click starts placing one, Esc stops it.
    /// </summary>
    public class BuildBar : GameScreen
    {
        [SerializeField] private StyleSheet styles;

        private readonly List<BuildButton> buttons = new();

        protected override void OnOpen()
        {
            Ui.BuildArea.styleSheets.Add(styles);

            buttons.Clear();
            foreach (BuildingDefinition building in Session.Catalog.Buildings.Where(building => building.Levels.Count > 0))
                AddButton(building);

            Hero.Inventory.Changed += ShowOwned;
            Session.Placer.Changed += ShowActive;
            Ui.CancelSteps.Set(CancelStep.Placing, TryStopPlacing);

            ShowOwned();
            ShowActive();
        }

        protected override void OnClose()
        {
            if (Hero == null)
                return;

            Hero.Inventory.Changed -= ShowOwned;
            Session.Placer.Changed -= ShowActive;
        }

        private void AddButton(BuildingDefinition building)
        {
            var button = new BuildButton(building, Ui.Tooltip);
            button.clicked += () => Session.Placer.Begin(building);
            buttons.Add(button);
            Ui.BuildArea.Add(button);
        }

        private void ShowOwned()
        {
            foreach (BuildButton button in buttons)
                button.ShowOwned(Hero.Inventory);
        }

        private void ShowActive()
        {
            foreach (BuildButton button in buttons)
                button.IsActive = button.Building == Session.Placer.Current;
        }

        private bool TryStopPlacing()
        {
            bool wasPlacing = Session.Placer.IsPlacing;
            Session.Placer.Cancel();
            return wasPlacing;
        }
    }
}

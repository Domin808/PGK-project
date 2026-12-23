using System.Collections.Generic;
using UnityEngine.UIElements;

namespace PGK.UI
{
    /// <summary>
    /// Button that starts placing a building. It looks dimmed when something is missing, but still works,
    /// so the player can try the building out on the ground and read what to gather.
    /// </summary>
    public class BuildButton : GameButton
    {
        private const string MissingClass = "build-button--missing";
        private const string ActiveClass = "build-button--active";

        private readonly BuildingLevel level;
        private readonly CostList cost;
        private readonly HoverTooltip hint;

        public BuildButton(BuildingDefinition building, CursorTooltip tooltip)
        {
            Building = building;
            level = building.Levels[0];
            name = building.Id;
            AddToClassList("build-button");

            var icon = new ItemIcon { Sprite = building.Icon, ItemName = level.DisplayName };
            icon.AddToClassList("build-button__icon");
            Add(icon);

            var texts = new VisualElement { pickingMode = PickingMode.Ignore };
            Add(texts);

            var title = new Label(level.DisplayName) { pickingMode = PickingMode.Ignore };
            title.AddToClassList("build-button__title");
            texts.Add(title);

            cost = new CostList(level.Cost, compact: true);
            cost.AddToClassList("build-button__cost");
            texts.Add(cost);

            var marker = new VisualElement { pickingMode = PickingMode.Ignore };
            marker.AddToClassList("build-button__marker");
            Add(marker);

            hint = new HoverTooltip(tooltip, level.DisplayName, level.Description);
            this.AddManipulator(hint);
        }

        public BuildingDefinition Building { get; }

        /// <summary>The player is picking a place for this building right now.</summary>
        public bool IsActive
        {
            get => ClassListContains(ActiveClass);
            set => EnableInClassList(ActiveClass, value);
        }

        public void ShowOwned(Inventory inventory)
        {
            cost.ShowOwned(inventory);

            IReadOnlyList<ItemAmount> missing = inventory.MissingFor(level.Cost);
            bool isMissing = missing.Count > 0;
            EnableInClassList(MissingClass, isMissing);
            hint.Problem = isMissing ? RefusalText.For(new Refusal(RefusalReason.MissingItems, missing: missing)) : null;
        }
    }
}

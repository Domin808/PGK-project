using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace PGK.UI
{
    /// <summary>
    /// Health, resources and tools of the hero in the corner of the screen. A click on food eats it.
    /// </summary>
    public class StatusPanel : GameScreen
    {
        private const int ToolsInRow = 4;

        [SerializeField] private VisualTreeAsset layout;

        private readonly Dictionary<ItemDefinition, ItemTile> resourceTiles = new();
        private readonly Dictionary<ItemDefinition, ItemTile> toolTiles = new();

        private ValueBar healthBar;
        private VisualElement resources;
        private VisualElement tools;

        protected override void OnOpen()
        {
            layout.CloneTree(Ui.StatusArea);
            healthBar = Ui.StatusArea.Q<ValueBar>("health");
            resources = Ui.StatusArea.Q("resources");
            tools = Ui.StatusArea.Q("tools");

            resourceTiles.Clear();
            foreach (ItemDefinition item in Session.Catalog.Items.Where(item => !item.Unique))
                resources.Add(resourceTiles[item] = CreateTile(item));

            toolTiles.Clear();
            FillToolRows();

            Hero.Health.Changed += ShowHealth;
            Hero.Inventory.Added += PointOut;
            Hero.Inventory.Changed += ShowItems;
            Hero.HeldItemChanged += ShowHeldItem;

            ShowHealth();
            ShowItems();
        }

        protected override void OnClose()
        {
            if (Hero == null)
                return;

            Hero.Health.Changed -= ShowHealth;
            Hero.Inventory.Added -= PointOut;
            Hero.Inventory.Changed -= ShowItems;
            Hero.HeldItemChanged -= ShowHeldItem;
        }

        private void ShowHealth()
        {
            healthBar.MaxValue = Hero.Health.Max;
            healthBar.Value = Hero.Health.Current;
        }

        private void ShowItems()
        {
            foreach ((ItemDefinition item, ItemTile tile) in resourceTiles)
            {
                tile.Count = Hero.Inventory.CountOf(item);
                tile.Limit = Hero.Inventory.LimitOf(item);
            }

            List<ItemDefinition> owned = Hero.Inventory.Items.Select(entry => entry.Item).Where(item => item.Unique).ToList();
            if (owned.Count != toolTiles.Count || !owned.All(toolTiles.ContainsKey))
                ShowTools(owned);
        }

        private void ShowTools(List<ItemDefinition> owned)
        {
            tools.Clear();
            toolTiles.Clear();
            foreach (ItemDefinition item in owned)
                tools.Add(toolTiles[item] = CreateTile(item));

            FillToolRows();
            ShowHeldItem(Hero.HeldItem);
        }

        // Hollow places tell a player without tools that there is something to look for.
        private void FillToolRows()
        {
            while (tools.childCount == 0 || tools.childCount % ToolsInRow != 0)
                tools.Add(new ItemTile());
        }

        private void ShowHeldItem(ItemDefinition heldItem)
        {
            foreach ((ItemDefinition item, ItemTile tile) in toolTiles)
                tile.IsActive = item == heldItem;
        }

        private void PointOut(ItemDefinition item, int amount)
        {
            if (resourceTiles.TryGetValue(item, out ItemTile tile))
                Pulse.Play(tile);
        }

        private ItemTile CreateTile(ItemDefinition item)
        {
            var tile = new ItemTile { name = item.Id, ItemName = item.DisplayName, Icon = item.Icon };
            string description = item.Description;

            if (item.HealAmount > 0)
            {
                // Also without any left: the hero answers why he cannot eat.
                tile.IsClickable = true;
                tile.Clicked += () => Hero.Eat(item);
                description = $"Zjedz: +{item.HealAmount} zdrowia";
            }

            tile.AddManipulator(new HoverTooltip(Ui.Tooltip, item.DisplayName, description));
            return tile;
        }
    }
}

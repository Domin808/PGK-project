using System.Collections.Generic;
using UnityEngine.UIElements;

namespace PGK.UI
{
    /// <summary>All ingredients of a cost, each with "owned/needed".</summary>
    public class CostList : VisualElement
    {
        private readonly List<(ItemDefinition item, CostRow row)> rows = new();

        /// <param name="compact">Without the names of items, for places as small as a button.</param>
        public CostList(IReadOnlyList<ItemAmount> cost, bool compact = false)
        {
            pickingMode = PickingMode.Ignore;
            foreach (ItemAmount line in cost)
            {
                if (line.IsBlank)
                    continue;

                var row = new CostRow(line.Item.Icon, line.Item.DisplayName, 0, line.Amount) { Compact = compact };
                rows.Add((line.Item, row));
                Add(row);
            }
        }

        public void ShowOwned(Inventory inventory)
        {
            foreach ((ItemDefinition item, CostRow row) in rows)
                row.Owned = inventory.CountOf(item);
        }
    }
}

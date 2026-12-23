using System;
using System.Collections.Generic;

namespace PGK
{
    /// <summary>
    /// What the hero carries. Resources have a common limit that grows with bags, unique items (tools, bags) are kept one of each.
    /// </summary>
    public class Inventory
    {
        private readonly int baseCarryLimit;
        private readonly List<ItemAmount> items = new();

        public Inventory(int baseCarryLimit)
        {
            this.baseCarryLimit = baseCarryLimit;
        }

        /// <summary>Raised once after every change of the contents.</summary>
        public event Action Changed;

        /// <summary>Raised when items arrive, with the number of pieces that fitted in. Comes before <see cref="Changed"/>.</summary>
        public event Action<ItemDefinition, int> Added;

        /// <summary>Owned items in the order they were found. Items with zero pieces are not on the list.</summary>
        public IReadOnlyList<ItemAmount> Items => items;

        public int CountOf(ItemDefinition item)
        {
            int index = IndexOf(item);
            return index < 0 ? 0 : items[index].Amount;
        }

        /// <summary>The highest number of pieces the hero can have now.</summary>
        public int LimitOf(ItemDefinition item)
        {
            if (item == null)
            {
                return 0;
            }

            if (item.Unique)
            {
                return 1;
            }

            int limit = baseCarryLimit;
            foreach (ItemAmount owned in items)
            {
                limit += owned.Item.CarryBonus * owned.Amount;
            }

            return limit;
        }

        /// <summary>Adds as many pieces as fit under the limit.</summary>
        /// <returns>How many pieces were added. The rest is rejected.</returns>
        public int Add(ItemDefinition item, int amount)
        {
            int space = LimitOf(item) - CountOf(item);
            int added = Math.Min(amount, space);
            if (added <= 0)
            {
                return 0;
            }

            ChangeCount(item, added);
            Added?.Invoke(item, added);
            Changed?.Invoke();
            return added;
        }

        /// <summary>True when the whole cost can be paid.</summary>
        public bool Has(IReadOnlyList<ItemAmount> cost)
        {
            // Plain loops here and in TotalOf allocate no memory, so this can be asked every frame.
            for (int i = 0; i < cost.Count; i++)
            {
                if (CountOf(cost[i].Item) < TotalOf(cost[i].Item, cost))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>The part of the cost the hero lacks. Empty when everything is there.</summary>
        public IReadOnlyList<ItemAmount> MissingFor(IReadOnlyList<ItemAmount> cost)
        {
            var missing = new List<ItemAmount>();
            foreach (ItemAmount line in cost)
            {
                int lacking = TotalOf(line.Item, cost) - CountOf(line.Item);
                bool alreadyListed = missing.Exists(entry => entry.Item == line.Item);
                if (lacking > 0 && !alreadyListed)
                {
                    missing.Add(new ItemAmount(line.Item, lacking));
                }
            }

            return missing;
        }

        /// <summary>
        /// Pays the whole cost or, when anything is missing, nothing at all. Blank lines of the cost are free.
        /// </summary>
        public bool TrySpend(IReadOnlyList<ItemAmount> cost)
        {
            if (!Has(cost))
            {
                return false;
            }

            bool anythingPaid = false;
            foreach (ItemAmount line in cost)
            {
                if (!line.IsBlank)
                {
                    ChangeCount(line.Item, -line.Amount);
                    anythingPaid = true;
                }
            }

            if (anythingPaid)
            {
                Changed?.Invoke();
            }

            return true;
        }

        /// <summary>The strongest owned tool of the given kind, or null.</summary>
        public ItemDefinition BestTool(ToolKind kind)
        {
            if (kind == null)
            {
                return null;
            }

            ItemDefinition best = null;
            foreach (ItemAmount owned in items)
            {
                if (owned.Item.ToolKind == kind && (best == null || owned.Item.ToolPower > best.ToolPower))
                {
                    best = owned.Item;
                }
            }

            return best;
        }

        // The same item may appear in a cost more than once, so its lines have to be summed up.
        private static int TotalOf(ItemDefinition item, IReadOnlyList<ItemAmount> cost)
        {
            int total = 0;
            for (int i = 0; i < cost.Count; i++)
            {
                if (cost[i].Item == item && !cost[i].IsBlank)
                {
                    total += cost[i].Amount;
                }
            }

            return total;
        }

        private void ChangeCount(ItemDefinition item, int change)
        {
            int index = IndexOf(item);
            if (index < 0)
            {
                items.Add(new ItemAmount(item, change));
                return;
            }

            int count = items[index].Amount + change;
            if (count > 0)
            {
                items[index] = new ItemAmount(item, count);
            }
            else
            {
                items.RemoveAt(index);
            }
        }

        private int IndexOf(ItemDefinition item)
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i].Item == item)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}

using System;

namespace PGK
{
    /// <summary>
    /// The rules of gathering in one place: who can work there, how long a cycle takes and how much is left.
    /// Knows nothing about the scene, so tests can check it directly.
    /// </summary>
    public class NodeStock
    {
        private readonly ResourceNodeDefinition definition;

        public NodeStock(ResourceNodeDefinition definition)
        {
            this.definition = definition;
            Refill();
        }

        /// <summary>Pieces left. Has no meaning when the definition sets no limit.</summary>
        public int Remaining { get; private set; }

        public bool HasLimit => definition.TotalAmount > 0;
        public bool IsDepleted => HasLimit && Remaining <= 0;

        public void Refill() => Remaining = definition.TotalAmount;

        /// <returns><see cref="Refusal.None"/> when the owner of the inventory can gather here now.</returns>
        public Refusal Check(Inventory inventory)
        {
            ItemDefinition item = definition.Item;
            if (IsDepleted || item == null)
            {
                return new Refusal(RefusalReason.NotReady);
            }

            if (definition.RequiredTool != null && inventory.BestTool(definition.RequiredTool) == null)
            {
                return new Refusal(RefusalReason.MissingTool, definition.RequiredTool);
            }

            if (inventory.CountOf(item) >= inventory.LimitOf(item))
            {
                return new Refusal(RefusalReason.InventoryFull, item);
            }

            return Refusal.None;
        }

        /// <summary>Length of one cycle with the best tool from the inventory.</summary>
        public float CycleSeconds(Inventory inventory)
        {
            ItemDefinition tool = inventory.BestTool(definition.RequiredTool);
            return tool != null ? definition.SecondsPerCycle / tool.ToolPower : definition.SecondsPerCycle;
        }

        /// <summary>Moves the result of one cycle to the inventory. What does not fit in stays here.</summary>
        /// <returns>How many pieces were moved.</returns>
        public int Gather(Inventory inventory)
        {
            if (!Check(inventory).IsNone)
            {
                return 0;
            }

            int amount = HasLimit ? Math.Min(definition.AmountPerCycle, Remaining) : definition.AmountPerCycle;
            int moved = inventory.Add(definition.Item, amount);
            if (HasLimit)
            {
                Remaining -= moved;
            }

            return moved;
        }
    }
}

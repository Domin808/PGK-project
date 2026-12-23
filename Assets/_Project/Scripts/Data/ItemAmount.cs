using System;
using UnityEngine;

namespace PGK
{
    /// <summary>A number of pieces of one item, e.g. a single line of a cost.</summary>
    [Serializable]
    public struct ItemAmount
    {
        [SerializeField] private ItemDefinition item;
        [SerializeField, Min(1)] private int amount;

        public ItemAmount(ItemDefinition item, int amount)
        {
            this.item = item;
            this.amount = amount;
        }

        public ItemDefinition Item => item;
        public int Amount => amount;

        /// <summary>True for a line left unfilled in the Inspector. It stands for nothing.</summary>
        public bool IsBlank => item == null || amount <= 0;
    }
}

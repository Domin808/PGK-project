using UnityEngine;

namespace PGK
{
    /// <summary>Something the hero can carry: a resource, food, a tool or a bag.</summary>
    [CreateAssetMenu(menuName = "PGK/Item", fileName = "NewItem")]
    public class ItemDefinition : GameDefinition
    {
        [Header("Inventory")]
        [Tooltip("The hero can own only one piece, e.g. a tool.")]
        [SerializeField] private bool unique;
        [Tooltip("How much the limit of every resource grows while the hero owns this item.")]
        [SerializeField, Min(0)] private int carryBonus;

        [Header("Food")]
        [Tooltip("Health restored when eaten. 0 means it is not food.")]
        [SerializeField, Min(0)] private int healAmount;

        [Header("Tool")]
        [Tooltip("Empty when the item is not a tool.")]
        [SerializeField] private ToolKind toolKind;
        [Tooltip("Work time is divided by this number, so 2 works twice as fast.")]
        [SerializeField, Min(0.1f)] private float toolPower = 1f;

        [Header("Look")]
        [Tooltip("Model held in the hand while working. Optional.")]
        [SerializeField] private GameObject heldPrefab;
        [Tooltip("Name of the part of the hero model shown while the hero owns this item. Optional.")]
        [SerializeField] private string wornPartName = "";

        public bool Unique => unique;
        public int CarryBonus => carryBonus;
        public int HealAmount => healAmount;
        public ToolKind ToolKind => toolKind;
        public float ToolPower => toolPower;
        public GameObject HeldPrefab => heldPrefab;
        public string WornPartName => wornPartName;
    }
}

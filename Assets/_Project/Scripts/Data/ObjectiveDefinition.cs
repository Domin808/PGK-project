using UnityEngine;

namespace PGK
{
    /// <summary>One goal on the player's list. Goals are shown one at a time, by sort order.</summary>
    [CreateAssetMenu(menuName = "PGK/Objective", fileName = "NewObjective")]
    public class ObjectiveDefinition : GameDefinition
    {
        [Header("Goal")]
        [SerializeField] private ObjectiveKind kind;
        [Tooltip("Counted when the kind is ItemCount.")]
        [SerializeField] private ItemDefinition item;
        [Tooltip("Checked when the kind is BuildingLevel.")]
        [SerializeField] private BuildingDefinition building;
        [Tooltip("Number of pieces or the building level to reach.")]
        [SerializeField, Min(1)] private int target = 1;

        public ObjectiveKind Kind => kind;
        public ItemDefinition Item => item;
        public BuildingDefinition Building => building;
        public int Target => target;
    }
}

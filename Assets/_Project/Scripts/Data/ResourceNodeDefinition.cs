using System.Collections.Generic;
using UnityEngine;

namespace PGK
{
    /// <summary>A place where the hero gathers one item, e.g. a tree or a fishing spot.</summary>
    [CreateAssetMenu(menuName = "PGK/Resource Node", fileName = "NewResourceNode")]
    public class ResourceNodeDefinition : GameDefinition
    {
        [Header("Gathering")]
        [Tooltip("What the hero gets here.")]
        [SerializeField] private ItemDefinition item;
        [Tooltip("Empty when bare hands are enough.")]
        [SerializeField] private ToolKind requiredTool;
        [Tooltip("Animation played while working.")]
        [SerializeField] private HeroActivity activity = HeroActivity.Gather;
        [Tooltip("Pieces available before the node runs out. 0 means no limit.")]
        [SerializeField, Min(0)] private int totalAmount = 1;
        [SerializeField, Min(1)] private int amountPerCycle = 1;
        [Tooltip("Time of one cycle with a tool of power 1.")]
        [SerializeField, Min(0.1f)] private float secondsPerCycle = 1f;
        [Tooltip("Time after which an empty node is full again.")]
        [SerializeField, Min(0f)] private float respawnSeconds = 120f;
        [Tooltip("How close the hero has to stand, in metres.")]
        [SerializeField, Min(0.1f)] private float interactionRange = 1.6f;

        [Header("In the world")]
        [Tooltip("The hero has to walk around it.")]
        [SerializeField] private bool blocksPath;
        [Tooltip("Tips over when it runs out, like a tree.")]
        [SerializeField] private bool fallsWhenDepleted;
        [Tooltip("One of these models is picked at random. Optional.")]
        [SerializeField] private List<GameObject> visualPrefabs = new();
        [Tooltip("Model left after the node runs out, e.g. a stump. Optional.")]
        [SerializeField] private GameObject depletedPrefab;
        [Tooltip("Effect played on every cycle. Optional.")]
        [SerializeField] private GameObject hitEffectPrefab;

        [Header("Placement on the island")]
        [SerializeField] private ScatterZone zone;
        [Tooltip("How many stand in the spring biome.")]
        [SerializeField, Min(0)] private int springCount;
        [Tooltip("How many stand in the snow biome.")]
        [SerializeField, Min(0)] private int snowCount;

        public ItemDefinition Item => item;
        public ToolKind RequiredTool => requiredTool;
        public HeroActivity Activity => activity;

        /// <summary>Pieces available before the node runs out. 0 means no limit.</summary>
        public int TotalAmount => totalAmount;

        public int AmountPerCycle => amountPerCycle;
        public float SecondsPerCycle => secondsPerCycle;
        public float RespawnSeconds => respawnSeconds;
        public float InteractionRange => interactionRange;
        public bool BlocksPath => blocksPath;
        public bool FallsWhenDepleted => fallsWhenDepleted;
        public IReadOnlyList<GameObject> VisualPrefabs => visualPrefabs;
        public GameObject DepletedPrefab => depletedPrefab;
        public GameObject HitEffectPrefab => hitEffectPrefab;
        public ScatterZone Zone => zone;
        public int SpringCount => springCount;
        public int SnowCount => snowCount;
    }
}

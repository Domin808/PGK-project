using System;
using UnityEngine;

namespace PGK
{
    /// <summary>
    /// A building in the world. Its look, cost and effects come from its definition and level.
    /// Construction and upgrades are not implemented yet: the building refuses all work.
    /// </summary>
    public class Building : MonoBehaviour, IInteractable
    {
        [SerializeField] private BuildingDefinition definition;
        [Tooltip("The finished level. 0 until the first one is built.")]
        [SerializeField, Min(0)] private int level;
        [SerializeField] private BuildingState state;
        [Tooltip("How far from the corner of the building the hero can stand to use it, in metres.")]
        [SerializeField, Min(0f)] private float reach = 1f;

        /// <summary>The level, state or progress has changed.</summary>
        public event Action<Building> Changed;

#pragma warning disable CS0067 // Not raised until buildings can be used.
        /// <summary>The hero has reached the finished building and wants to use it.</summary>
        public event Action<Building> Opened;
#pragma warning restore CS0067

        public BuildingDefinition Definition => definition;

        /// <summary>The finished level. 0 until the first one is built. An upgrade in progress does not count yet.</summary>
        public int Level => level;

        public BuildingState State => state;

        /// <summary>How much of the level under construction is done, from 0 to 1.</summary>
        public float Progress { get; private set; }

        /// <summary>The finished level, or null before the first one.</summary>
        public BuildingLevel CurrentLevel => LevelAt(level);

        /// <summary>The level to build next, or null at the highest one.</summary>
        public BuildingLevel NextLevel => LevelAt(level + 1);

        public string DisplayName
        {
            get
            {
                BuildingLevel shown = CurrentLevel ?? NextLevel;
                return shown != null ? shown.DisplayName : name;
            }
        }

        public bool IsAvailable => definition != null;
        public Vector3 Position => transform.position;

        // Measured from the centre, so it has to reach past the corner of the footprint.
        public float InteractionRange => definition != null ? definition.Footprint.magnitude / 2f + reach : reach;

        public HeroActivity Activity => HeroActivity.Build;
        public ToolKind RequiredTool => null;

        /// <summary>Starts the construction of the first level.</summary>
        public void Begin(BuildingDefinition newDefinition)
        {
            definition = newDefinition;
            level = 0;
            state = BuildingState.UnderConstruction;
            Progress = 0f;
            Changed?.Invoke(this);
        }

        /// <returns><see cref="Refusal.None"/> when the upgrade can start now.</returns>
        public Refusal CheckUpgrade(Inventory inventory)
        {
            return new Refusal(RefusalReason.NotReady);
        }

        /// <summary>Pays for the next level and sends the hero to build it.</summary>
        /// <returns>False when the upgrade was refused. Nothing is paid then.</returns>
        public bool TryStartUpgrade(Hero hero)
        {
            return false;
        }

        public Refusal CanWork(Hero hero) => new Refusal(RefusalReason.NotReady);

        public float GetWorkSeconds(Hero hero) => 0f;

        public bool Work(Hero hero) => false;

        public IInteractable FindNext(Hero hero) => null;

        // Levels are counted from 1, list positions from 0.
        private BuildingLevel LevelAt(int number)
        {
            bool exists = definition != null && number >= 1 && number <= definition.Levels.Count;
            return exists ? definition.Levels[number - 1] : null;
        }
    }
}

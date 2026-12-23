using System;
using UnityEngine;
using UnityEngine.AI;

namespace PGK
{
    /// <summary>
    /// A building in the world. The hero raises it, upgrades it and, when it is ready, opens it.
    /// Its cost, times and effects come from its definition and level. The rules are in <see cref="BuildingRules"/>,
    /// the look in <see cref="BuildingVisual"/>. This class joins them with the scene.
    /// </summary>
    [RequireComponent(typeof(BoxCollider), typeof(NavMeshObstacle), typeof(BuildingVisual))]
    public class Building : MonoBehaviour, IInteractable
    {
        // The ground under the building may drop by a metre, and the shape has to reach it everywhere.
        private const float ShapeDepth = 1.5f;
        private const float MinShapeHeight = 1f;

        // The NavMesh keeps the hero half a metre away from obstacles, but he is only 0.3 m wide to each side.
        private const float ObstacleInset = 0.2f;

        [SerializeField] private BuildingDefinition definition;
        [Tooltip("The finished level. 0 until the first one is built.")]
        [SerializeField, Min(0)] private int level;
        [SerializeField] private BuildingState state;
        [Tooltip("How far from the corner of the building the hero can stand to use it, in metres. Below 0.5 he may not reach it on a slope.")]
        [SerializeField, Min(0f)] private float reach = 0.5f;

        private BoxCollider shape;
        private NavMeshObstacle obstacle;
        private BuildingVisual visual;
        private float secondsDone;

        /// <summary>The level, state or progress has changed.</summary>
        public event Action<Building> Changed;

        /// <summary>The hero has reached the finished building and wants to use it.</summary>
        public event Action<Building> Opened;

        public BuildingDefinition Definition => definition;

        /// <summary>The finished level. 0 until the first one is built. An upgrade in progress does not count yet.</summary>
        public int Level => level;

        public BuildingState State => state;

        /// <summary>How much of the level under construction is done, from 0 to 1. 0 when nothing is being built.</summary>
        public float Progress => IsUnderConstruction ? Mathf.Clamp01(secondsDone / NextLevel.BuildSeconds) : 0f;

        /// <summary>The finished level, or null before the first one.</summary>
        public BuildingLevel CurrentLevel => BuildingRules.LevelAt(definition, level);

        /// <summary>The level to build next, or null at the highest one.</summary>
        public BuildingLevel NextLevel => BuildingRules.LevelAt(definition, level + 1);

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

        // Measured from the centre, so it has to reach past the corner of the footprint. Thanks to that the hero can start
        // wherever he comes to the building, and he never walks around it.
        public float InteractionRange => definition != null ? definition.Footprint.magnitude / 2f + reach : reach;

        public HeroActivity Activity => IsUnderConstruction ? HeroActivity.Build : HeroActivity.Idle;
        public ToolKind RequiredTool => null;

        private bool IsUnderConstruction => state == BuildingState.UnderConstruction && NextLevel != null;

        private void Awake()
        {
            // A building placed by the player gets its definition later. This is for one put in the scene by hand.
            if (definition != null)
            {
                RefreshLook();
            }
        }

        /// <summary>Starts the construction of the first level.</summary>
        public void Begin(BuildingDefinition newDefinition)
        {
            definition = newDefinition;
            level = 0;
            StartConstruction();
        }

        /// <returns><see cref="Refusal.None"/> when the upgrade can start now.</returns>
        public Refusal CheckUpgrade(Inventory inventory)
        {
            return BuildingRules.CheckUpgrade(definition, level, state, inventory);
        }

        /// <summary>Pays for the next level and sends the hero to build it.</summary>
        /// <returns>False when the upgrade was refused. The hero says why and nothing is paid.</returns>
        public bool TryStartUpgrade(Hero hero)
        {
            Refusal refusal = CheckUpgrade(hero.Inventory);
            if (!refusal.IsNone)
            {
                hero.Refuse(refusal);
                return false;
            }

            hero.Inventory.TrySpend(NextLevel.Cost);
            StartConstruction();
            hero.InteractWith(this);
            return true;
        }

        public Refusal CanWork(Hero hero) => IsAvailable ? Refusal.None : new Refusal(RefusalReason.NotReady);

        /// <summary>0 for a ready building: it opens as soon as the hero comes.</summary>
        public float GetWorkSeconds(Hero hero)
        {
            return IsUnderConstruction ? BuildingRules.NextCycleSeconds(NextLevel, secondsDone) : 0f;
        }

        public bool Work(Hero hero)
        {
            if (!IsUnderConstruction)
            {
                Opened?.Invoke(this);
                return false;
            }

            secondsDone += BuildingRules.NextCycleSeconds(NextLevel, secondsDone);
            visual.PlayWork(NearestWallPoint(hero.transform.position));
            bool isFinished = secondsDone >= NextLevel.BuildSeconds;
            if (isFinished)
            {
                level++;
                state = BuildingState.Ready;
                RefreshLook();
                visual.PlayDone();
            }

            Changed?.Invoke(this);
            return !isFinished;
        }

        public IInteractable FindNext(Hero hero) => null;

        private void StartConstruction()
        {
            state = BuildingState.UnderConstruction;
            secondsDone = 0f;
            RefreshLook();
            Changed?.Invoke(this);
        }

        /// <summary>Shows the current level and fits the clickable shape and the obstacle for the hero to it.</summary>
        private void RefreshLook()
        {
            // Looked for here and not in Awake, because Awake does not run in EditMode tests.
            if (visual == null)
            {
                shape = GetComponent<BoxCollider>();
                obstacle = GetComponent<NavMeshObstacle>();
                visual = GetComponent<BuildingVisual>();
            }

            visual.Show(definition, CurrentLevel, state == BuildingState.UnderConstruction);

            float height = Mathf.Max(visual.MeasureHeight(), MinShapeHeight);
            var size = new Vector3(definition.Footprint.x, height + ShapeDepth, definition.Footprint.y);
            Vector3 center = Vector3.up * (height - ShapeDepth) / 2f;
            shape.size = size;
            shape.center = center;
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.size = size - new Vector3(2f * ObstacleInset, 0f, 2f * ObstacleInset);
            obstacle.center = center;
            obstacle.carving = true;
            obstacle.carveOnlyStationary = false;
        }

        private Vector3 NearestWallPoint(Vector3 heroPosition)
        {
            Vector2 halfSize = definition.Footprint / 2f;
            Vector3 offset = heroPosition - Position;
            return new Vector3(
                Position.x + Mathf.Clamp(offset.x, -halfSize.x, halfSize.x),
                heroPosition.y,
                Position.z + Mathf.Clamp(offset.z, -halfSize.y, halfSize.y));
        }
    }
}

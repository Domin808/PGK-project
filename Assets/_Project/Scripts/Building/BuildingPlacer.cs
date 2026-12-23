using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PGK
{
    /// <summary>
    /// The mode in which the player picks a place for a new building. A preview follows the cursor
    /// and <see cref="Problem"/> says what is wrong with the place.
    /// </summary>
    public class BuildingPlacer : MonoBehaviour
    {
        // The hero walks and gathers while the player is choosing, so the same place has to be checked again and again.
        private const float RecheckSeconds = 0.2f;

        // A tree growing back right next to the wall would stick its branches into the building.
        private const float RegrowthMargin = 1f;

        [SerializeField] private GameSession session;
        [SerializeField] private InputActionAsset controls;
        [SerializeField] private Building buildingPrefab;
        [SerializeField] private BuildingPreview preview;
        [Tooltip("What the cursor points at: ground and water.")]
        [SerializeField] private LayerMask pointerLayers;
        [SerializeField] private PlaceCheck placeCheck = new();

        private InputAction pointAction;
        private Camera viewCamera;
        private Vector3 place;
        private float nextCheckTime;

        /// <summary>The mode was switched on or off, or <see cref="Problem"/> has changed.</summary>
        public event Action Changed;

        public bool IsPlacing => Current != null;

        /// <summary>The building being placed, or null.</summary>
        public BuildingDefinition Current { get; private set; }

        /// <summary>Why the building cannot stand under the cursor, or <see cref="Refusal.None"/>.</summary>
        public Refusal Problem { get; private set; }

        private void Awake()
        {
            // HeroInput keeps this action switched on.
            pointAction = controls.FindAction("Hero/Point", throwIfNotFound: true);
        }

        private void Start() => viewCamera = Camera.main;

        private void Update()
        {
            if (!IsPlacing || session.IsPaused)
            {
                return;
            }

            bool hasMoved = FollowPointer();
            if (hasMoved || Time.time >= nextCheckTime)
            {
                SetProblem(CheckPlace(session.Hero));
            }
        }

        public void Begin(BuildingDefinition definition)
        {
            if (definition != null && definition.Levels.Count == 0)
            {
                Debug.LogError($"Data file \"{definition.name}\": there is nothing to build. Add an entry to the Levels list.", definition);
                return;
            }

            SetCurrent(definition);
        }

        /// <summary>Leaves the mode. Costs nothing.</summary>
        public void Cancel() => SetCurrent(null);

        /// <summary>Pays for the building, starts its construction under the cursor and sends the hero to build it.</summary>
        /// <returns>False when the building cannot stand there. The hero says why, nothing is paid and the mode stays on.</returns>
        public bool TryPlace(Hero hero)
        {
            if (!IsPlacing)
            {
                return false;
            }

            // The cursor may have moved since the last check, and the player means the place he points at now.
            FollowPointer();
            SetProblem(CheckPlace(hero));
            if (!Problem.IsNone)
            {
                hero.Refuse(Problem);
                return false;
            }

            BuildingDefinition definition = Current;
            Cancel();

            hero.Inventory.TrySpend(BuildingRules.LevelAt(definition, 1).Cost);
            RemoveEmptyNodes(definition.Footprint);
            Building building = Instantiate(buildingPrefab, place, Quaternion.identity);
            building.name = definition.Id;
            building.Begin(definition);
            session.Buildings.Register(building);
            hero.InteractWith(building);
            return true;
        }

        private void SetCurrent(BuildingDefinition definition)
        {
            if (definition == Current)
            {
                return;
            }

            Current = definition;
            if (IsPlacing)
            {
                preview.Show(definition);
                FollowPointer();
                Problem = CheckPlace(session.Hero);
            }
            else
            {
                preview.Hide();
                Problem = Refusal.None;
            }

            Changed?.Invoke();
        }

        private void SetProblem(Refusal problem)
        {
            // The hero gathers wood while the player waits, so the list of missing items may change as well.
            if (problem.Reason != Problem.Reason || !problem.Missing.SequenceEqual(Problem.Missing))
            {
                Problem = problem;
                Changed?.Invoke();
            }
        }

        /// <summary>Picks the place under the cursor. Buildings stand on a grid of whole metres.</summary>
        /// <returns>True when it is a different place than before.</returns>
        private bool FollowPointer()
        {
            Ray pointer = viewCamera.ScreenPointToRay(pointAction.ReadValue<Vector2>());
            if (!Physics.Raycast(pointer, out RaycastHit hit, Mathf.Infinity, pointerLayers, QueryTriggerInteraction.Ignore))
            {
                return false;
            }

            var pointed = new Vector3(Mathf.Round(hit.point.x), hit.point.y, Mathf.Round(hit.point.z));
            if (pointed.x == place.x && pointed.z == place.z)
            {
                return false;
            }

            place = pointed;
            return true;
        }

        /// <summary>Looks for a problem with the picked place and shows the preview there.</summary>
        private Refusal CheckPlace(Hero hero)
        {
            nextCheckTime = Time.time + RecheckSeconds;

            // On a slope the building stands at the highest point, and its foundations reach down to the lowest one.
            bool isGroundGood = placeCheck.IsGroundGood(place, Current.Footprint, out float highest);
            if (isGroundGood)
            {
                place.y = highest;
            }

            Refusal problem = FindProblem(hero, isGroundGood);
            preview.MoveTo(place, problem.IsNone);
            return problem;
        }

        private Refusal FindProblem(Hero hero, bool isGroundGood)
        {
            Refusal costProblem = BuildingRules.CheckCost(BuildingRules.LevelAt(Current, 1), hero.Inventory);
            if (!costProblem.IsNone)
            {
                return costProblem;
            }

            if (!isGroundGood)
            {
                return new Refusal(RefusalReason.BadGround);
            }

            if (placeCheck.IsTaken(place, Current.Footprint))
            {
                return new Refusal(RefusalReason.PlaceTaken);
            }

            bool isReachable = placeCheck.IsReachable(place, Current.Footprint, hero.transform.position);
            return isReachable ? Refusal.None : new Refusal(RefusalReason.Unreachable);
        }

        /// <summary>Stumps and other emptied nodes do not stop the player from building, but they must not grow back inside.</summary>
        private void RemoveEmptyNodes(Vector2 footprint)
        {
            // From the end, because a removed node disappears from this list.
            for (int i = ResourceNode.All.Count - 1; i >= 0; i--)
            {
                ResourceNode node = ResourceNode.All[i];
                Vector3 offset = node.Position - place;
                bool isInside = Mathf.Abs(offset.x) <= footprint.x / 2f + RegrowthMargin
                    && Mathf.Abs(offset.z) <= footprint.y / 2f + RegrowthMargin;
                if (isInside && !node.IsAvailable)
                {
                    Destroy(node.gameObject);
                }
            }
        }
    }
}

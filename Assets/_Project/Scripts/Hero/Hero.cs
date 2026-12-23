using System;
using UnityEngine;
using UnityEngine.AI;

namespace PGK
{
    /// <summary>
    /// The castaway controlled by the player. Carries out one order at a time: walks to a place, or walks to a target
    /// and works there. He knows targets only as <see cref="IInteractable"/>, so new kinds of them need no changes here.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class Hero : MonoBehaviour
    {
        // The hero never stops exactly at the planned point, so both forgive him a rounding error.
        private const float ArrivalDistance = 0.05f;
        private const float ReachTolerance = 0.1f;

        [SerializeField] private HeroSettings settings;
        [Tooltip("How far from the ordered place the hero may stop, in metres. Allows clicking right next to a rock or a cliff.")]
        [SerializeField, Min(0.1f)] private float placeTolerance = 1f;

        private Inventory inventory;
        private Health health;
        private WorkLoop workLoop;

        private NavMeshAgent agent;
        private NavMeshPath path;
        private IInteractable target;

        public event Action<bool> SelectionChanged;
        public event Action<HeroActivity> ActivityChanged;

        /// <summary>The item in the hero's hand, or null when the hand is empty.</summary>
        public event Action<ItemDefinition> HeldItemChanged;

        /// <summary>The first work cycle at <see cref="Target"/> has begun. Not repeated for the next cycles.</summary>
        public event Action WorkStarted;

        /// <summary>An order could not be carried out. The UI tells the player why.</summary>
        public event Action<Refusal> Refused;

        // Created on first use, because Awake does not run in EditMode tests.
        public Inventory Inventory => inventory ??= new Inventory(Settings.BaseCarryLimit);
        public Health Health => health ??= new Health(Settings.MaxHealth, Settings.StartHealth);
        private WorkLoop WorkLoop => workLoop ??= new WorkLoop(this);

        public bool IsSelected { get; private set; }
        public HeroActivity Activity { get; private set; }

        /// <summary>The tool used right now, or null.</summary>
        public ItemDefinition HeldItem { get; private set; }

        /// <summary>What the hero is walking to or working on, or null.</summary>
        public IInteractable Target => target.Exists() ? target : null;

        // A hero made in a test has no settings file, so it falls back to the default values.
        private HeroSettings Settings => settings != null ? settings : ScriptableObject.CreateInstance<HeroSettings>();

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            agent.speed = Settings.MoveSpeed;
            // Switched off in the prefab: an agent that wakes up before the NavMesh of the scene is loaded reports an error.
            agent.enabled = true;
            path = new NavMeshPath();
        }

        private void Update()
        {
            // No time passes in a paused game, so also work that takes no time has to wait.
            if (Time.timeScale == 0f)
            {
                return;
            }

            bool hasLostTarget = target != null && !target.IsUsable();
            if (hasLostTarget)
            {
                Stop();
            }
            else if (WorkLoop.IsRunning)
            {
                Work(Time.deltaTime);
            }
            else if (Activity == HeroActivity.Walk)
            {
                Walk();
            }
        }

        public void SetSelected(bool selected)
        {
            if (selected == IsSelected)
            {
                return;
            }

            IsSelected = selected;
            SelectionChanged?.Invoke(selected);
        }

        /// <summary>Sends the hero to a place.</summary>
        /// <returns>False when the order was refused. The hero then keeps doing what he did.</returns>
        public bool MoveTo(Vector3 position)
        {
            if (!TryFindPath(position, placeTolerance))
            {
                Refuse(new Refusal(RefusalReason.Unreachable));
                return false;
            }

            DropOrder();
            StartWalking();
            return true;
        }

        /// <summary>Sends the hero to a target and starts the work there.</summary>
        /// <returns>False when the order was refused. The hero then keeps doing what he did.</returns>
        public bool InteractWith(IInteractable newTarget)
        {
            Refusal refusal = newTarget.IsUsable() ? newTarget.CanWork(this) : new Refusal(RefusalReason.NotReady);
            if (!refusal.IsNone)
            {
                Refuse(refusal);
                return false;
            }

            bool isWithinReach = IsWithinReach(newTarget, ReachTolerance);
            if (!isWithinReach && !TryFindPath(newTarget.Position, newTarget.InteractionRange))
            {
                Refuse(new Refusal(RefusalReason.Unreachable));
                return false;
            }

            DropOrder();
            target = newTarget;
            if (isWithinReach)
            {
                StartWorking();
            }
            else
            {
                StartWalking();
            }

            return true;
        }

        /// <summary>
        /// Length of the way to the place where the hero can use the target, or infinity when there is none.
        /// In a scene without a NavMesh it is the straight line.
        /// </summary>
        public float WalkingDistanceTo(IInteractable candidate)
        {
            if (!CanWalk())
            {
                return Vector3.Distance(transform.position, candidate.Position);
            }

            if (!TryFindPath(candidate.Position, candidate.InteractionRange))
            {
                return float.PositiveInfinity;
            }

            float length = 0f;
            Vector3[] corners = path.corners;
            for (int i = 1; i < corners.Length; i++)
            {
                length += Vector3.Distance(corners[i - 1], corners[i]);
            }

            return length;
        }

        /// <summary>Drops the current order. An unfinished work cycle is lost.</summary>
        public void Stop()
        {
            DropOrder();
            StandStill();
            SetActivity(HeroActivity.Idle);
        }

        /// <summary>Eats one piece of the item. Does not interrupt the current order.</summary>
        /// <returns>False when nothing was eaten.</returns>
        public bool Eat(ItemDefinition item)
        {
            bool isFood = item != null && item.HealAmount > 0;
            bool isDead = Health.Current <= 0f;
            if (!isFood || isDead)
            {
                return false;
            }

            if (Health.Current >= Health.Max)
            {
                Refuse(new Refusal(RefusalReason.NothingToHeal));
                return false;
            }

            var portion = new[] { new ItemAmount(item, 1) };
            if (!Inventory.TrySpend(portion))
            {
                Refuse(new Refusal(RefusalReason.MissingItems, missing: portion));
                return false;
            }

            Health.Heal(item.HealAmount);
            return true;
        }

        /// <summary>Reports a refusal to everyone who listens to <see cref="Refused"/>.</summary>
        public void Refuse(Refusal refusal)
        {
            if (!refusal.IsNone)
            {
                Refused?.Invoke(refusal);
            }
        }

        private void StartWalking()
        {
            agent.SetPath(path);
            SetActivity(HeroActivity.Walk);
        }

        private void Walk()
        {
            bool hasArrived = HasArrived();
            if (target != null && IsWithinReach(target, hasArrived ? ReachTolerance : 0f))
            {
                StartWorking();
            }
            else if (hasArrived)
            {
                // The way to the target was closed after the order, e.g. by a new building.
                if (target != null)
                {
                    Refuse(new Refusal(RefusalReason.Unreachable));
                }

                Stop();
            }
        }

        private void StartWorking()
        {
            StandStill();
            if (!WorkLoop.Begin(target))
            {
                Stop();
                return;
            }

            SetHeldItem(Inventory.BestTool(target.RequiredTool));
            SetActivity(target.Activity);
            WorkStarted?.Invoke();
        }

        private void Work(float seconds)
        {
            TurnTowards(target.Position, seconds);
            switch (WorkLoop.Advance(seconds))
            {
                case WorkResult.Finished:
                    GoToNextTarget();
                    break;
                case WorkResult.Refused:
                    Stop();
                    break;
            }
        }

        private void GoToNextTarget()
        {
            IInteractable next = target.Exists() ? target.FindNext(this) : null;
            if (!next.IsUsable() || !InteractWith(next))
            {
                Stop();
            }
        }

        private void DropOrder()
        {
            target = null;
            WorkLoop.Cancel();
            SetHeldItem(null);
        }

        /// <summary>Looks for the walkable place nearest to the position and for a full path to it.</summary>
        private bool TryFindPath(Vector3 position, float maxDistance)
        {
            return CanWalk()
                && NavMesh.SamplePosition(position, out NavMeshHit place, maxDistance, agent.areaMask)
                && agent.CalculatePath(place.position, path)
                && path.status == NavMeshPathStatus.PathComplete;
        }

        // The agent is missing in EditMode tests, and it cannot walk in a scene without a NavMesh.
        private bool CanWalk() => agent != null && agent.isOnNavMesh;

        private bool HasArrived() => !agent.pathPending && agent.remainingDistance <= ArrivalDistance;

        private bool IsWithinReach(IInteractable candidate, float tolerance)
        {
            float distance = Vector3.Distance(transform.position, candidate.Position);
            return distance <= candidate.InteractionRange + tolerance;
        }

        private void StandStill()
        {
            if (CanWalk())
            {
                agent.ResetPath();
                agent.velocity = Vector3.zero;
            }
        }

        private void TurnTowards(Vector3 position, float seconds)
        {
            Vector3 direction = position - transform.position;
            direction.y = 0f;
            if (direction != Vector3.zero)
            {
                Quaternion facing = Quaternion.LookRotation(direction);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, agent.angularSpeed * seconds);
            }
        }

        private void SetActivity(HeroActivity activity)
        {
            if (activity != Activity)
            {
                Activity = activity;
                ActivityChanged?.Invoke(activity);
            }
        }

        private void SetHeldItem(ItemDefinition item)
        {
            if (item != HeldItem)
            {
                HeldItem = item;
                HeldItemChanged?.Invoke(item);
            }
        }
    }
}

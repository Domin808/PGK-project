using System;
using UnityEngine;
using UnityEngine.AI;

namespace PGK
{
    /// <summary>
    /// The castaway controlled by the player. Holds the hero's state and accepts orders.
    /// Walking, working and eating are not implemented yet: these orders are declined and change nothing.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class Hero : MonoBehaviour
    {
        [SerializeField] private HeroSettings settings;

        private Inventory inventory;
        private Health health;

        public event Action<bool> SelectionChanged;
        public event Action<HeroActivity> ActivityChanged;

        /// <summary>The item in the hero's hand, or null when the hand is empty.</summary>
        public event Action<ItemDefinition> HeldItemChanged;

        /// <summary>An order could not be carried out. The UI tells the player why.</summary>
        public event Action<Refusal> Refused;

        // Created on first use, because Awake does not run in EditMode tests.
        public Inventory Inventory => inventory ??= new Inventory(Settings.BaseCarryLimit);
        public Health Health => health ??= new Health(Settings.MaxHealth, Settings.StartHealth);

        public bool IsSelected { get; private set; }
        public HeroActivity Activity { get; private set; }

        /// <summary>The tool used right now, or null.</summary>
        public ItemDefinition HeldItem { get; private set; }

        /// <summary>What the hero is walking to or working on, or null.</summary>
        public IInteractable Target { get; private set; }

        // A hero made in a test has no settings file, so it falls back to the default values.
        private HeroSettings Settings => settings != null ? settings : ScriptableObject.CreateInstance<HeroSettings>();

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
            return false;
        }

        /// <summary>Sends the hero to a target and starts the work there.</summary>
        /// <returns>False when the order was refused. The hero then keeps doing what he did.</returns>
        public bool InteractWith(IInteractable target)
        {
            return false;
        }

        /// <summary>Drops the current order. An unfinished work cycle is lost.</summary>
        public void Stop()
        {
            Target = null;
            SetHeldItem(null);
            SetActivity(HeroActivity.Idle);
        }

        /// <summary>Eats one piece of the item.</summary>
        /// <returns>False when nothing was eaten.</returns>
        public bool Eat(ItemDefinition item)
        {
            return false;
        }

        /// <summary>Reports a refusal to everyone who listens to <see cref="Refused"/>.</summary>
        public void Refuse(Refusal refusal)
        {
            if (!refusal.IsNone)
            {
                Refused?.Invoke(refusal);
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

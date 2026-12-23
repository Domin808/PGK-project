using System;
using UnityEngine;

namespace PGK
{
    /// <summary>
    /// The mode in which the player picks a place for a new building.
    /// It only remembers the chosen building for now: the preview and the placing itself are not implemented yet.
    /// </summary>
    public class BuildingPlacer : MonoBehaviour
    {
        /// <summary>The mode was switched on or off, or <see cref="Problem"/> has changed.</summary>
        public event Action Changed;

        public bool IsPlacing => Current != null;

        /// <summary>The building being placed, or null.</summary>
        public BuildingDefinition Current { get; private set; }

        /// <summary>Why the building cannot stand under the cursor, or <see cref="Refusal.None"/>.</summary>
        public Refusal Problem { get; private set; }

        public void Begin(BuildingDefinition definition) => SetCurrent(definition);

        /// <summary>Leaves the mode. Costs nothing.</summary>
        public void Cancel() => SetCurrent(null);

        /// <summary>Pays for the building, starts its construction under the cursor and sends the hero to build it.</summary>
        /// <returns>False when the building cannot stand there. Nothing is paid then.</returns>
        public bool TryPlace(Hero hero)
        {
            return false;
        }

        private void SetCurrent(BuildingDefinition definition)
        {
            if (definition == Current)
            {
                return;
            }

            Current = definition;
            Problem = Refusal.None;
            Changed?.Invoke();
        }
    }
}

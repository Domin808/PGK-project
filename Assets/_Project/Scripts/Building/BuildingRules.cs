using System.Collections.Generic;
using UnityEngine;

namespace PGK
{
    /// <summary>
    /// The rules of building that need no scene: levels, costs, the pace of work and healing.
    /// All numbers come from the data files, so a new building or a new level needs no changes here.
    /// </summary>
    public static class BuildingRules
    {
        // One hit of the hammer. Progress is kept after each of them.
        private const float CycleSeconds = 1f;

        /// <summary>The level of the given number, counted from 1, or null when there is no such level.</summary>
        public static BuildingLevel LevelAt(BuildingDefinition definition, int number)
        {
            bool exists = definition != null && number >= 1 && number <= definition.Levels.Count;
            return exists ? definition.Levels[number - 1] : null;
        }

        /// <returns><see cref="Refusal.None"/> when the whole cost of the level can be paid.</returns>
        public static Refusal CheckCost(BuildingLevel level, Inventory inventory)
        {
            return inventory.Has(level.Cost)
                ? Refusal.None
                : new Refusal(RefusalReason.MissingItems, missing: inventory.MissingFor(level.Cost));
        }

        /// <param name="level">The finished level of the building.</param>
        /// <returns><see cref="Refusal.None"/> when the upgrade can start now.</returns>
        public static Refusal CheckUpgrade(BuildingDefinition definition, int level, BuildingState state, Inventory inventory)
        {
            BuildingLevel next = LevelAt(definition, level + 1);
            if (next == null)
            {
                return new Refusal(RefusalReason.MaxLevel);
            }

            return state == BuildingState.Ready ? CheckCost(next, inventory) : new Refusal(RefusalReason.NotReady);
        }

        /// <summary>Length of the next work cycle. The last one is shorter when the build time is not a whole number.</summary>
        public static float NextCycleSeconds(BuildingLevel level, float secondsDone)
        {
            return Mathf.Clamp(level.BuildSeconds - secondsDone, 0f, CycleSeconds);
        }

        /// <summary>Health given back every second at this place. Buildings do not add up: the best one in range counts.</summary>
        public static float HealingAt(Vector3 position, IReadOnlyList<Building> buildings)
        {
            float best = 0f;

            // A plain loop allocates no memory, so this can be asked every frame.
            for (int i = 0; i < buildings.Count; i++)
            {
                BuildingLevel level = buildings[i].CurrentLevel;
                if (level != null
                    && level.HealPerSecond > best
                    && Vector3.Distance(position, buildings[i].Position) <= level.HealRadius)
                {
                    best = level.HealPerSecond;
                }
            }

            return best;
        }
    }
}

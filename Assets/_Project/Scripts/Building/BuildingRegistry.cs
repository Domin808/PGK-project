using System;
using System.Collections.Generic;

namespace PGK
{
    /// <summary>All buildings in the settlement. Passes on their events, so listeners need only one place to subscribe.</summary>
    public class BuildingRegistry
    {
        private readonly List<Building> buildings = new();

        public event Action<Building> Added;

        /// <summary>The level, state or progress of a building has changed.</summary>
        public event Action<Building> Changed;

        /// <summary>The hero has reached a finished building and wants to use it.</summary>
        public event Action<Building> Opened;

        public IReadOnlyList<Building> All => buildings;

        public void Register(Building building)
        {
            if (building == null || buildings.Contains(building))
            {
                return;
            }

            buildings.Add(building);
            building.Changed += changed => Changed?.Invoke(changed);
            building.Opened += opened => Opened?.Invoke(opened);
            Added?.Invoke(building);
        }

        /// <summary>The highest finished level among buildings of this kind. 0 when there are none.</summary>
        public int HighestLevel(BuildingDefinition definition)
        {
            int highest = 0;
            foreach (Building building in buildings)
            {
                if (building.Definition == definition && building.Level > highest)
                {
                    highest = building.Level;
                }
            }

            return highest;
        }
    }
}

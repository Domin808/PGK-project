using System;
using System.Collections.Generic;

namespace PGK
{
    /// <summary>
    /// Leads the player through the objectives one by one. An objective that is already met when its turn comes is completed at once.
    /// </summary>
    public class ObjectiveTracker
    {
        private readonly IReadOnlyList<ObjectiveDefinition> objectives;
        private readonly Inventory inventory;
        private readonly BuildingRegistry buildings;
        private int lastProgress;

        public ObjectiveTracker(IReadOnlyList<ObjectiveDefinition> objectives, Inventory inventory, BuildingRegistry buildings)
        {
            this.objectives = objectives;
            this.inventory = inventory;
            this.buildings = buildings;
            inventory.Changed += Refresh;
            buildings.Added += OnBuildingChanged;
            buildings.Changed += OnBuildingChanged;
            Refresh();
        }

        /// <summary>Raised when the current objective or its progress changes.</summary>
        public event Action Changed;

        /// <summary>Raised for each completed objective, when <see cref="Current"/> already points to the next one.</summary>
        public event Action<ObjectiveDefinition> Completed;

        /// <summary>The objective to do now. Null when all are done.</summary>
        public ObjectiveDefinition Current => CompletedCount < objectives.Count ? objectives[CompletedCount] : null;

        /// <summary>From 0 to the target of the current objective.</summary>
        public int CurrentProgress => Current == null ? 0 : Math.Min(CountFor(Current), Current.Target);

        public int CompletedCount { get; private set; }

        private void OnBuildingChanged(Building building) => Refresh();

        private void Refresh()
        {
            bool anyCompleted = false;
            while (Current != null && CountFor(Current) >= Current.Target)
            {
                ObjectiveDefinition finished = Current;
                CompletedCount++;
                anyCompleted = true;
                Completed?.Invoke(finished);
            }

            if (anyCompleted || CurrentProgress != lastProgress)
            {
                lastProgress = CurrentProgress;
                Changed?.Invoke();
            }
        }

        private int CountFor(ObjectiveDefinition objective)
        {
            return objective.Kind == ObjectiveKind.BuildingLevel
                ? buildings.HighestLevel(objective.Building)
                : inventory.CountOf(objective.Item);
        }
    }
}

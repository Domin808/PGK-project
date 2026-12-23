namespace PGK
{
    /// <summary>Why an order was refused. The comments say what <see cref="Refusal.Subject"/> holds.</summary>
    public enum RefusalReason
    {
        /// <summary>Nothing stands in the way.</summary>
        None,

        /// <summary>The player has to select the hero first.</summary>
        HeroNotSelected,

        /// <summary>Subject: the needed <see cref="ToolKind"/>.</summary>
        MissingTool,

        /// <summary><see cref="Refusal.Missing"/> lists the lacking items.</summary>
        MissingItems,

        /// <summary>Subject: the <see cref="ItemDefinition"/> that does not fit.</summary>
        InventoryFull,

        /// <summary>There is no path to the target.</summary>
        Unreachable,

        /// <summary>Something already stands where the building should go.</summary>
        PlaceTaken,

        /// <summary>The ground is too steep or too close to the water.</summary>
        BadGround,

        /// <summary>Subject: the <see cref="BuildingDefinition"/> that has to be upgraded.</summary>
        LevelTooLow,

        /// <summary>Subject: the <see cref="ItemDefinition"/> the hero can own only once.</summary>
        AlreadyOwned,

        /// <summary>The building has no further levels.</summary>
        MaxLevel,

        /// <summary>The target cannot be used right now, e.g. it is under construction.</summary>
        NotReady,

        /// <summary>The hero has full health.</summary>
        NothingToHeal
    }
}

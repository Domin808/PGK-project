namespace PGK
{
    /// <summary>What has happened to the hero's work since the last frame.</summary>
    public enum WorkResult
    {
        /// <summary>The hero is still working, or already has a new order.</summary>
        Continues,

        /// <summary>There is nothing more to do at this target.</summary>
        Finished,

        /// <summary>The target does not allow another cycle, e.g. the inventory is full. The reason has been reported.</summary>
        Refused
    }
}

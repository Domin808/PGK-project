using UnityEngine;

namespace PGK
{
    /// <summary>Questions to ask about a target before using it, because it may disappear at any moment.</summary>
    public static class InteractableExtensions
    {
        /// <summary>
        /// False for null and for an object already removed from the scene. Comparing an interface with null
        /// does not notice the latter, because it skips the check built into Unity objects.
        /// </summary>
        public static bool Exists(this IInteractable target)
        {
            return target is Object unityObject ? unityObject != null : target != null;
        }

        /// <summary>True when the target exists and there is something to do there.</summary>
        public static bool IsUsable(this IInteractable target)
        {
            return target.Exists() && target.IsAvailable;
        }
    }
}

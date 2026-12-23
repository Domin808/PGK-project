using System;
using UnityEngine;

namespace PGK
{
    /// <summary>
    /// Turns mouse clicks into orders for the hero. Reading the mouse is not implemented yet, so no orders are given.
    /// </summary>
    public class HeroInput : MonoBehaviour
    {
#pragma warning disable CS0067 // Not raised until the mouse is read.
        public event Action<IInteractable> HoveredChanged;

        /// <summary>The player has sent the hero to this point on the ground.</summary>
        public event Action<Vector3> GroundOrdered;
#pragma warning restore CS0067

        /// <summary>Set by the UI. While it returns true, clicks do not reach the world. May be null.</summary>
        public Func<bool> PointerOverUi { get; set; }

        /// <summary>The object under the cursor, or null.</summary>
        public IInteractable Hovered { get; private set; }
    }
}

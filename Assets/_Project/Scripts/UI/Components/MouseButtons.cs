using UnityEngine.UIElements;

namespace PGK.UI
{
    /// <summary>
    /// Everything in the game is done with the right mouse button, so the interface accepts it
    /// in the same way as the left one.
    /// </summary>
    internal static class MouseButtons
    {
        public static void AcceptLeftAndRight(Clickable clickable)
        {
            clickable.activators.Clear();
            clickable.activators.Add(new ManipulatorActivationFilter { button = MouseButton.LeftMouse });
            clickable.activators.Add(new ManipulatorActivationFilter { button = MouseButton.RightMouse });
        }
    }
}

using UnityEngine.UIElements;

namespace PGK.UI
{
    /// <summary>Makes an element grow for a moment, so the player notices that it has just changed.</summary>
    internal static class Pulse
    {
        private const string PulseClass = "pgk-pulse";
        private const long GrowMs = 100;

        public static void Play(VisualElement element)
        {
            element.AddToClassList(PulseClass);
            element.schedule.Execute(() => element.RemoveFromClassList(PulseClass)).StartingIn(GrowMs);
        }
    }
}

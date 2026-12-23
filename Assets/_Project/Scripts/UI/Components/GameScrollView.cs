using UnityEngine.UIElements;

namespace PGK.UI
{
    /// <summary>
    /// Vertical list that scrolls when it is too long. One notch of the mouse wheel moves it by about two rows.
    /// </summary>
    [UxmlElement]
    public partial class GameScrollView : ScrollView
    {
        // One notch of the wheel counts as three steps.
        private const float WheelStep = 30f;

        public GameScrollView()
        {
            AddToClassList("pgk-scroll");
            horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            mouseWheelScrollSize = WheelStep;
        }
    }
}

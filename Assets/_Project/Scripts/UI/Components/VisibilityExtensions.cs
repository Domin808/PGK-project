using UnityEngine.UIElements;

namespace PGK.UI
{
    internal static class VisibilityExtensions
    {
        /// <summary>A hidden element takes no space and catches no clicks.</summary>
        public static void SetVisible(this VisualElement element, bool isVisible)
        {
            element.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}

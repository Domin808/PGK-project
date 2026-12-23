using UnityEngine;
using UnityEngine.UIElements;

namespace PGK.UI
{
    /// <summary>
    /// The whole interface of the game. Owns the places on the screen that the HUD, windows and menus are added to.
    /// The places are ready before OnEnable of ordinary scripts. Empty ones never catch clicks.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(UIDocument))]
    public class GameUI : MonoBehaviour
    {
        private VisualElement root;

        /// <summary>Top left: health, resources and tools.</summary>
        public VisualElement StatusArea { get; private set; }

        /// <summary>Top right: the current objective.</summary>
        public VisualElement ObjectiveArea { get; private set; }

        /// <summary>Top centre: short messages.</summary>
        public VisualElement MessageArea { get; private set; }

        /// <summary>Bottom centre: buildings to place.</summary>
        public VisualElement BuildArea { get; private set; }

        /// <summary>Right side, below the objective: the window of a building.</summary>
        public VisualElement WindowArea { get; private set; }

        /// <summary>Bottom left: controls.</summary>
        public VisualElement HintArea { get; private set; }

        /// <summary>Whole screen, above everything else: the pause menu.</summary>
        public VisualElement OverlayArea { get; private set; }

        /// <summary>One hint for the whole game, drawn above every place.</summary>
        public CursorTooltip Tooltip { get; private set; }

        private void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;

            StatusArea = Find<VisualElement>("status-area");
            ObjectiveArea = Find<VisualElement>("objective-area");
            MessageArea = Find<VisualElement>("message-area");
            BuildArea = Find<VisualElement>("build-area");
            WindowArea = Find<VisualElement>("window-area");
            HintArea = Find<VisualElement>("hint-area");
            OverlayArea = Find<VisualElement>("overlay-area");
            Tooltip = Find<CursorTooltip>("tooltip");
        }

        /// <summary>
        /// Is there a panel, a button or another element that catches clicks at this point of the screen?
        /// Takes the pointer position from the Input System, counted from the bottom left corner.
        /// </summary>
        public bool IsPointerOver(Vector2 screenPosition)
        {
            return root?.panel != null && root.panel.Pick(ToPanelPosition(screenPosition)) != null;
        }

        /// <summary>
        /// Changes a position from the Input System, in pixels from the bottom left corner,
        /// to panel units counted from the top left corner.
        /// </summary>
        public Vector2 ToPanelPosition(Vector2 screenPosition)
        {
            var fromTop = new Vector2(screenPosition.x, Screen.height - screenPosition.y);
            return RuntimePanelUtils.ScreenToPanel(root.panel, fromTop);
        }

        private T Find<T>(string elementName) where T : VisualElement
        {
            var element = root.Q<T>(elementName);
            if (element == null)
                Debug.LogError($"GameUI.uxml has no element \"{elementName}\" of type {typeof(T).Name}.", this);

            return element;
        }
    }
}

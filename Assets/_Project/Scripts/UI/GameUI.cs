using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace PGK.UI
{
    /// <summary>
    /// The whole interface of the game. Owns the places on the screen that the HUD, windows and menus are added to.
    /// The places are ready before OnEnable of ordinary scripts. Empty ones never catch clicks.
    /// Every <see cref="GameScreen"/> on the same object is opened in Start, when the scene has a game session.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(UIDocument))]
    public class GameUI : MonoBehaviour
    {
        [SerializeField] private InputActionAsset controls;

        private InputAction cancelAction;
        private VisualElement root;
        private bool isStarted;
        private bool areScreensOpen;

        /// <summary>Whole screen, below everything else: signs that follow objects in the world.</summary>
        public VisualElement WorldArea { get; private set; }

        /// <summary>Top left: health, resources and tools.</summary>
        public VisualElement StatusArea { get; private set; }

        /// <summary>Top right: the current objective.</summary>
        public VisualElement ObjectiveArea { get; private set; }

        /// <summary>Top centre: short messages. Add them through <see cref="Messages"/>.</summary>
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

        /// <summary>Short messages for the player, e.g. "+1 Drewno" or the reason of a refusal.</summary>
        public MessageFeed Messages { get; private set; }

        /// <summary>What Esc does. A screen that can be closed with it adds its step here.</summary>
        public CancelSteps CancelSteps { get; private set; }

        /// <summary>The running game, or null in a scene without one. Known from Start on.</summary>
        public GameSession Session { get; private set; }

        private void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;

            WorldArea = Find<VisualElement>("world-area");
            StatusArea = Find<VisualElement>("status-area");
            ObjectiveArea = Find<VisualElement>("objective-area");
            MessageArea = Find<VisualElement>("message-area");
            BuildArea = Find<VisualElement>("build-area");
            WindowArea = Find<VisualElement>("window-area");
            HintArea = Find<VisualElement>("hint-area");
            OverlayArea = Find<VisualElement>("overlay-area");
            Tooltip = Find<CursorTooltip>("tooltip");
            Messages = new MessageFeed(MessageArea);
            CancelSteps = new CancelSteps();

            // The document builds its elements anew each time it is enabled, so the screens have to be opened again.
            if (isStarted)
                OpenScreens();
        }

        private void Start()
        {
            isStarted = true;
            Session = FindAnyObjectByType<GameSession>();
            OpenScreens();
        }

        private void OnDisable()
        {
            CloseScreens();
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
        /// Gives the place of the pointer in panel units, for signs next to it that are about the world.
        /// Returns false when the pointer is over the interface.
        /// </summary>
        public bool TryGetPointerOverWorld(out Vector2 panelPosition)
        {
            bool isOverWorld = Pointer.current != null && !IsPointerOverUi();
            panelPosition = isOverWorld ? ToPanelPosition(Pointer.current.position.ReadValue()) : Vector2.zero;
            return isOverWorld;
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

        private void OpenScreens()
        {
            // Without a game there is nothing to show. A missing hero has already been reported by the session.
            if (Session == null || Session.Hero == null)
                return;

            areScreensOpen = true;
            SetPointerCheck(IsPointerOverUi);
            ListenToCancel();
            foreach (GameScreen screen in GetComponents<GameScreen>())
                screen.Open(this);
        }

        private void CloseScreens()
        {
            if (!areScreensOpen)
                return;

            areScreensOpen = false;
            cancelAction.performed -= Cancel;
            cancelAction.Disable();
            foreach (GameScreen screen in GetComponents<GameScreen>())
                screen.Close();

            // When the scene is closing, the session may already be gone.
            if (Session != null)
                SetPointerCheck(null);
        }

        // Over the interface the mouse neither gives orders nor zooms the camera.
        private void SetPointerCheck(Func<bool> isPointerOverUi)
        {
            Session.Input.PointerOverUi = isPointerOverUi;
            if (Session.CameraRig != null)
                Session.CameraRig.PointerOverUi = isPointerOverUi;
        }

        private void ListenToCancel()
        {
            CancelSteps.Set(CancelStep.Resume, TryResume);
            CancelSteps.Set(CancelStep.Pause, TryPause);

            cancelAction = controls.FindAction("Interface/Cancel", throwIfNotFound: true);
            cancelAction.performed += Cancel;
            cancelAction.Enable();
        }

        private void Cancel(InputAction.CallbackContext context) => CancelSteps.Cancel();

        private bool TryResume()
        {
            bool wasPaused = Session.IsPaused;
            Session.SetPaused(false);
            return wasPaused;
        }

        private bool TryPause()
        {
            Session.SetPaused(true);
            return true;
        }

        private bool IsPointerOverUi()
        {
            return Pointer.current != null && IsPointerOver(Pointer.current.position.ReadValue());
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

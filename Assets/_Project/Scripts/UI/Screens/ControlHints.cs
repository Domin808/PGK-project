using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace PGK.UI
{
    /// <summary>
    /// The most important keys and mouse buttons in the corner of the screen. H hides and shows the list.
    /// Until the player selects the hero for the first time, the line about it stands out.
    /// </summary>
    public class ControlHints : GameScreen
    {
        private const string HiddenClass = "control-hints--hidden";
        private const string HighlightClass = "control-hints__line--highlighted";

        [SerializeField] private VisualTreeAsset layout;
        [SerializeField] private InputActionAsset controls;

        private InputAction toggleAction;
        private bool isHidden;
        private bool wasHeroSelected;

        private VisualElement panel;
        private VisualElement selectLine;
        private Label footer;

        protected override void OnOpen()
        {
            layout.CloneTree(Ui.HintArea);
            panel = Ui.HintArea.Q("control-hints");
            selectLine = panel.Q("select-hero");
            footer = panel.Q<Label>("footer");

            toggleAction = controls.FindAction("Interface/ToggleHints", throwIfNotFound: true);
            toggleAction.performed += Toggle;
            toggleAction.Enable();

            Hero.SelectionChanged += NoteSelection;
            NoteSelection(Hero.IsSelected);
            ShowOrHide();
        }

        protected override void OnClose()
        {
            toggleAction.performed -= Toggle;
            toggleAction.Disable();
            if (Hero != null)
                Hero.SelectionChanged -= NoteSelection;
        }

        private void NoteSelection(bool isSelected)
        {
            wasHeroSelected |= isSelected;
            selectLine.EnableInClassList(HighlightClass, !wasHeroSelected);
        }

        private void Toggle(InputAction.CallbackContext context)
        {
            if (Session.IsPaused)
                return;

            isHidden = !isHidden;
            ShowOrHide();
        }

        // The last line stays, so the player always knows how to bring the list back.
        private void ShowOrHide()
        {
            panel.EnableInClassList(HiddenClass, isHidden);
            footer.text = isHidden ? "Esc: pauza, H: pokaż sterowanie" : "Esc: pauza, H: schowaj listę";
        }
    }
}

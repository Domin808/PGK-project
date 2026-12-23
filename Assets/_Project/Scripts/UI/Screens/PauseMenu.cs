using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace PGK.UI
{
    /// <summary>
    /// Menu over the dimmed, stopped game. It covers the whole screen, so clicks do not reach the world.
    /// Starting again and leaving the game lose everything, so both ask first.
    /// </summary>
    public class PauseMenu : GameScreen
    {
        // The question appears right under the pointer, so the second half of a double click must not answer it.
        private const long ConfirmLockMs = 500;

        [SerializeField] private VisualTreeAsset layout;

        private VisualElement menu;
        private GamePanel panel;
        private VisualElement actions;
        private VisualElement question;
        private GameButton confirmButton;

        private Action confirmed; // Null when no question is asked.

        protected override void OnOpen()
        {
            layout.CloneTree(Ui.OverlayArea);
            menu = Ui.OverlayArea.Q("pause-menu");
            panel = menu.Q<GamePanel>("pause-panel");
            actions = menu.Q("actions");
            question = menu.Q("question");
            confirmButton = menu.Q<GameButton>("confirm");

            menu.Q<GameButton>("resume").clicked += () => Session.SetPaused(false);
            menu.Q<GameButton>("restart").clicked += () => Ask("Zacząć od nowa?", "Zacznij od nowa", Session.Restart);
            menu.Q<GameButton>("quit").clicked += () => Ask("Wyjść z gry?", "Wyjdź z gry", Quit);
            menu.Q<GameButton>("back").clicked += ShowActions;
            confirmButton.clicked += () => confirmed?.Invoke();

            Session.PausedChanged += Show;
            Ui.CancelSteps.Set(CancelStep.Question, TryStopAsking);
            Show(Session.IsPaused);
        }

        protected override void OnClose()
        {
            if (Session != null)
                Session.PausedChanged -= Show;
        }

        private void Show(bool isPaused)
        {
            ShowActions();
            menu.SetVisible(isPaused);
        }

        private void ShowActions()
        {
            confirmed = null;
            panel.Title = "Pauza";
            actions.SetVisible(true);
            question.SetVisible(false);
        }

        private void Ask(string title, string confirmText, Action onConfirmed)
        {
            confirmed = onConfirmed;
            panel.Title = title;
            confirmButton.text = confirmText;
            confirmButton.SetEnabled(false);
            confirmButton.schedule.Execute(() => confirmButton.SetEnabled(true)).StartingIn(ConfirmLockMs);
            actions.SetVisible(false);
            question.SetVisible(true);
        }

        private bool TryStopAsking()
        {
            bool wasAsking = confirmed != null;
            ShowActions();
            return wasAsking;
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.ExitPlaymode();
#else
            Application.Quit();
#endif
        }
    }
}

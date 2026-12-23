using UnityEngine;

namespace PGK.UI
{
    /// <summary>
    /// One part of the interface, e.g. the panel with health and resources. To add a new one, put its component
    /// next to <see cref="GameUI"/> in GameUI.prefab. It is opened only when there is a running game with a hero.
    /// </summary>
    [RequireComponent(typeof(GameUI))]
    public abstract class GameScreen : MonoBehaviour
    {
        /// <summary>Gives the places on the screen, the messages and the hint next to the pointer.</summary>
        protected GameUI Ui { get; private set; }

        protected GameSession Session => Ui.Session;
        protected Hero Hero => Ui.Session.Hero;

        internal void Open(GameUI ui)
        {
            Ui = ui;
            OnOpen();
        }

        internal void Close()
        {
            OnClose();
        }

        /// <summary>Build the elements, show the current state and start listening to the game.</summary>
        protected abstract void OnOpen();

        /// <summary>Stop listening to the game. The elements disappear together with the document.</summary>
        protected abstract void OnClose();
    }
}

using System;
using UnityEngine.UIElements;

namespace PGK.UI
{
    /// <summary>
    /// Button that works with the left and the right mouse button. Listen to <see cref="Button.clicked"/>:
    /// a ClickEvent callback misses the right button. SetEnabled(false) blocks it.
    /// </summary>
    [UxmlElement]
    public partial class GameButton : Button
    {
        private const string BaseClass = "pgk-button";
        private const string PrimaryClass = "pgk-button--primary";

        public GameButton() : this(null, null)
        {
        }

        public GameButton(string text, Action onClick) : base(onClick)
        {
            // Without this class none of the default button looks apply.
            RemoveFromClassList(ussClassName);
            AddToClassList(BaseClass);

            // A focused button would also react to the space bar, which moves the camera to the hero.
            focusable = false;
            MouseButtons.AcceptLeftAndRight(clickable);
            this.text = text;
        }

        /// <summary>The most important action in a window. Use it for one button at a time.</summary>
        [UxmlAttribute]
        public bool Primary
        {
            get => ClassListContains(PrimaryClass);
            set => EnableInClassList(PrimaryClass, value);
        }
    }
}

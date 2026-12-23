using System;
using UnityEngine.UIElements;

namespace PGK.UI
{
    /// <summary>
    /// Navy panel with a title and an optional ✕ button. Elements added to it land below the title.
    /// </summary>
    [UxmlElement]
    public partial class GamePanel : VisualElement
    {
        private const string NoTitleClass = "pgk-panel--no-title";

        private readonly Label titleLabel;
        private readonly GameButton closeButton;
        private readonly VisualElement content;

        public GamePanel()
        {
            AddToClassList("pgk-panel");

            var header = new VisualElement { pickingMode = PickingMode.Ignore };
            header.AddToClassList("pgk-panel__header");
            hierarchy.Add(header);

            var titleRow = new VisualElement { pickingMode = PickingMode.Ignore };
            titleRow.AddToClassList("pgk-panel__title-row");
            header.Add(titleRow);

            titleLabel = new Label { pickingMode = PickingMode.Ignore };
            titleLabel.AddToClassList("pgk-panel__title");
            titleRow.Add(titleLabel);

            closeButton = new GameButton(null, () => CloseClicked?.Invoke());
            closeButton.AddToClassList("pgk-button--square");
            var cross = new VisualElement { pickingMode = PickingMode.Ignore };
            cross.AddToClassList("pgk-icon");
            cross.AddToClassList("pgk-icon--cross");
            closeButton.Add(cross);
            titleRow.Add(closeButton);

            var stitch = new VisualElement { pickingMode = PickingMode.Ignore };
            stitch.AddToClassList("pgk-panel__stitch");
            header.Add(stitch);

            content = new VisualElement { pickingMode = PickingMode.Ignore };
            content.AddToClassList("pgk-panel__content");
            hierarchy.Add(content);

            Title = null;
            Closable = false;
        }

        /// <summary>The player pressed ✕. The panel does not close by itself.</summary>
        public event Action CloseClicked;

        public override VisualElement contentContainer => content;

        /// <summary>Without a title the whole header is hidden, also ✕.</summary>
        [UxmlAttribute]
        public string Title
        {
            get => titleLabel.text;
            set
            {
                titleLabel.text = value;
                EnableInClassList(NoTitleClass, string.IsNullOrEmpty(value));
            }
        }

        [UxmlAttribute]
        public bool Closable
        {
            get => closeButton.style.display != DisplayStyle.None;
            set => closeButton.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}

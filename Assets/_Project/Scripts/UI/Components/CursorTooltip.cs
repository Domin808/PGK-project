using UnityEngine;
using UnityEngine.UIElements;

namespace PGK.UI
{
    /// <summary>
    /// Hint next to the pointer: a title, a description and, with a ✗ mark, the reason why something is not possible.
    /// Lines without text are hidden. Never catches clicks and never leaves the screen.
    /// There is one for the whole game, so everyone who shows it says who he is and hides only his own hint.
    /// </summary>
    [UxmlElement]
    public partial class CursorTooltip : VisualElement
    {
        private const string HiddenClass = "pgk-tooltip--hidden";
        private const float PointerGap = 24f;
        private const float ScreenMargin = 8f;

        private readonly Label titleLabel;
        private readonly Label bodyLabel;
        private readonly VisualElement problemRow;
        private readonly Label problemLabel;

        private Vector2 pointer;
        private object owner;

        public CursorTooltip()
        {
            AddToClassList("pgk-tooltip");
            pickingMode = PickingMode.Ignore;

            titleLabel = new Label { pickingMode = PickingMode.Ignore };
            titleLabel.AddToClassList("pgk-tooltip__title");
            Add(titleLabel);

            bodyLabel = new Label { pickingMode = PickingMode.Ignore };
            bodyLabel.AddToClassList("pgk-tooltip__body");
            Add(bodyLabel);

            problemRow = new VisualElement { pickingMode = PickingMode.Ignore };
            problemRow.AddToClassList("pgk-tooltip__problem");
            Add(problemRow);

            var cross = new VisualElement { pickingMode = PickingMode.Ignore };
            cross.AddToClassList("pgk-icon");
            cross.AddToClassList("pgk-icon--cross");
            cross.AddToClassList("pgk-tooltip__problem-icon");
            problemRow.Add(cross);

            problemLabel = new Label { pickingMode = PickingMode.Ignore };
            problemLabel.AddToClassList("pgk-tooltip__problem-text");
            problemRow.Add(problemLabel);

            Title = null;
            Body = null;
            Problem = null;

            RegisterCallback<GeometryChangedEvent>(_ => Place());
        }

        [UxmlAttribute]
        public string Title
        {
            get => titleLabel.text;
            set => SetLine(titleLabel, titleLabel, value);
        }

        [UxmlAttribute]
        public string Body
        {
            get => bodyLabel.text;
            set => SetLine(bodyLabel, bodyLabel, value);
        }

        [UxmlAttribute]
        public string Problem
        {
            get => problemLabel.text;
            set => SetLine(problemRow, problemLabel, value);
        }

        [UxmlAttribute]
        public bool Hidden
        {
            get => ClassListContains(HiddenClass);
            set => EnableInClassList(HiddenClass, value);
        }

        /// <summary>
        /// Shows the hint next to the pointer. The position is in panel units, see <see cref="GameUI.ToPanelPosition"/>.
        /// </summary>
        public void Show(object newOwner, Vector2 panelPosition, string title, string body, string problem = null)
        {
            owner = newOwner;
            pointer = panelPosition;
            Title = title;
            Body = body;
            Problem = problem;
            Hidden = false;
            Place();
        }

        public bool IsShownBy(object candidate) => owner == candidate;

        /// <summary>Does nothing when someone else is using the hint by now.</summary>
        public void Hide(object formerOwner)
        {
            if (!IsShownBy(formerOwner))
                return;

            owner = null;
            Hidden = true;
        }

        private static void SetLine(VisualElement line, Label label, string text)
        {
            label.text = text;
            line.style.display = string.IsNullOrEmpty(text) ? DisplayStyle.None : DisplayStyle.Flex;
        }

        private void Place()
        {
            if (owner == null || parent == null)
                return;

            Rect area = parent.layout;
            float width = layout.width;
            float height = layout.height;

            // Unknown until the first layout pass, which calls this method again.
            if (float.IsNaN(width) || float.IsNaN(area.width))
                return;

            style.left = PlaceOnAxis(pointer.x, width, area.width);
            style.top = PlaceOnAxis(pointer.y, height, area.height);
        }

        // Right of or below the pointer, or on the other side of it when there is no room.
        private static float PlaceOnAxis(float pointer, float size, float areaSize)
        {
            float position = pointer + PointerGap;
            if (position + size > areaSize - ScreenMargin)
                position = pointer - PointerGap - size;

            return Mathf.Clamp(position, ScreenMargin, Mathf.Max(ScreenMargin, areaSize - ScreenMargin - size));
        }
    }
}

using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace PGK.UI
{
    /// <summary>
    /// Square with an item: its picture, the number owned and the limit. Without a name it is an empty place.
    /// </summary>
    [UxmlElement]
    public partial class ItemTile : VisualElement
    {
        private const string EmptyClass = "pgk-tile--empty";
        private const string NoneClass = "pgk-tile--none";
        private const string FullClass = "pgk-tile--full";
        private const string CountedClass = "pgk-tile--counted";
        private const string ActiveClass = "pgk-tile--active";
        private const string ClickableClass = "pgk-tile--clickable";

        private readonly ItemIcon icon;
        private readonly Label countLabel;
        private readonly Clickable clickable;

        private int count = 1;
        private int limit;

        public ItemTile()
        {
            AddToClassList("pgk-tile");

            icon = new ItemIcon();
            icon.AddToClassList("pgk-tile__icon");
            Add(icon);

            countLabel = new Label { pickingMode = PickingMode.Ignore };
            countLabel.AddToClassList("pgk-tile__count");
            Add(countLabel);

            var marker = new VisualElement { pickingMode = PickingMode.Ignore };
            marker.AddToClassList("pgk-tile__marker");
            Add(marker);

            clickable = new Clickable(() => Clicked?.Invoke());
            MouseButtons.AcceptLeftAndRight(clickable);

            Refresh();
        }

        /// <summary>Left or right click. Works only when <see cref="IsClickable"/> is set.</summary>
        public event Action Clicked;

        [UxmlAttribute]
        public Sprite Icon
        {
            get => icon.Sprite;
            set => icon.Sprite = value;
        }

        [UxmlAttribute]
        public string ItemName
        {
            get => icon.ItemName;
            set
            {
                icon.ItemName = value;
                Refresh();
            }
        }

        [UxmlAttribute]
        public int Count
        {
            get => count;
            set
            {
                count = value;
                Refresh();
            }
        }

        /// <summary>Largest number the hero can carry, shown as "12/50". Zero hides it.</summary>
        [UxmlAttribute]
        public int Limit
        {
            get => limit;
            set
            {
                limit = value;
                Refresh();
            }
        }

        /// <summary>Marks the item in use, e.g. the tool in the hero's hand.</summary>
        [UxmlAttribute]
        public bool IsActive
        {
            get => ClassListContains(ActiveClass);
            set => EnableInClassList(ActiveClass, value);
        }

        /// <summary>Only a clickable tile reacts to the pointer, so the player knows which ones do something.</summary>
        [UxmlAttribute]
        public bool IsClickable
        {
            get => clickable.target == this;
            set
            {
                if (value == IsClickable)
                    return;

                EnableInClassList(ClickableClass, value);
                if (value)
                    this.AddManipulator(clickable);
                else
                    this.RemoveManipulator(clickable);
            }
        }

        private void Refresh()
        {
            bool isEmpty = string.IsNullOrEmpty(ItemName);

            // One piece of something without a limit is a tool. Its picture says enough.
            bool isCounted = !isEmpty && (limit > 0 || count != 1);

            EnableInClassList(EmptyClass, isEmpty);
            EnableInClassList(NoneClass, !isEmpty && count <= 0);
            EnableInClassList(FullClass, !isEmpty && limit > 0 && count >= limit);
            EnableInClassList(CountedClass, isCounted);
            countLabel.text = limit > 0 ? $"{count}/{limit}" : count.ToString();
        }
    }
}

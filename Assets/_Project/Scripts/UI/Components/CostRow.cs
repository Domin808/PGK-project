using UnityEngine;
using UnityEngine.UIElements;

namespace PGK.UI
{
    /// <summary>
    /// One ingredient of a cost: picture, name, "owned/needed" and a ✓ or ✗ mark.
    /// </summary>
    [UxmlElement]
    public partial class CostRow : VisualElement
    {
        private const string MissingClass = "pgk-cost--missing";
        private const string CompactClass = "pgk-cost--compact";
        private const string CheckClass = "pgk-icon--check";
        private const string CrossClass = "pgk-icon--cross";

        private readonly ItemIcon icon;
        private readonly Label nameLabel;
        private readonly Label amountLabel;
        private readonly VisualElement mark;

        private int owned;
        private int needed;

        public CostRow()
        {
            AddToClassList("pgk-cost");
            pickingMode = PickingMode.Ignore;

            icon = new ItemIcon();
            icon.AddToClassList("pgk-cost__icon");
            Add(icon);

            nameLabel = new Label { pickingMode = PickingMode.Ignore };
            nameLabel.AddToClassList("pgk-cost__name");
            Add(nameLabel);

            amountLabel = new Label { pickingMode = PickingMode.Ignore };
            amountLabel.AddToClassList("pgk-cost__amount");
            Add(amountLabel);

            mark = new VisualElement { pickingMode = PickingMode.Ignore };
            mark.AddToClassList("pgk-icon");
            mark.AddToClassList("pgk-cost__mark");
            Add(mark);

            Refresh();
        }

        public CostRow(Sprite sprite, string itemName, int owned, int needed) : this()
        {
            Icon = sprite;
            ItemName = itemName;
            this.owned = owned;
            this.needed = needed;
            Refresh();
        }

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
                nameLabel.text = value;
            }
        }

        [UxmlAttribute]
        public int Owned
        {
            get => owned;
            set
            {
                owned = value;
                Refresh();
            }
        }

        [UxmlAttribute]
        public int Needed
        {
            get => needed;
            set
            {
                needed = value;
                Refresh();
            }
        }

        /// <summary>Hides the name, so that the row fits on a button.</summary>
        [UxmlAttribute]
        public bool Compact
        {
            get => ClassListContains(CompactClass);
            set => EnableInClassList(CompactClass, value);
        }

        private void Refresh()
        {
            bool isEnough = owned >= needed;
            amountLabel.text = $"{owned}/{needed}";
            EnableInClassList(MissingClass, !isEnough);
            mark.EnableInClassList(CheckClass, isEnough);
            mark.EnableInClassList(CrossClass, !isEnough);
        }
    }
}

using UnityEngine;
using UnityEngine.UIElements;

namespace PGK.UI
{
    public enum ValueBarKind
    {
        Progress,
        Health
    }

    /// <summary>
    /// Bar with a label and a number: "60/100" or, with <see cref="ShowPercent"/>, "60%".
    /// </summary>
    [UxmlElement]
    public partial class ValueBar : VisualElement
    {
        private const string HealthClass = "pgk-bar--health";
        private const string CompactClass = "pgk-bar--compact";

        // 0.53 * 100 is a hair below 53, and rounding down would show 52.
        private const float RoundingError = 0.001f;

        private readonly Label titleLabel;
        private readonly Label numberLabel;
        private readonly VisualElement fill;

        private float value;
        private float maxValue = 1f;
        private bool showPercent;

        public ValueBar()
        {
            AddToClassList("pgk-bar");
            pickingMode = PickingMode.Ignore;

            var header = new VisualElement { pickingMode = PickingMode.Ignore };
            header.AddToClassList("pgk-bar__header");
            Add(header);

            var icon = new VisualElement { pickingMode = PickingMode.Ignore };
            icon.AddToClassList("pgk-icon");
            icon.AddToClassList("pgk-icon--heart");
            icon.AddToClassList("pgk-bar__icon");
            header.Add(icon);

            titleLabel = new Label { pickingMode = PickingMode.Ignore };
            titleLabel.AddToClassList("pgk-bar__label");
            header.Add(titleLabel);

            numberLabel = new Label { pickingMode = PickingMode.Ignore };
            numberLabel.AddToClassList("pgk-bar__number");
            header.Add(numberLabel);

            var track = new VisualElement { pickingMode = PickingMode.Ignore };
            track.AddToClassList("pgk-bar__track");
            Add(track);

            fill = new VisualElement { pickingMode = PickingMode.Ignore };
            fill.AddToClassList("pgk-bar__fill");
            track.Add(fill);

            Refresh();
        }

        [UxmlAttribute]
        public string Title
        {
            get => titleLabel.text;
            set => titleLabel.text = value;
        }

        [UxmlAttribute]
        public float Value
        {
            get => value;
            set
            {
                this.value = value;
                Refresh();
            }
        }

        [UxmlAttribute]
        public float MaxValue
        {
            get => maxValue;
            set
            {
                maxValue = value;
                Refresh();
            }
        }

        [UxmlAttribute]
        public bool ShowPercent
        {
            get => showPercent;
            set
            {
                showPercent = value;
                Refresh();
            }
        }

        [UxmlAttribute]
        public ValueBarKind Kind
        {
            get => ClassListContains(HealthClass) ? ValueBarKind.Health : ValueBarKind.Progress;
            set => EnableInClassList(HealthClass, value == ValueBarKind.Health);
        }

        /// <summary>Only the bar, without the label and the number.</summary>
        [UxmlAttribute]
        public bool Compact
        {
            get => ClassListContains(CompactClass);
            set => EnableInClassList(CompactClass, value);
        }

        private void Refresh()
        {
            float share = maxValue > 0f ? Mathf.Clamp01(value / maxValue) : 0f;
            fill.style.width = Length.Percent(share * 100f);

            // Percents are rounded down, so 100% means done. Other values are rounded up, so a sliver of health never reads as zero.
            numberLabel.text = showPercent
                ? $"{Mathf.FloorToInt(share * 100f + RoundingError)}%"
                : $"{Mathf.CeilToInt(Mathf.Max(0f, value))}/{Mathf.CeilToInt(maxValue)}";
        }
    }
}

using UnityEngine;
using UnityEngine.UIElements;

namespace PGK.UI
{
    public enum MessageKind
    {
        Info,
        Success,
        Warning,
        Error
    }

    /// <summary>
    /// Short message with a sign of its kind, or with the picture of an item when there is one.
    /// Never catches clicks. How long it stays is up to whoever shows it.
    /// </summary>
    [UxmlElement]
    public partial class MessageBubble : VisualElement
    {
        private const string HiddenClass = "pgk-message--hidden";
        private const long RemoveDelayMs = 220;

        private static readonly string[] KindClasses =
        {
            "pgk-message--info", "pgk-message--success", "pgk-message--warning", "pgk-message--error"
        };

        private static readonly string[] IconClasses =
        {
            "pgk-icon--info", "pgk-icon--check", "pgk-icon--warning", "pgk-icon--cross"
        };

        private readonly VisualElement sign;
        private readonly ItemIcon itemIcon;
        private readonly Label label;
        private MessageKind kind;

        public MessageBubble()
        {
            AddToClassList("pgk-message");
            pickingMode = PickingMode.Ignore;

            sign = new VisualElement { pickingMode = PickingMode.Ignore };
            sign.AddToClassList("pgk-icon");
            sign.AddToClassList("pgk-message__icon");
            Add(sign);

            itemIcon = new ItemIcon();
            itemIcon.AddToClassList("pgk-message__icon");
            Add(itemIcon);

            label = new Label { pickingMode = PickingMode.Ignore };
            label.AddToClassList("pgk-message__text");
            Add(label);

            Kind = MessageKind.Info;
            Icon = null;
        }

        public MessageBubble(MessageKind kind, string text, Sprite icon = null) : this()
        {
            Kind = kind;
            Text = text;
            Icon = icon;
        }

        [UxmlAttribute]
        public string Text
        {
            get => label.text;
            set => label.text = value;
        }

        [UxmlAttribute]
        public MessageKind Kind
        {
            get => kind;
            set
            {
                kind = value;
                for (int i = 0; i < KindClasses.Length; i++)
                {
                    EnableInClassList(KindClasses[i], i == (int)kind);
                    sign.EnableInClassList(IconClasses[i], i == (int)kind);
                }
            }
        }

        [UxmlAttribute]
        public Sprite Icon
        {
            get => itemIcon.Sprite;
            set
            {
                itemIcon.Sprite = value;
                itemIcon.style.display = value != null ? DisplayStyle.Flex : DisplayStyle.None;
                sign.style.display = value != null ? DisplayStyle.None : DisplayStyle.Flex;
            }
        }

        /// <summary>Adds the bubble to the parent and lets it slide in.</summary>
        public void ShowIn(VisualElement parent)
        {
            AddToClassList(HiddenClass);
            parent.Add(this);

            // The hidden look has to be applied first, otherwise there is nothing to animate from.
            schedule.Execute(() => RemoveFromClassList(HiddenClass)).StartingIn(20);
        }

        /// <summary>Lets the bubble fade out and removes it.</summary>
        public void Dismiss()
        {
            AddToClassList(HiddenClass);
            schedule.Execute(RemoveFromHierarchy).StartingIn(RemoveDelayMs);
        }
    }
}

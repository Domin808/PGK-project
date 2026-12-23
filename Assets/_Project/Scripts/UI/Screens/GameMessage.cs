using UnityEngine;

namespace PGK.UI
{
    /// <summary>One message on the screen, managed by <see cref="MessageQueue"/>.</summary>
    public class GameMessage
    {
        private readonly string text;

        public GameMessage(MessageKind kind, string text, Sprite icon = null)
        {
            Kind = kind;
            Icon = icon;
            this.text = text;
        }

        public GameMessage(ItemDefinition item, int amount)
        {
            Kind = MessageKind.Success;
            Icon = item.Icon;
            Item = item;
            Amount = amount;
        }

        public MessageKind Kind { get; }
        public Sprite Icon { get; }

        /// <summary>The item the hero has got, or null when the message is about something else.</summary>
        public ItemDefinition Item { get; }

        /// <summary>Pieces of <see cref="Item"/>, counted up while the message is on the screen.</summary>
        public int Amount { get; internal set; }

        public string Text => Item != null ? $"+{Amount} {Item.DisplayName}" : text;

        /// <summary>When the message appeared or was last renewed, in seconds.</summary>
        public float ShownAt { get; internal set; }
    }
}

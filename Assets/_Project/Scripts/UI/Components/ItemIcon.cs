using UnityEngine;
using UnityEngine.UIElements;

namespace PGK.UI
{
    /// <summary>
    /// Picture of an item. Shows the first two letters of the name as long as there is no picture.
    /// </summary>
    [UxmlElement]
    public partial class ItemIcon : VisualElement
    {
        private const int LetterCount = 2;

        private readonly Label letters;
        private Sprite sprite;
        private string itemName;

        public ItemIcon()
        {
            AddToClassList("pgk-item-icon");
            pickingMode = PickingMode.Ignore;

            letters = new Label { pickingMode = PickingMode.Ignore };
            letters.AddToClassList("pgk-item-icon__letters");
            Add(letters);
        }

        [UxmlAttribute]
        public Sprite Sprite
        {
            get => sprite;
            set
            {
                sprite = value;
                Refresh();
            }
        }

        [UxmlAttribute]
        public string ItemName
        {
            get => itemName;
            set
            {
                itemName = value;
                Refresh();
            }
        }

        public static string LettersOf(string itemName)
        {
            string trimmed = itemName?.Trim() ?? string.Empty;
            return trimmed.Length <= LetterCount ? trimmed : trimmed.Substring(0, LetterCount);
        }

        private void Refresh()
        {
            bool hasSprite = sprite != null;
            style.backgroundImage = hasSprite ? Background.FromSprite(sprite) : StyleKeyword.None;
            letters.text = hasSprite ? string.Empty : LettersOf(itemName);
        }
    }
}

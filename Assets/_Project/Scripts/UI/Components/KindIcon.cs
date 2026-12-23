using UnityEngine.UIElements;

namespace PGK.UI
{
    /// <summary>Sign of a kind of message, so that its colour is not the only information.</summary>
    [UxmlElement]
    public partial class KindIcon : VisualElement
    {
        private static readonly string[] KindClasses =
        {
            "pgk-icon--info", "pgk-icon--check", "pgk-icon--warning", "pgk-icon--cross"
        };

        private MessageKind kind;

        public KindIcon()
        {
            AddToClassList("pgk-icon");
            pickingMode = PickingMode.Ignore;
            Kind = MessageKind.Info;
        }

        [UxmlAttribute]
        public MessageKind Kind
        {
            get => kind;
            set
            {
                kind = value;
                for (int i = 0; i < KindClasses.Length; i++)
                    EnableInClassList(KindClasses[i], i == (int)kind);
            }
        }
    }
}

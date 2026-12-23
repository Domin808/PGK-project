using System.Collections.Generic;
using System.Linq;

namespace PGK.UI
{
    /// <summary>
    /// The only place with the words for refusals. Names come from the data files and stand after a colon,
    /// because the game does not know how to decline them.
    /// </summary>
    public static class RefusalText
    {
        /// <summary>What to tell the player. Empty when nothing was refused.</summary>
        public static string For(Refusal refusal)
        {
            string name = NameOf(refusal.Subject);
            switch (refusal.Reason)
            {
                case RefusalReason.None:
                    return string.Empty;
                case RefusalReason.HeroNotSelected:
                    return "Najpierw zaznacz bohatera lewym przyciskiem";
                case RefusalReason.MissingTool:
                    return name == null ? "Brakuje narzędzia" : $"Potrzebujesz narzędzia: {StartLowercase(name)}";
                case RefusalReason.MissingItems:
                    return refusal.Missing.Count == 0 ? "Brakuje surowców" : $"Brakuje: {ListOf(refusal.Missing)}";
                case RefusalReason.InventoryFull:
                    return name == null ? "Nie uniesiesz więcej" : $"Nie uniesiesz więcej: {name}";
                case RefusalReason.Unreachable:
                    return "Tam nie da się dojść";
                case RefusalReason.PlaceTaken:
                    return "To miejsce jest zajęte";
                case RefusalReason.BadGround:
                    return "Tu nie da się budować: za stromo albo za blisko wody";
                case RefusalReason.LevelTooLow:
                    return name == null ? "Najpierw ulepsz budynek" : $"Najpierw ulepsz budynek: {StartLowercase(name)}";
                case RefusalReason.AlreadyOwned:
                    return name == null ? "Już to masz" : $"Już to masz: {name}";
                case RefusalReason.MaxLevel:
                    return "To już najwyższy poziom";
                case RefusalReason.NotReady:
                    return "To jeszcze nie jest gotowe do użycia";
                case RefusalReason.NothingToHeal:
                    return "Bohater ma już pełne zdrowie";
                default:
                    return "Tego nie da się teraz zrobić";
            }
        }

        /// <summary>How serious the refusal is. Decides about the colour and the sign of the message.</summary>
        public static MessageKind KindOf(RefusalReason reason)
        {
            switch (reason)
            {
                case RefusalReason.HeroNotSelected:
                case RefusalReason.AlreadyOwned:
                case RefusalReason.MaxLevel:
                case RefusalReason.NothingToHeal:
                    return MessageKind.Info;
                case RefusalReason.InventoryFull:
                case RefusalReason.NotReady:
                    return MessageKind.Warning;
                default:
                    return MessageKind.Error;
            }
        }

        private static string ListOf(IReadOnlyList<ItemAmount> items)
        {
            return string.Join(", ", items.Select(entry => $"{NameOf(entry.Item)} {entry.Amount}"));
        }

        // A data file without a name still has to be recognisable.
        internal static string NameOf(GameDefinition definition)
        {
            if (definition == null)
                return null;

            return string.IsNullOrEmpty(definition.DisplayName) ? definition.Id : definition.DisplayName;
        }

        internal static string StartLowercase(string name) => char.ToLowerInvariant(name[0]) + name.Substring(1);
    }
}

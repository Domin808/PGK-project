using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace PGK.UI
{
    /// <summary>
    /// Shows short messages at the top of the screen. <see cref="MessageQueue"/> decides how many and for how long.
    /// </summary>
    public class MessageFeed
    {
        private readonly VisualElement place;
        private readonly MessageQueue queue = new();
        private readonly Dictionary<GameMessage, MessageBubble> bubbles = new();
        private IVisualElementScheduledItem cleaning;

        public MessageFeed(VisualElement place)
        {
            this.place = place;
            queue.Added += AddBubble;
            queue.Renewed += RenewBubble;
            queue.Removed += RemoveBubble;
        }

        // Messages disappear also while the game is paused.
        private static float Now => Time.unscaledTime;

        public void Show(MessageKind kind, string text, Sprite icon = null)
        {
            queue.Show(kind, text, Now, icon);
            PlanCleaning();
        }

        /// <summary>For example "+1 Drewno". Further pieces are added to the same message.</summary>
        public void ShowGain(ItemDefinition item, int amount)
        {
            queue.ShowGain(item, amount, Now);
            PlanCleaning();
        }

        /// <summary>Tells the player why something cannot be done.</summary>
        public void ShowRefusal(Refusal refusal)
        {
            Show(RefusalText.KindOf(refusal.Reason), RefusalText.For(refusal));
        }

        private void RemoveExpired()
        {
            queue.RemoveExpired(Now);
            PlanCleaning();
        }

        // Wakes up only when a message is due to disappear, not in every frame.
        private void PlanCleaning()
        {
            // A task cannot be planned again while it is running, so each plan is a new one.
            cleaning?.Pause();
            if (queue.TryGetTimeToNextRemoval(Now, out float seconds))
                cleaning = place.schedule.Execute(RemoveExpired).StartingIn(Mathf.Max(0, Mathf.CeilToInt(seconds * 1000f)));
        }

        private void AddBubble(GameMessage message)
        {
            // Bubbles that are still fading out make room at once, so there are never too many.
            if (place.childCount >= MessageQueue.MaxVisible)
                place.Children().Except(bubbles.Values).ToList().ForEach(place.Remove);

            var bubble = new MessageBubble(message.Kind, message.Text, message.Icon);
            bubbles.Add(message, bubble);
            bubble.ShowIn(place);
        }

        private void RenewBubble(GameMessage message)
        {
            MessageBubble bubble = bubbles[message];
            bubble.Text = message.Text;
            Pulse.Play(bubble);
        }

        private void RemoveBubble(GameMessage message)
        {
            bubbles.Remove(message, out MessageBubble bubble);
            bubble.Dismiss();
        }
    }
}

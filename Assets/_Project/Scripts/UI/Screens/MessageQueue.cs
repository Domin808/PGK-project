using System;
using System.Collections.Generic;
using UnityEngine;

namespace PGK.UI
{
    /// <summary>
    /// Decides which messages are on the screen and for how long. Knows nothing about their look and takes the time
    /// from the caller, so its rules can be tested without a screen.
    /// </summary>
    public class MessageQueue
    {
        public const int MaxVisible = 4;
        public const float VisibleSeconds = 3f;

        /// <summary>The same text, e.g. a refusal, is not repeated more often than this.</summary>
        public const float RepeatGapSeconds = 1f;

        private readonly List<GameMessage> visible = new();
        private readonly Dictionary<string, float> shownTexts = new();

        public event Action<GameMessage> Added;

        /// <summary>A message that is already visible has a new amount or has been repeated.</summary>
        public event Action<GameMessage> Renewed;

        public event Action<GameMessage> Removed;

        /// <summary>From the oldest to the newest.</summary>
        public IReadOnlyList<GameMessage> Visible => visible;

        public void Show(MessageKind kind, string text, float now, Sprite icon = null)
        {
            if (string.IsNullOrEmpty(text))
                return;

            if (shownTexts.TryGetValue(text, out float lastTime) && now - lastTime < RepeatGapSeconds)
                return;

            shownTexts[text] = now;
            GameMessage same = visible.Find(message => message.Item == null && message.Text == text);
            if (same == null)
                Add(new GameMessage(kind, text, icon), now);
            else
                Renew(same, now);
        }

        /// <summary>Items the hero has got. Further pieces are added to the message that is still visible.</summary>
        public void ShowGain(ItemDefinition item, int amount, float now)
        {
            GameMessage same = visible.Find(message => message.Item == item);
            if (same == null)
            {
                Add(new GameMessage(item, amount), now);
                return;
            }

            same.Amount += amount;
            Renew(same, now);
        }

        public void RemoveExpired(float now)
        {
            for (int i = visible.Count - 1; i >= 0; i--)
            {
                if (now - visible[i].ShownAt >= VisibleSeconds)
                    RemoveAt(i);
            }

            if (visible.Count == 0)
                shownTexts.Clear();
        }

        /// <summary>How long until the next message is due to disappear.</summary>
        /// <returns>False when there is no message on the screen.</returns>
        public bool TryGetTimeToNextRemoval(float now, out float seconds)
        {
            seconds = float.MaxValue;
            foreach (GameMessage message in visible)
                seconds = Mathf.Min(seconds, message.ShownAt + VisibleSeconds - now);

            return visible.Count > 0;
        }

        private void Add(GameMessage message, float now)
        {
            if (visible.Count >= MaxVisible)
                RemoveAt(IndexOfLongestVisible());

            message.ShownAt = now;
            visible.Add(message);
            Added?.Invoke(message);
        }

        private void Renew(GameMessage message, float now)
        {
            message.ShownAt = now;
            Renewed?.Invoke(message);
        }

        private void RemoveAt(int index)
        {
            GameMessage message = visible[index];
            visible.RemoveAt(index);
            Removed?.Invoke(message);
        }

        // A renewed message is as fresh as a new one, so the first on the list is not always the one to go.
        private int IndexOfLongestVisible()
        {
            int index = 0;
            for (int i = 1; i < visible.Count; i++)
            {
                if (visible[i].ShownAt < visible[index].ShownAt)
                    index = i;
            }

            return index;
        }
    }
}

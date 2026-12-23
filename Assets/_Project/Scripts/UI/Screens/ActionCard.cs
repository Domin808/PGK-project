using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PGK.UI
{
    /// <summary>
    /// One thing to do in a building: what it is, what it costs and how long it takes, with a button that starts it.
    /// When the button does not work, the card says why.
    /// </summary>
    public class ActionCard : VisualElement
    {
        private const string BusyClass = "action-card--busy";
        private const string DoneClass = "action-card--done";
        private const string NoReasonClass = "action-card--no-reason";

        private readonly GameButton button;
        private readonly CostList cost;
        private readonly ValueBar progress;
        private readonly KindIcon reasonIcon;
        private readonly Label reasonLabel;

        public ActionCard(Sprite icon, string title, string description, float seconds, IReadOnlyList<ItemAmount> cost, string buttonText)
        {
            AddToClassList("pgk-card");
            AddToClassList("action-card");
            pickingMode = PickingMode.Ignore;

            VisualElement header = AddBox(this, "action-card__header");
            var picture = new ItemIcon { Sprite = icon, ItemName = title };
            picture.AddToClassList("action-card__icon");
            header.Add(picture);

            VisualElement texts = AddBox(header, "action-card__texts");
            VisualElement titleRow = AddBox(texts, "action-card__title-row");
            AddLabel(titleRow, title, "pgk-text", "pgk-text--strong", "action-card__title");
            AddLabel(titleRow, $"{seconds:0.#} s", "pgk-text", "pgk-text--small", "pgk-text--muted", "action-card__time");
            AddLabel(texts, description, "pgk-text", "pgk-text--small", "pgk-text--muted");

            VisualElement footer = AddBox(this, "action-card__footer");
            this.cost = new CostList(cost);
            this.cost.AddToClassList("action-card__cost");
            footer.Add(this.cost);

            progress = new ValueBar { ShowPercent = true };
            progress.AddToClassList("action-card__progress");
            footer.Add(progress);

            button = new GameButton(buttonText, () => Clicked?.Invoke()) { Primary = true };
            button.AddToClassList("action-card__button");
            footer.Add(button);

            VisualElement reason = AddBox(this, "action-card__reason");
            reasonIcon = new KindIcon();
            reason.Add(reasonIcon);
            reasonLabel = AddLabel(reason, string.Empty, "pgk-text", "pgk-text--small", "action-card__reason-text");
        }

        /// <summary>The player wants it done. Raised only when nothing stands in the way.</summary>
        public event Action Clicked;

        /// <summary>How much of the work is done, from 0 to 1. Visible after <see cref="ShowBusy"/>.</summary>
        public float Progress
        {
            get => progress.Value;
            set => progress.Value = value;
        }

        /// <summary>Shows what is needed and whether it can be done now.</summary>
        /// <param name="refusal">Why it cannot be done, or <see cref="Refusal.None"/>.</param>
        public void Show(Refusal refusal, Inventory inventory)
        {
            // There is nothing more to do about a tool the hero already has, so its price would only take up space.
            bool isDone = refusal.Reason == RefusalReason.AlreadyOwned;

            cost.ShowOwned(inventory);
            button.SetEnabled(refusal.IsNone);
            reasonLabel.text = RefusalText.For(refusal);
            reasonIcon.Kind = isDone ? MessageKind.Success : RefusalText.KindOf(refusal.Reason);
            SetLook(isBusy: false, isDone, hasReason: !refusal.IsNone);
        }

        /// <summary>Shows a bar with the given name instead of the cost.</summary>
        public void ShowBusy(string workName)
        {
            progress.Title = workName;
            button.SetEnabled(false);
            reasonLabel.text = string.Empty;
            SetLook(isBusy: true, isDone: false, hasReason: false);
        }

        private void SetLook(bool isBusy, bool isDone, bool hasReason)
        {
            EnableInClassList(BusyClass, isBusy);
            EnableInClassList(DoneClass, isDone);
            EnableInClassList(NoReasonClass, !hasReason);
        }

        private static VisualElement AddBox(VisualElement parent, string className)
        {
            var box = new VisualElement { pickingMode = PickingMode.Ignore };
            box.AddToClassList(className);
            parent.Add(box);
            return box;
        }

        private static Label AddLabel(VisualElement parent, string text, params string[] classNames)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            foreach (string className in classNames)
                label.AddToClassList(className);

            parent.Add(label);
            return label;
        }
    }
}

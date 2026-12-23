using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PGK.UI
{
    /// <summary>
    /// The objective to do now. A completed one stays for a moment with a ✓ mark, and then the next one takes its place.
    /// </summary>
    public class ObjectivePanel : GameScreen
    {
        private const long CompletedVisibleMs = 2500;
        private const string DoneClass = "objective--done";

        [SerializeField] private VisualTreeAsset layout;

        // One action can complete several objectives at once, and each of them deserves its ✓.
        private readonly Queue<(ObjectiveDefinition objective, int number)> completed = new();

        private ObjectiveTracker objectives;
        private bool isShowingCompleted;

        private GamePanel panel;
        private Label goal;
        private Label description;
        private ValueBar progress;

        protected override void OnOpen()
        {
            layout.CloneTree(Ui.ObjectiveArea);
            panel = Ui.ObjectiveArea.Q<GamePanel>("objective-panel");
            goal = panel.Q<Label>("goal");
            description = panel.Q<Label>("description");
            progress = panel.Q<ValueBar>("progress");

            objectives = Session.Objectives;
            objectives.Completed += AddCompleted;
            objectives.Changed += Refresh;

            completed.Clear();
            ShowNext();
        }

        protected override void OnClose()
        {
            objectives.Completed -= AddCompleted;
            objectives.Changed -= Refresh;
        }

        private void AddCompleted(ObjectiveDefinition objective)
        {
            completed.Enqueue((objective, objectives.CompletedCount));
            if (!isShowingCompleted)
                ShowNext();
        }

        private void Refresh()
        {
            if (!isShowingCompleted)
                ShowCurrent();
        }

        private void ShowNext()
        {
            isShowingCompleted = completed.Count > 0;
            if (!isShowingCompleted)
            {
                ShowCurrent();
                return;
            }

            (ObjectiveDefinition objective, int number) = completed.Dequeue();
            Show(TitleFor(number), objective.DisplayName, "Wykonane!", isDone: true);
            Pulse.Play(panel);
            panel.schedule.Execute(ShowNext).StartingIn(CompletedVisibleMs);
        }

        private void ShowCurrent()
        {
            ObjectiveDefinition current = objectives.Current;
            if (current == null)
            {
                Show(null, "Wszystkie cele wykonane. Rozbudowuj osadę dalej", null, isDone: true);
                return;
            }

            Show(TitleFor(objectives.CompletedCount + 1), current.DisplayName, current.Description, isDone: false);
            if (current.Target > 1)
                ShowProgress(current);
        }

        private void ShowProgress(ObjectiveDefinition objective)
        {
            progress.Title = objective.Kind == ObjectiveKind.BuildingLevel ? "Poziom" : RefusalText.NameOf(objective.Item);
            progress.MaxValue = objective.Target;
            progress.Value = objectives.CurrentProgress;
            progress.SetVisible(true);
        }

        private void Show(string title, string goalText, string descriptionText, bool isDone)
        {
            panel.Title = title;
            panel.EnableInClassList(DoneClass, isDone);
            goal.text = goalText;
            description.text = descriptionText;
            description.SetVisible(!string.IsNullOrEmpty(descriptionText));
            progress.SetVisible(false);
        }

        private string TitleFor(int number) => $"Cel {number} z {Session.Catalog.Objectives.Count}";
    }
}

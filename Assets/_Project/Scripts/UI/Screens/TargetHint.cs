using UnityEngine;

namespace PGK.UI
{
    /// <summary>
    /// Text next to the pointer about the object below it: its name, what the right button does with it
    /// and what the hero lacks to do it.
    /// </summary>
    public class TargetHint : GameScreen
    {
        private HeroInput input;
        private bool hasTarget;
        private string title;
        private string body;
        private string problem;

        protected override void OnOpen()
        {
            input = Session.Input;
            input.HoveredChanged += RefreshAfterHover;
            Session.Buildings.Changed += RefreshAfterBuilding;
            Hero.SelectionChanged += RefreshAfterSelection;
            Hero.Inventory.Changed += Refresh;
            Refresh();
        }

        protected override void OnClose()
        {
            input.HoveredChanged -= RefreshAfterHover;
            input = null;
            if (Hero == null)
                return;

            Session.Buildings.Changed -= RefreshAfterBuilding;
            Hero.SelectionChanged -= RefreshAfterSelection;
            Hero.Inventory.Changed -= Refresh;
        }

        private void RefreshAfterHover(IInteractable hovered) => Refresh();

        private void RefreshAfterBuilding(Building building) => Refresh();

        private void RefreshAfterSelection(bool isSelected) => Refresh();

        private void Refresh()
        {
            IInteractable target = input.Hovered;
            hasTarget = target != null;
            if (!hasTarget)
            {
                Ui.Tooltip.Hide(this);
                return;
            }

            title = target.DisplayName;
            body = TargetText.ActionFor(target, Hero.IsSelected);
            problem = TargetText.ProblemFor(target.CanWork(Hero));
        }

        // Only the place changes here. The text changes in Refresh.
        private void Update()
        {
            if (input == null || !hasTarget)
                return;

            // While a building is being placed, the right button does not reach the objects.
            if (!Session.Placer.IsPlacing && Ui.TryGetPointerOverWorld(out Vector2 position))
                Ui.Tooltip.Show(this, position, title, body, problem);
            else
                Ui.Tooltip.Hide(this);
        }
    }
}

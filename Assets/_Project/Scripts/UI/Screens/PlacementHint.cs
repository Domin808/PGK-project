using UnityEngine;

namespace PGK.UI
{
    /// <summary>
    /// Text next to the pointer while the player picks a place for a building: which button to press,
    /// or why the building cannot stand here.
    /// </summary>
    public class PlacementHint : GameScreen
    {
        private const string CanPlaceText = "PPM: postaw, Esc: anuluj";
        private const string CannotPlaceText = "Esc: anuluj";

        private BuildingPlacer placer;
        private string title;
        private string body;
        private string problem;

        protected override void OnOpen()
        {
            placer = Session.Placer;
            placer.Changed += Refresh;
            Hero.SelectionChanged += RefreshAfterSelection;
            Refresh();
        }

        protected override void OnClose()
        {
            placer.Changed -= Refresh;
            placer = null;
            if (Hero != null)
                Hero.SelectionChanged -= RefreshAfterSelection;
        }

        private void RefreshAfterSelection(bool isSelected) => Refresh();

        private void Refresh()
        {
            if (!placer.IsPlacing)
            {
                Ui.Tooltip.Hide(this);
                return;
            }

            Refusal refusal = placer.Problem;

            // The right button does nothing without a selected hero, so the hint must not promise that it does.
            if (refusal.IsNone && !Hero.IsSelected)
                refusal = new Refusal(RefusalReason.HeroNotSelected);

            title = placer.Current.Levels[0].DisplayName;
            body = refusal.IsNone ? CanPlaceText : CannotPlaceText;
            problem = RefusalText.For(refusal);
        }

        // Only the place changes here. The text changes in Refresh.
        private void Update()
        {
            if (placer == null || !placer.IsPlacing)
                return;

            if (Ui.TryGetPointerOverWorld(out Vector2 position))
                Ui.Tooltip.Show(this, position, title, body, problem);
            else
                Ui.Tooltip.Hide(this);
        }
    }
}

using UnityEngine.UIElements;

namespace PGK.UI
{
    /// <summary>
    /// Shows the shared hint while the pointer is over an element: element.AddManipulator(new HoverTooltip(...)).
    /// </summary>
    public class HoverTooltip : Manipulator
    {
        private readonly CursorTooltip tooltip;
        private readonly string title;
        private readonly string body;
        private bool isShown;

        public HoverTooltip(CursorTooltip tooltip, string title, string body)
        {
            this.tooltip = tooltip;
            this.title = title;
            this.body = body;
        }

        protected override void RegisterCallbacksOnTarget()
        {
            target.RegisterCallback<PointerMoveEvent>(Show);
            target.RegisterCallback<PointerLeaveEvent>(HideOnLeave);
            target.RegisterCallback<DetachFromPanelEvent>(HideOnDetach);
        }

        protected override void UnregisterCallbacksFromTarget()
        {
            target.UnregisterCallback<PointerMoveEvent>(Show);
            target.UnregisterCallback<PointerLeaveEvent>(HideOnLeave);
            target.UnregisterCallback<DetachFromPanelEvent>(HideOnDetach);
            Hide();
        }

        private void Show(PointerMoveEvent moveEvent)
        {
            isShown = true;
            tooltip.Title = title;
            tooltip.Body = body;
            tooltip.Problem = null;
            tooltip.ShowAt(moveEvent.position);
        }

        private void HideOnLeave(PointerLeaveEvent leaveEvent) => Hide();

        // An element removed from under the pointer gets no leave event.
        private void HideOnDetach(DetachFromPanelEvent detachEvent) => Hide();

        // Another element may be using the hint by now.
        private void Hide()
        {
            if (isShown)
                tooltip.Hide();

            isShown = false;
        }
    }
}

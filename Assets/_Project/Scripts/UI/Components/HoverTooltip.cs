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
        private string problem;

        public HoverTooltip(CursorTooltip tooltip, string title, string body)
        {
            this.tooltip = tooltip;
            this.title = title;
            this.body = body;
        }

        /// <summary>Why the element cannot be used now, or null.</summary>
        public string Problem
        {
            get => problem;
            set
            {
                problem = value;
                if (tooltip.IsShownBy(this))
                    tooltip.Problem = value;
            }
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

        private void Show(PointerMoveEvent moveEvent) => tooltip.Show(this, moveEvent.position, title, body, problem);

        private void HideOnLeave(PointerLeaveEvent leaveEvent) => Hide();

        // An element removed from under the pointer gets no leave event.
        private void HideOnDetach(DetachFromPanelEvent detachEvent) => Hide();

        private void Hide() => tooltip.Hide(this);
    }
}

using UnityEngine;
using UnityEngine.UIElements;

namespace PGK.UI
{
    /// <summary>
    /// Sample scene of the interface: an overview of all elements and, behind it, the places of the screen
    /// filled with sample content. Not used in the game.
    /// </summary>
    public class ThemeGallery : MonoBehaviour
    {
        [SerializeField] private GameUI gameUI;
        [SerializeField] private VisualTreeAsset elements;
        [SerializeField] private VisualTreeAsset layoutSample;

        private VisualElement gallery;
        private Label clickCount;
        private int leftClicks;
        private int rightClicks;

        private void OnEnable()
        {
            FillPlaces();

            gallery = elements.Instantiate();
            gallery.pickingMode = PickingMode.Ignore;
            gallery.StretchToParentSize();
            gameUI.OverlayArea.Add(gallery);

            clickCount = gallery.Q<Label>("click-count");
            gallery.Q<GameButton>("click-test").clickable.clickedWithEventInfo += CountClick;
            gallery.Q<GameButton>("show-layout").clicked += () => ShowElements(false);
        }

        /// <summary>Shows the overview of elements, or the places of the screen behind it.</summary>
        public void ShowElements(bool visible)
        {
            gallery.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void FillPlaces()
        {
            VisualElement sample = layoutSample.Instantiate();
            Move(sample, gameUI.StatusArea);
            Move(sample, gameUI.ObjectiveArea);
            Move(sample, gameUI.MessageArea);
            Move(sample, gameUI.BuildArea);
            Move(sample, gameUI.WindowArea);
            Move(sample, gameUI.HintArea);

            gameUI.WindowArea.Q<GamePanel>().CloseClicked += () => ShowElements(true);

            var fish = gameUI.StatusArea.Q<ItemTile>("sample-fish");
            fish.RegisterCallback<PointerMoveEvent>(e => ShowFishHint(e.position));
            fish.RegisterCallback<PointerLeaveEvent>(_ => gameUI.Tooltip.Hide());
            fish.Clicked += ShowMeal;
        }

        private void ShowMeal()
        {
            var message = new MessageBubble(MessageKind.Success, "+15 zdrowia");
            message.ShowIn(gameUI.MessageArea);
            message.schedule.Execute(message.Dismiss).StartingIn(3000);
        }

        private void ShowFishHint(Vector2 panelPosition)
        {
            gameUI.Tooltip.Title = "Ryba";
            gameUI.Tooltip.Body = "Zjedz: +15 zdrowia";
            gameUI.Tooltip.ShowAt(panelPosition);
        }

        private static void Move(VisualElement sample, VisualElement place)
        {
            // The styles of the sample are linked in its file, so the place needs them as well.
            for (int i = 0; i < sample.styleSheets.count; i++)
                place.styleSheets.Add(sample.styleSheets[i]);

            VisualElement source = sample.Q("layout-sample").Q(place.name);
            while (source.childCount > 0)
                place.Add(source[0]);
        }

        private void CountClick(EventBase clickEvent)
        {
            if (clickEvent is IPointerEvent pointer && pointer.button == (int)MouseButton.RightMouse)
                rightClicks++;
            else
                leftClicks++;

            clickCount.text = $"LPM: {leftClicks}, PPM: {rightClicks}";
        }
    }
}

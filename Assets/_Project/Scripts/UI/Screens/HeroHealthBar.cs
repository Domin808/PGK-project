using UnityEngine;
using UnityEngine.UIElements;

namespace PGK.UI
{
    /// <summary>
    /// Small health bar above the hero's head. Runs after the camera, so the bar does not lag behind the hero.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class HeroHealthBar : GameScreen
    {
        [Tooltip("Metres from the hero's feet to the bar.")]
        [SerializeField, Min(0f)] private float height = 2.1f;

        private ValueBar bar;
        private Camera viewCamera;

        protected override void OnOpen()
        {
            bar = new ValueBar { name = "hero-health", Kind = ValueBarKind.Health, Compact = true };
            bar.AddToClassList("game-ui__over-hero");
            bar.usageHints = UsageHints.DynamicTransform;
            Ui.WorldArea.Add(bar);

            Hero.Health.Changed += ShowHealth;
            ShowHealth();
        }

        protected override void OnClose()
        {
            bar = null;
            if (Hero != null)
                Hero.Health.Changed -= ShowHealth;
        }

        private void ShowHealth()
        {
            bar.MaxValue = Hero.Health.Max;
            bar.Value = Hero.Health.Current;
        }

        private void LateUpdate()
        {
            if (bar == null || Hero == null)
                return;

            if (viewCamera == null)
                viewCamera = Camera.main;

            bar.visible = viewCamera != null && TryFollowHero();
        }

        private bool TryFollowHero()
        {
            Vector3 head = Hero.transform.position + Vector3.up * height;
            Vector3 onView = viewCamera.WorldToViewportPoint(head);
            bool isOnScreen = onView.z > 0f && onView.x is > 0f and < 1f && onView.y is > 0f and < 1f;
            if (isOnScreen)
            {
                Rect area = Ui.WorldArea.layout;
                bar.style.translate = new Translate(onView.x * area.width, (1f - onView.y) * area.height);
            }

            return isOnScreen;
        }
    }
}

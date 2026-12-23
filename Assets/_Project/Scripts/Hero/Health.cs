using System;

namespace PGK
{
    /// <summary>Health points between 0 and <see cref="Max"/>. Once they reach 0, healing no longer helps.</summary>
    public class Health
    {
        public Health(float max, float current)
        {
            Max = max;
            Current = Math.Clamp(current, 0f, max);
        }

        public event Action Changed;

        /// <summary>Raised once, when the last point is lost.</summary>
        public event Action Died;

        public float Max { get; }
        public float Current { get; private set; }

        public void Damage(float amount)
        {
            if (amount > 0f)
            {
                SetCurrent(Current - amount);
            }
        }

        public void Heal(float amount)
        {
            if (amount > 0f)
            {
                SetCurrent(Current + amount);
            }
        }

        private void SetCurrent(float value)
        {
            float clamped = Math.Clamp(value, 0f, Max);
            bool isDead = Current <= 0f;
            if (isDead || clamped == Current)
            {
                return;
            }

            Current = clamped;
            Changed?.Invoke();

            // A listener of Changed may have dealt more damage, so ask about this change and not about Current.
            if (clamped <= 0f)
            {
                Died?.Invoke();
            }
        }
    }
}

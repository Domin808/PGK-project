using UnityEngine;

namespace PGK
{
    /// <summary>Starting values of the hero.</summary>
    [CreateAssetMenu(menuName = "PGK/Hero Settings", fileName = "HeroSettings")]
    public class HeroSettings : ScriptableObject
    {
        [SerializeField, Min(1f)] private float maxHealth = 100f;
        [SerializeField, Min(0f)] private float startHealth = 60f;
        [Tooltip("Pieces of each resource the hero can carry without a bag.")]
        [SerializeField, Min(1)] private int baseCarryLimit = 10;
        [Tooltip("Metres per second.")]
        [SerializeField, Min(0.1f)] private float moveSpeed = 4.5f;

        public float MaxHealth => maxHealth;
        public float StartHealth => startHealth;
        public int BaseCarryLimit => baseCarryLimit;
        public float MoveSpeed => moveSpeed;
    }
}

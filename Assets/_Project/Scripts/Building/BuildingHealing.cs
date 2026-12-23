using UnityEngine;

namespace PGK
{
    /// <summary>Gives health back to the hero who rests near a building that heals. He gets it in portions, once a second.</summary>
    public class BuildingHealing : MonoBehaviour
    {
        [SerializeField] private GameSession session;

        private float secondsNearby;

        private void Update()
        {
            Hero hero = session.Hero;
            if (hero == null)
            {
                return;
            }

            float healPerSecond = BuildingRules.HealingAt(hero.transform.position, session.Buildings.All);
            if (healPerSecond <= 0f)
            {
                secondsNearby = 0f;
                return;
            }

            secondsNearby += Time.deltaTime;
            if (secondsNearby >= 1f)
            {
                secondsNearby -= 1f;
                hero.Health.Heal(healPerSecond);
            }
        }
    }
}

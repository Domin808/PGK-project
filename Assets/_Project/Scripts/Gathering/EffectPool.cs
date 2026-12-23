using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace PGK
{
    /// <summary>
    /// Plays short particle effects, e.g. wood chips. Finished effects wait here and are used again,
    /// so frequent hits do not create and destroy objects all the time.
    /// </summary>
    public class EffectPool : MonoBehaviour
    {
        private static EffectPool current;

        private readonly Dictionary<ParticleSystem, ObjectPool<ParticleSystem>> pools = new();

        /// <summary>Plays the effect once. The prefab needs a particle system that does not loop.</summary>
        public static void Play(GameObject prefab, Vector3 position)
        {
            if (!prefab.TryGetComponent(out ParticleSystem source))
            {
                Debug.LogWarning($"Effect \"{prefab.name}\" cannot be played. Add a Particle System to the main object of the prefab.", prefab);
                return;
            }

            // The pool disappears together with its scene, so the next scene gets a new one.
            if (current == null)
            {
                current = new GameObject("Effects").AddComponent<EffectPool>();
            }

            current.StartCoroutine(current.PlayOnce(source, position));
        }

        private IEnumerator PlayOnce(ParticleSystem source, Vector3 position)
        {
            ObjectPool<ParticleSystem> pool = PoolOf(source);
            ParticleSystem effect = pool.Get();

            // Moved before it is switched on, so no particle appears in the previous place.
            effect.transform.position = position;
            effect.gameObject.SetActive(true);
            effect.Play(true);
            while (effect.IsAlive(true))
            {
                yield return null;
            }

            pool.Release(effect);
        }

        private ObjectPool<ParticleSystem> PoolOf(ParticleSystem source)
        {
            if (!pools.TryGetValue(source, out ObjectPool<ParticleSystem> pool))
            {
                pool = new ObjectPool<ParticleSystem>(
                    () => Instantiate(source, transform),
                    actionOnRelease: effect => effect.gameObject.SetActive(false));
                pools.Add(source, pool);
            }

            return pool;
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace PGK
{
    /// <summary>
    /// The look of a resource node: its model, short animations and hit effects. The rules are in <see cref="ResourceNode"/>.
    /// Animations are coroutines, so a node where nothing happens costs nothing.
    /// </summary>
    public class ResourceNodeVisual : MonoBehaviour
    {
        // The rest of the fall time the lying tree sinks into the ground.
        private const float TippingShare = 0.75f;
        private const float LyingAngle = 90f;
        private const float SwingsPerShake = 2f;
        private const float HeroHeight = 1.8f;

        [Tooltip("Parent of the model. Animations move it, so the node itself stays in place.")]
        [SerializeField] private Transform pivot;
        [Tooltip("Simple shape shown when the definition has no models yet.")]
        [SerializeField] private GameObject placeholder;

        [Header("Animations")]
        [SerializeField, Min(0f)] private float shakeSeconds = 0.15f;
        [Tooltip("How far a hit node leans, in degrees.")]
        [SerializeField, Min(0f)] private float shakeAngle = 3f;
        [SerializeField, Min(0f)] private float fallSeconds = 0.8f;
        [SerializeField, Min(0f)] private float growSeconds = 0.6f;

        [SerializeField, HideInInspector] private ResourceNodeDefinition definition;
        [SerializeField, HideInInspector] private GameObject model;

        private GameObject remains;
        private Coroutine currentAnimation;

        /// <summary>True when the current look was made for this definition.</summary>
        public bool IsBuiltFor(ResourceNodeDefinition other) => definition == other && pivot != null;

        /// <summary>Replaces the look with a random model of the definition.</summary>
        public void Build(ResourceNodeDefinition newDefinition)
        {
            StopAnimation();
            Remove(model);
            Remove(remains);
            model = null;
            remains = null;
            definition = newDefinition;

            if (pivot == null)
            {
                pivot = new GameObject("Model").transform;
                pivot.SetParent(transform, false);
            }

            List<GameObject> models = definition.VisualPrefabs.Where(prefab => prefab != null).ToList();
            if (models.Count > 0)
            {
                model = Create(models[Random.Range(0, models.Count)], pivot);
            }

            if (placeholder != null)
            {
                placeholder.SetActive(model == null);
            }

            ShowFull(false);
        }

        /// <summary>Size of the model in the space of the node.</summary>
        public Bounds MeasureModel() => Measure(float.PositiveInfinity);

        /// <summary>Size of the part the hero could walk into: the trunk of a tree without its high crown.</summary>
        public Bounds MeasureBase() => Measure(HeroHeight);

        /// <summary>Plays the reaction to one work cycle.</summary>
        /// <param name="point">Where the tool hits.</param>
        /// <param name="direction">The horizontal direction of the hit, away from the hero.</param>
        public void PlayHit(Vector3 point, Vector3 direction)
        {
            if (!Application.isPlaying)
            {
                return;
            }

            if (definition.HitEffectPrefab != null)
            {
                EffectPool.Play(definition.HitEffectPrefab, point);
            }

            // Water has nothing to shake.
            if (definition.TotalAmount > 0)
            {
                Animate(Shake(direction));
            }
        }

        /// <summary>Shows what is left of the node. A tree first falls in the given direction.</summary>
        public void ShowDepleted(Vector3 direction)
        {
            SetRemainsVisible(true);
            if (definition.FallsWhenDepleted && Application.isPlaying)
            {
                Animate(Fall(direction));
                return;
            }

            StopAnimation();
            pivot.gameObject.SetActive(false);
        }

        public void ShowFull(bool animated)
        {
            StopAnimation();
            SetRemainsVisible(false);
            pivot.gameObject.SetActive(true);
            if (animated)
            {
                Animate(Grow());
            }
        }

        private IEnumerator Shake(Vector3 direction)
        {
            for (float time = 0f; time < shakeSeconds; time += Time.deltaTime)
            {
                float progress = time / shakeSeconds;
                Lean(direction, shakeAngle * (1f - progress) * Mathf.Sin(progress * SwingsPerShake * 2f * Mathf.PI));
                yield return null;
            }

            ResetPose();
        }

        private IEnumerator Fall(Vector3 direction)
        {
            float tippingSeconds = fallSeconds * TippingShare;
            for (float time = 0f; time < tippingSeconds; time += Time.deltaTime)
            {
                float progress = time / tippingSeconds;
                Lean(direction, LyingAngle * progress * progress);
                yield return null;
            }

            Lean(direction, LyingAngle);
            float sinkingSeconds = fallSeconds - tippingSeconds;
            for (float time = 0f; time < sinkingSeconds; time += Time.deltaTime)
            {
                pivot.localScale = Vector3.one * (1f - time / sinkingSeconds);
                yield return null;
            }

            ResetPose();
            pivot.gameObject.SetActive(false);
        }

        private IEnumerator Grow()
        {
            for (float time = 0f; time < growSeconds; time += Time.deltaTime)
            {
                pivot.localScale = Vector3.one * Mathf.SmoothStep(0f, 1f, time / growSeconds);
                yield return null;
            }

            ResetPose();
        }

        private void Lean(Vector3 direction, float angle)
        {
            Vector3 axis = Vector3.Cross(Vector3.up, direction);
            pivot.rotation = Quaternion.AngleAxis(angle, axis) * transform.rotation;
        }

        private void Animate(IEnumerator steps)
        {
            StopAnimation();
            currentAnimation = StartCoroutine(steps);
        }

        private void StopAnimation()
        {
            if (currentAnimation != null)
            {
                StopCoroutine(currentAnimation);
                currentAnimation = null;
            }

            ResetPose();
        }

        private void ResetPose()
        {
            if (pivot != null)
            {
                pivot.localRotation = Quaternion.identity;
                pivot.localScale = Vector3.one;
            }
        }

        // The remains are created when they are needed for the first time, because most nodes are never emptied.
        private void SetRemainsVisible(bool visible)
        {
            if (visible && remains == null && definition.DepletedPrefab != null)
            {
                remains = Create(definition.DepletedPrefab, transform);
            }

            if (remains != null)
            {
                remains.SetActive(visible);
            }
        }

        private static GameObject Create(GameObject prefab, Transform parent)
        {
#if UNITY_EDITOR
            // A model placed in the editor stays linked to its prefab, so the scene follows later changes of the art.
            if (!Application.isPlaying && PrefabUtility.IsPartOfPrefabAsset(prefab))
            {
                return (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            }
#endif
            return Instantiate(prefab, parent);
        }

        private static void Remove(GameObject old)
        {
            if (old == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                old.SetActive(false);
                Destroy(old);
            }
            else
            {
                DestroyImmediate(old);
            }
        }

        /// <summary>Measures the points of the model lying below the given height.</summary>
        private Bounds Measure(float maxHeight)
        {
            bool found = false;
            var result = new Bounds(Vector3.up / 2f, Vector3.one);
            foreach (MeshFilter part in pivot.GetComponentsInChildren<MeshFilter>())
            {
                Matrix4x4 partToNode = transform.worldToLocalMatrix * part.transform.localToWorldMatrix;
                foreach (Vector3 partPoint in PointsOf(part.sharedMesh))
                {
                    Vector3 point = partToNode.MultiplyPoint3x4(partPoint);
                    if (point.y > maxHeight)
                    {
                        continue;
                    }

                    if (!found)
                    {
                        result = new Bounds(point, Vector3.zero);
                        found = true;
                    }

                    result.Encapsulate(point);
                }
            }

            return result;
        }

        private static Vector3[] PointsOf(Mesh mesh)
        {
            // A running game keeps the points of most models only in the memory of the graphics card, so there the corners
            // of the surrounding box have to do. Nodes placed in the editor are measured exactly and keep that size.
            if (mesh.isReadable || !Application.isPlaying)
            {
                return mesh.vertices;
            }

            Vector3 min = mesh.bounds.min;
            Vector3 max = mesh.bounds.max;
            return new[]
            {
                new Vector3(min.x, min.y, min.z), new Vector3(max.x, min.y, min.z),
                new Vector3(min.x, min.y, max.z), new Vector3(max.x, min.y, max.z),
                new Vector3(min.x, max.y, min.z), new Vector3(max.x, max.y, min.z),
                new Vector3(min.x, max.y, max.z), new Vector3(max.x, max.y, max.z)
            };
        }
    }
}

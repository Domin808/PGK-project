using UnityEngine;

namespace PGK
{
    /// <summary>
    /// The look of a building: the model of its level, the building site around it and the effects of work.
    /// The rules are in <see cref="Building"/>.
    /// </summary>
    public class BuildingVisual : MonoBehaviour
    {
        // Models are made for the whole footprint, but there is only one building site for footprints of every size.
        private const float SiteModelSize = 4f;

        [Tooltip("Simple shape shown when the data has no model yet. Optional.")]
        [SerializeField] private GameObject placeholder;
        [Tooltip("Played at the wall after every hit of the hammer. Optional.")]
        [SerializeField] private GameObject workEffectPrefab;
        [Tooltip("Played once when a level is finished. Optional.")]
        [SerializeField] private GameObject doneEffectPrefab;

        private GameObject model;
        private GameObject site;

        /// <param name="level">The level whose model is shown, or null when nothing is finished yet.</param>
        /// <param name="isUnderConstruction">Adds the building site. During an upgrade it surrounds the current model.</param>
        public void Show(BuildingDefinition definition, BuildingLevel level, bool isUnderConstruction)
        {
            Remove(ref model);
            Remove(ref site);

            Vector2 footprint = definition.Footprint;
            if (level != null && level.VisualPrefab != null)
            {
                model = Instantiate(level.VisualPrefab, transform);
            }

            if (isUnderConstruction && definition.SitePrefab != null)
            {
                site = Instantiate(definition.SitePrefab, transform);
                site.transform.localScale = new Vector3(footprint.x / SiteModelSize, 1f, footprint.y / SiteModelSize);
            }

            if (placeholder != null)
            {
                placeholder.SetActive(model == null && site == null);
                Vector3 size = placeholder.transform.localScale;
                placeholder.transform.localScale = new Vector3(footprint.x, size.y, footprint.y);
            }
        }

        /// <summary>Height of everything shown now, counted from the ground.</summary>
        public float MeasureHeight()
        {
            float height = 0f;
            foreach (MeshRenderer part in GetComponentsInChildren<MeshRenderer>())
            {
                height = Mathf.Max(height, part.bounds.max.y - transform.position.y);
            }

            return height;
        }

        public void PlayWork(Vector3 position) => Play(workEffectPrefab, position);

        public void PlayDone() => Play(doneEffectPrefab, transform.position);

        private static void Play(GameObject effectPrefab, Vector3 position)
        {
            if (effectPrefab != null && Application.isPlaying)
            {
                EffectPool.Play(effectPrefab, position);
            }
        }

        private static void Remove(ref GameObject part)
        {
            if (part == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                // Destroy waits until the end of the frame. A switched off model is neither seen nor measured until then.
                part.SetActive(false);
                Destroy(part);
            }
            else
            {
                DestroyImmediate(part);
            }

            part = null;
        }
    }
}

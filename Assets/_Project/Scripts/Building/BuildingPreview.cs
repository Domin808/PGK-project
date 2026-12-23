using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace PGK
{
    /// <summary>
    /// The see-through building that follows the cursor while the player picks a place for it.
    /// Its material tells whether the building can stand there.
    /// </summary>
    [RequireComponent(typeof(BuildingVisual))]
    public class BuildingPreview : MonoBehaviour
    {
        [SerializeField] private BuildingVisual visual;
        [SerializeField] private Material allowedMaterial;
        [SerializeField] private Material forbiddenMaterial;

        private MeshRenderer[] parts = {};
        private Material currentMaterial;

        public void Show(BuildingDefinition definition)
        {
            gameObject.SetActive(true);
            visual.Show(definition, BuildingRules.LevelAt(definition, 1), false);

            // Smoke from the chimney would say that the house is already there.
            foreach (ParticleSystem effect in GetComponentsInChildren<ParticleSystem>())
            {
                effect.gameObject.SetActive(false);
            }

            parts = GetComponentsInChildren<MeshRenderer>();
            foreach (MeshRenderer part in parts)
            {
                part.shadowCastingMode = ShadowCastingMode.Off;
            }

            currentMaterial = null;
        }

        public void Hide() => gameObject.SetActive(false);

        public void MoveTo(Vector3 position, bool isAllowed)
        {
            transform.position = position;
            Paint(isAllowed ? allowedMaterial : forbiddenMaterial);
        }

        private void Paint(Material material)
        {
            // Without a material in the Inspector the building keeps its own look.
            if (material == null || material == currentMaterial)
            {
                return;
            }

            currentMaterial = material;
            foreach (MeshRenderer part in parts)
            {
                part.sharedMaterials = Enumerable.Repeat(material, part.sharedMaterials.Length).ToArray();
            }
        }
    }
}

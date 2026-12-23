using System.Collections.Generic;
using UnityEngine;

namespace PGK
{
    /// <summary>A kind of building. To add an upgrade, add another entry to the list of levels.</summary>
    [CreateAssetMenu(menuName = "PGK/Building", fileName = "NewBuilding")]
    public class BuildingDefinition : GameDefinition
    {
        [Header("Building")]
        [Tooltip("The first entry is built from scratch, each next one is an upgrade.")]
        [SerializeField] private List<BuildingLevel> levels = new();
        [Tooltip("Size on the ground in metres: X and Z.")]
        [SerializeField] private Vector2 footprint = new(4f, 4f);
        [Tooltip("Model shown while the building is under construction. Optional.")]
        [SerializeField] private GameObject sitePrefab;

        public IReadOnlyList<BuildingLevel> Levels => levels;
        public Vector2 Footprint => footprint;
        public GameObject SitePrefab => sitePrefab;
    }
}

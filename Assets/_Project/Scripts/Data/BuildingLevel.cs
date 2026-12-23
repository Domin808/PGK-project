using System;
using System.Collections.Generic;
using UnityEngine;

namespace PGK
{
    /// <summary>One step on a building's upgrade path.</summary>
    [Serializable]
    public class BuildingLevel
    {
        [Tooltip("Name of the building at this level.")]
        [SerializeField] private string displayName = "";
        [SerializeField, TextArea] private string description = "";
        [Tooltip("Price of reaching this level from the previous one.")]
        [SerializeField] private List<ItemAmount> cost = new();
        [SerializeField, Min(0.1f)] private float buildSeconds = 1f;
        [Tooltip("Model of the finished level. Optional.")]
        [SerializeField] private GameObject visualPrefab;
        [Tooltip("Health given back to a hero nearby. 0 means the building does not heal.")]
        [SerializeField, Min(0f)] private float healPerSecond;
        [SerializeField, Min(0f)] private float healRadius;

        public string DisplayName => displayName;
        public string Description => description;
        public IReadOnlyList<ItemAmount> Cost => cost;
        public float BuildSeconds => buildSeconds;
        public GameObject VisualPrefab => visualPrefab;
        public float HealPerSecond => healPerSecond;
        public float HealRadius => healRadius;
    }
}

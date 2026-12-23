using System;
using UnityEngine;

namespace PGK
{
    /// <summary>Decides whether the ground is dry and even enough for a building.</summary>
    [Serializable]
    public class GroundRules
    {
        // Heights measured in the scene are not exact to the last digit.
        private const float Tolerance = 0.001f;

        [Tooltip("How high above the water the lowest point of the ground has to be, in metres.")]
        [SerializeField, Min(0f)] private float minHeightOverWater = 0.3f;
        [Tooltip("How much the ground under one building may rise, in metres. The foundations of the models are 1 m deep.")]
        [SerializeField, Min(0f)] private float maxHeightDifference = 1f;

        public bool Allow(float lowest, float highest, float waterLevel)
        {
            bool isDry = lowest - waterLevel >= minHeightOverWater - Tolerance;
            bool isEven = highest - lowest <= maxHeightDifference + Tolerance;
            return isDry && isEven;
        }
    }
}

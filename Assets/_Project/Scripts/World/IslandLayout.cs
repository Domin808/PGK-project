using UnityEngine;

namespace PGK
{
    /// <summary>
    /// The plan of the island shared by the terrain generator and the placement of resources, so both agree where the snow starts.
    /// The height of the points is not stored here: find it with a ray cast down on the Ground layer.
    /// </summary>
    [CreateAssetMenu(menuName = "PGK/Island Layout", fileName = "IslandLayout")]
    public class IslandLayout : ScriptableObject
    {
        private const float BorderWaveFrequency = 0.06f;

        [SerializeField, Min(1f)] private float radius = 110f;
        [SerializeField] private float waterLevel = 0f;
        [Tooltip("Snow lies north (+Z) of this line.")]
        [SerializeField] private float snowBorderZ = 10f;
        [Tooltip("How far the snow line bends to both sides, in metres.")]
        [SerializeField, Min(0f)] private float borderWobble = 8f;
        [SerializeField] private Vector3 heroSpawn = new(0f, 0f, -96f);
        [SerializeField] private Vector3 chestPosition = new(5f, 0f, -92f);

        public float Radius => radius;
        public float WaterLevel => waterLevel;
        public float SnowBorderZ => snowBorderZ;
        public float BorderWobble => borderWobble;
        public Vector3 HeroSpawn => heroSpawn;
        public Vector3 ChestPosition => chestPosition;

        public Biome BiomeAt(Vector3 position)
        {
            float borderZ = snowBorderZ + borderWobble * Mathf.Sin(position.x * BorderWaveFrequency);
            return position.z > borderZ ? Biome.Snow : Biome.Spring;
        }
    }
}

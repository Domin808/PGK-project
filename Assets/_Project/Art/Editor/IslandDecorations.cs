using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace PGK.EditorTools
{
    /// <summary>Puts the shipwreck, bushes, flowers, snow piles and ice on the island. None of them has a collider.</summary>
    public class IslandDecorations
    {
        private const float StartClearance = 7f;
        private const int TriesPerItem = 400;

        private readonly IslandShape shape;
        private readonly IslandTerrain terrain;
        private readonly Transform parent;
        private readonly IslandShape.Point point = new();
        private readonly List<Vector2> taken = new();

        public IslandDecorations(IslandShape shape, IslandTerrain terrain, Transform parent)
        {
            this.shape = shape;
            this.terrain = terrain;
            this.parent = parent;
        }

        public void PlaceAll()
        {
            PlaceWreck();

            Scatter("Nature/Deco_Bush", shape.BushCount, 3.5f, 1, 0.85f, 1.25f, position =>
                IsSpringGround(position) && !IsMeadowCenter(position) && shape.Noise(position, 20f, 31) > -0.1f);
            Scatter("Nature/Deco_Flowers", shape.FlowerCount, 1.7f, 2, 0.9f, 1.2f, position =>
                IsSpringGround(position) && shape.Noise(position, 11f, 32) > 0.25f);
            Scatter("Nature/Deco_SnowPile", shape.SnowPileCount, 4f, 3, 0.8f, 1.35f, position =>
                IsSnowGround(position) && shape.Noise(position, 18f, 33) > -0.25f);
            Scatter("Nature/Deco_Ice", shape.IceCount, 3.5f, 4, 0.8f, 1.2f, position =>
                BiomeAt(position) == Biome.Snow && point.pass < 0.1f && (IsLakeShore() || IsFrozenBeach()));
        }

        private bool IsSpringGround(Vector2 position) =>
            BiomeAt(position) == Biome.Spring && point.beachEdge > 1f && point.pass < 0.1f && point.rim > 1.5f;

        private bool IsSnowGround(Vector2 position) =>
            BiomeAt(position) == Biome.Snow && point.coast > 7f && point.lake < -1.5f && point.pass < 0.1f && point.rim > 4f;

        private bool IsLakeShore() => point.lake > -2.5f && point.lake < 1.2f;

        private bool IsFrozenBeach() => !point.isRockyCoast && point.coast > 2.5f && point.coast < 6f;

        private Biome BiomeAt(Vector2 position) => shape.Layout.BiomeAt(IslandShape.ToWorld(position));

        /// <summary>Room for the first buildings.</summary>
        private static bool IsMeadowCenter(Vector2 position) => (position - new Vector2(0f, -60f)).magnitude < 17f;

        private void PlaceWreck()
        {
            GameObject wreck = Place("Props/Shipwreck_Hull", "Shipwreck_Hull", shape.WreckPosition, shape.WreckDirection, 1f);

            // Not a collider: it only keeps the hero from walking through the hull.
            var obstacle = wreck.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = new Vector3(0.2f, 1f, 0.3f);
            obstacle.size = new Vector3(2.8f, 2f, 7.4f);
            obstacle.carving = true;
            taken.Add(shape.WreckPosition);

            for (int i = 0; i < shape.Debris.Count; i++)
            {
                Place("Props/Shipwreck_Debris", $"Shipwreck_Debris_{i + 1:00}", shape.Debris[i], 360f * shape.Hash(i, 0, 40), 1f);
                taken.Add(shape.Debris[i]);
            }
        }

        private void Scatter(string prefab, int count, float spacing, int salt, float minScale, float maxScale, Predicate<Vector2> isAllowed)
        {
            string itemName = prefab.Substring(prefab.LastIndexOf('/') + 1);
            int placed = 0;
            for (int i = 0; i < count * TriesPerItem && placed < count; i++)
            {
                var position = new Vector2(shape.Hash(i, salt, 50) - 0.5f, shape.Hash(i, salt, 51) - 0.5f) * (2f * shape.Layout.Radius);
                shape.Sample(position, point);
                if (point.coast < 2f || !isAllowed(position) || !IsFree(position, spacing))
                    continue;
                if (!terrain.TryGetGround(position, out _, out float slope) || slope > 22f)
                    continue;

                placed++;
                taken.Add(position);
                Place(prefab, $"{itemName}_{placed:00}", position, 360f * shape.Hash(i, salt, 52),
                    Mathf.Lerp(minScale, maxScale, shape.Hash(i, salt, 53)));
            }

            if (placed < count)
                Debug.LogWarning($"Only {placed} of {count} {itemName} fit on the island.");
        }

        private bool IsFree(Vector2 position, float spacing)
        {
            if (Vector2.Distance(position, ToMap(shape.Layout.HeroSpawn)) < StartClearance
                || Vector2.Distance(position, ToMap(shape.Layout.ChestPosition)) < StartClearance
                || Vector2.Distance(position, shape.WreckPosition) < StartClearance)
                return false;

            foreach (Vector2 other in taken)
            {
                if (Vector2.Distance(position, other) < spacing)
                    return false;
            }

            return true;
        }

        private GameObject Place(string prefab, string itemName, Vector2 position, float direction, float scale)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{StaticModels.ArtFolder}{prefab}.prefab");
            var item = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            terrain.TryGetGround(position, out float height, out _);
            item.name = itemName;
            item.transform.SetLocalPositionAndRotation(new Vector3(position.x, height - 0.03f, position.y), Quaternion.Euler(0f, direction, 0f));
            item.transform.localScale = Vector3.one * scale;
            return item;
        }

        private static Vector2 ToMap(Vector3 position) => new(position.x, position.z);
    }
}

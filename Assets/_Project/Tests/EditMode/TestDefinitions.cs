using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace PGK.Tests
{
    /// <summary>
    /// Creates game data in memory, so tests do not depend on the files in Data/Resources or on their balance.
    /// Call <see cref="DestroyAll"/> in TearDown.
    /// </summary>
    public static class TestDefinitions
    {
        private static readonly List<UnityEngine.Object> created = new();

        public static ItemDefinition Resource(string id, int healAmount = 0, int sortOrder = 0)
        {
            return Define<ItemDefinition>(id, sortOrder, ("healAmount", healAmount));
        }

        public static ItemDefinition Tool(string id, ToolKind kind, float power = 1f)
        {
            return Define<ItemDefinition>(id, 0, ("unique", true), ("toolKind", kind), ("toolPower", power));
        }

        public static ItemDefinition Bag(string id, int carryBonus)
        {
            return Define<ItemDefinition>(id, 0, ("unique", true), ("carryBonus", carryBonus));
        }

        public static ToolKind ToolKind(string id) => Define<ToolKind>(id, 0);

        public static RecipeDefinition Recipe(
            string id, ItemDefinition result, BuildingDefinition station, int stationLevel, float craftSeconds, params ItemAmount[] cost)
        {
            return Define<RecipeDefinition>(id, 0,
                ("result", new ItemAmount(result, 1)),
                ("station", station),
                ("stationLevel", stationLevel),
                ("craftSeconds", craftSeconds),
                ("cost", cost.ToList()));
        }

        public static BuildingDefinition Building(string id, params BuildingLevel[] levels)
        {
            return Define<BuildingDefinition>(id, 0, ("levels", levels.ToList()));
        }

        public static BuildingLevel Level(string displayName, float buildSeconds, params ItemAmount[] cost)
        {
            var level = new BuildingLevel();
            Set(level, "displayName", displayName);
            Set(level, "buildSeconds", buildSeconds);
            Set(level, "cost", cost.ToList());
            return level;
        }

        public static ResourceNodeDefinition Node(
            string id, ItemDefinition item, ToolKind requiredTool = null, int totalAmount = 1, float secondsPerCycle = 1f)
        {
            return Define<ResourceNodeDefinition>(id, 0,
                ("item", item),
                ("requiredTool", requiredTool),
                ("totalAmount", totalAmount),
                ("secondsPerCycle", secondsPerCycle));
        }

        public static ObjectiveDefinition Objective(string id, ItemDefinition item, int target, int sortOrder = 0)
        {
            return Define<ObjectiveDefinition>(id, sortOrder,
                ("kind", ObjectiveKind.ItemCount), ("item", item), ("target", target));
        }

        public static ObjectiveDefinition Objective(string id, BuildingDefinition building, int target, int sortOrder = 0)
        {
            return Define<ObjectiveDefinition>(id, sortOrder,
                ("kind", ObjectiveKind.BuildingLevel), ("building", building), ("target", target));
        }

        /// <summary>A hero with the default settings and an empty inventory.</summary>
        public static Hero Hero() => NewObject<Hero>("Hero");

        /// <summary>A finished building of the given level, standing at the origin.</summary>
        public static Building ReadyBuilding(BuildingDefinition definition, int level)
        {
            Building building = NewObject<Building>(definition.Id);
            building.Begin(definition);
            Set(building, "level", level);
            Set(building, "state", BuildingState.Ready);
            return building;
        }

        /// <summary>
        /// Sets a private field. Data classes are read-only for the game, so tests fill them in the way the Inspector does.
        /// </summary>
        public static void Set(object target, string fieldName, object value)
        {
            for (Type type = target.GetType(); type != null; type = type.BaseType)
            {
                FieldInfo field = type.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (field != null)
                {
                    field.SetValue(target, value);
                    return;
                }
            }

            throw new ArgumentException($"{target.GetType().Name} has no field '{fieldName}'.");
        }

        /// <summary>Removes everything created since the last call.</summary>
        public static void DestroyAll()
        {
            foreach (UnityEngine.Object item in created)
            {
                UnityEngine.Object.DestroyImmediate(item);
            }

            created.Clear();
        }

        private static T Define<T>(string id, int sortOrder, params (string field, object value)[] fields) where T : GameDefinition
        {
            T definition = ScriptableObject.CreateInstance<T>();
            created.Add(definition);
            definition.name = id;
            Set(definition, "displayName", id);
            Set(definition, "sortOrder", sortOrder);
            foreach ((string field, object value) in fields)
            {
                Set(definition, field, value);
            }

            return definition;
        }

        private static T NewObject<T>(string name) where T : Component
        {
            var gameObject = new GameObject(name);
            created.Add(gameObject);
            return gameObject.AddComponent<T>();
        }
    }
}

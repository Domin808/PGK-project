using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace PGK
{
    /// <summary>
    /// A place in the world where the hero gathers a resource. Everything about it comes from its definition.
    /// The rules are in <see cref="NodeStock"/>, the look in <see cref="ResourceNodeVisual"/>. This class joins them with the scene.
    /// </summary>
    [RequireComponent(typeof(BoxCollider), typeof(NavMeshObstacle), typeof(ResourceNodeVisual))]
    public class ResourceNode : MonoBehaviour, IInteractable
    {
        // The NavMesh keeps the hero half a metre away from obstacles. The rest is a margin for its uneven edges.
        private const float HeroClearance = 0.6f;
        private const float MinObstacleRadius = 0.1f;
        private const float MinShapeHeight = 0.2f;
        private const float HitHeight = 1f;
        private const float HeroHalfWidth = 0.3f;

        // How many times longer than the search radius the way to the next node can be.
        private const float LongestDetour = 2f;

        private static readonly List<ResourceNode> nodes = new();

        [SerializeField] private ResourceNodeDefinition definition;
        [Tooltip("How far the hero looks for the next node of the same kind, in metres.")]
        [SerializeField, Min(0f)] private float searchRadius = 12f;

        [Header("Parts")]
        [Tooltip("The clickable shape.")]
        [SerializeField] private BoxCollider shape;
        [SerializeField] private NavMeshObstacle obstacle;
        [SerializeField] private ResourceNodeVisual visual;

        // Distance from the middle to the surface of the model at the height of the hero.
        [SerializeField, HideInInspector] private float surfaceRadius;

        private NodeStock stock;
        private Hero worker;

        /// <summary>The remaining amount or the look has changed.</summary>
        public event Action<ResourceNode> Changed;

        /// <summary>All active nodes in the scene, including the empty ones. Filled only while the game runs.</summary>
        public static IReadOnlyList<ResourceNode> All => nodes;

        public ResourceNodeDefinition Definition => definition;

        /// <summary>Pieces left. Has no meaning when the definition sets no limit.</summary>
        public int Remaining => Stock != null ? Stock.Remaining : 0;

        public string DisplayName => definition != null ? definition.DisplayName : name;
        public bool IsAvailable => Stock != null && !Stock.IsDepleted;
        public Vector3 Position => transform.position;
        public float InteractionRange => definition != null ? definition.InteractionRange : 0f;
        public HeroActivity Activity => definition != null ? definition.Activity : HeroActivity.Idle;
        public ToolKind RequiredTool => definition != null ? definition.RequiredTool : null;

        // Created on first use, because Awake does not run in EditMode tests.
        private NodeStock Stock => stock ??= definition != null ? new NodeStock(definition) : null;

        private void OnEnable()
        {
            nodes.Add(this);

            // Switching the object off has stopped the countdown.
            if (!IsAvailable && definition != null)
            {
                StartCoroutine(Respawn());
            }
        }

        private void Start()
        {
            // Nodes placed in the editor are ready. This is for one with a definition picked by hand in the Inspector.
            if (definition == null || !visual.IsBuiltFor(definition))
            {
                Setup(definition);
            }
        }

        private void OnDisable() => nodes.Remove(this);

        /// <summary>
        /// Turns this node into the given kind and fills it up. Works in the editor too, where nodes are placed on the island.
        /// The model is picked with <see cref="UnityEngine.Random"/>, so a fixed seed gives the same models every time.
        /// </summary>
        public void Setup(ResourceNodeDefinition newDefinition)
        {
            if (newDefinition == null)
            {
                Debug.LogError($"Resource node \"{name}\" has no definition. Pick a file from Data/Resources/Nodes.", this);
                return;
            }

            if (newDefinition.Item == null)
            {
                Debug.LogError($"Data file \"{newDefinition.name}\": nothing can be gathered here. Fill in the Item field.", newDefinition);
            }

            StopAllCoroutines();
            definition = newDefinition;
            stock = null;
            FindParts();
            visual.Build(definition);
            FitParts();
            SetSolid(true);
            SaveInScene();
            Changed?.Invoke(this);
        }

        public Refusal CanWork(Hero hero)
        {
            return Stock != null ? Stock.Check(hero.Inventory) : new Refusal(RefusalReason.NotReady);
        }

        public float GetWorkSeconds(Hero hero) => Stock != null ? Stock.CycleSeconds(hero.Inventory) : 0f;

        public bool Work(Hero hero)
        {
            if (Stock == null || Stock.Gather(hero.Inventory) == 0)
            {
                return false;
            }

            worker = hero;
            Vector3 toHero = FlatVectorTo(hero);
            Vector3 direction = toHero != Vector3.zero ? -toHero.normalized : transform.forward;
            visual.PlayHit(HitPoint(direction, toHero.magnitude), direction);
            if (Stock.IsDepleted)
            {
                SetSolid(false);
                visual.ShowDepleted(direction);
                if (Application.isPlaying)
                {
                    StartCoroutine(Respawn());
                }
            }

            Changed?.Invoke(this);

            // With a full inventory this is still true: the hero asks CanWork before the next cycle and learns why he has to stop.
            return IsAvailable;
        }

        /// <summary>
        /// The available node of the same kind around this one with the shortest way to walk, or null.
        /// Nodes behind a cliff or a long way round do not count.
        /// </summary>
        public IInteractable FindNext(Hero hero)
        {
            ResourceNode nearest = null;
            float shortestWay = searchRadius * LongestDetour;
            foreach (ResourceNode node in nodes)
            {
                if (node == this || node.definition != definition || !node.IsAvailable
                    || (node.Position - Position).sqrMagnitude > searchRadius * searchRadius)
                {
                    continue;
                }

                float way = hero.WalkingDistanceTo(node);
                if (way <= shortestWay)
                {
                    nearest = node;
                    shortestWay = way;
                }
            }

            return nearest;
        }

        // Only an empty node counts the time, so hundreds of full ones need no Update.
        private IEnumerator Respawn()
        {
            yield return new WaitForSeconds(definition.RespawnSeconds);
            while (IsHeroInTheWay())
            {
                yield return null;
            }

            Stock.Refill();
            SetSolid(true);
            visual.ShowFull(true);
            Changed?.Invoke(this);
        }

        private bool IsHeroInTheWay()
        {
            if (worker == null)
            {
                return false;
            }

            return FlatVectorTo(worker).magnitude < obstacle.radius + HeroClearance;
        }

        private void FindParts()
        {
            shape = GetComponent<BoxCollider>();
            obstacle = GetComponent<NavMeshObstacle>();
            visual = GetComponent<ResourceNodeVisual>();
        }

        private void FitParts()
        {
            Bounds model = visual.MeasureModel();
            Bounds lowPart = visual.MeasureBase();

            // Halfway between the crown and the trunk: easy to click, but the ground under the branches stays free.
            Vector3 size = (model.size + lowPart.size) / 2f;
            size.y = Mathf.Max(model.size.y, MinShapeHeight);
            shape.size = size;
            shape.center = model.center;

            // The hero has to come within the interaction range, so the obstacle cannot be larger than that.
            surfaceRadius = (lowPart.extents.x + lowPart.extents.z) / 2f;
            float largestRadius = Mathf.Max(definition.InteractionRange - HeroClearance, MinObstacleRadius);
            obstacle.shape = NavMeshObstacleShape.Capsule;
            obstacle.radius = Mathf.Min(surfaceRadius, largestRadius);
            obstacle.height = model.size.y;
            obstacle.center = Vector3.up * model.center.y;
            obstacle.carving = true;
            obstacle.carveOnlyStationary = false;
        }

        // An empty node lets the hero through and does not catch clicks meant for the ground.
        private void SetSolid(bool solid)
        {
            shape.enabled = solid;
            obstacle.enabled = solid && definition.BlocksPath;
        }

        private Vector3 FlatVectorTo(Hero hero)
        {
            Vector3 vector = hero.transform.position - Position;
            vector.y = 0f;
            return vector;
        }

        // Tall things are hit on the side of the hero, low ones such as water in the middle.
        private Vector3 HitPoint(Vector3 direction, float heroDistance)
        {
            if (!definition.BlocksPath)
            {
                return Position;
            }

            // The branches of a spruce reach behind the hero, and the effect has to stay in front of him.
            float distance = Mathf.Clamp(heroDistance - HeroHalfWidth, 0f, surfaceRadius);
            float height = Mathf.Min(HitHeight, shape.size.y / 2f);
            return Position - direction * distance + Vector3.up * height;
        }

        // Without this the editor would forget the changes made to a prefab instance when saving the scene.
        private void SaveInScene()
        {
#if UNITY_EDITOR
            if (Application.isPlaying || !PrefabUtility.IsPartOfPrefabInstance(this))
            {
                return;
            }

            foreach (Component part in GetComponentsInChildren<Component>(true))
            {
                PrefabUtility.RecordPrefabInstancePropertyModifications(part);
                PrefabUtility.RecordPrefabInstancePropertyModifications(part.gameObject);
            }
#endif
        }
    }
}

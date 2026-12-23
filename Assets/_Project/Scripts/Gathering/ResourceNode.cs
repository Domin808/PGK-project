using System;
using System.Collections.Generic;
using UnityEngine;

namespace PGK
{
    /// <summary>
    /// A place in the world where the hero gathers a resource. Everything about it comes from its definition.
    /// Gathering is not implemented yet: the node refuses all work.
    /// </summary>
    public class ResourceNode : MonoBehaviour, IInteractable
    {
        private static readonly List<ResourceNode> nodes = new();

        [SerializeField] private ResourceNodeDefinition definition;

        /// <summary>The remaining amount or the look has changed.</summary>
        public event Action<ResourceNode> Changed;

        /// <summary>All active nodes in the scene, including the empty ones.</summary>
        public static IReadOnlyList<ResourceNode> All => nodes;

        public ResourceNodeDefinition Definition => definition;

        /// <summary>Pieces left. Has no meaning when the definition sets no limit.</summary>
        public int Remaining { get; private set; }

        public string DisplayName => definition != null ? definition.DisplayName : name;
        public bool IsAvailable => false;
        public Vector3 Position => transform.position;
        public float InteractionRange => definition != null ? definition.InteractionRange : 0f;
        public HeroActivity Activity => definition != null ? definition.Activity : HeroActivity.Idle;
        public ToolKind RequiredTool => definition != null ? definition.RequiredTool : null;

        private void Awake()
        {
            if (definition != null)
            {
                Remaining = definition.TotalAmount;
            }
        }

        private void OnEnable() => nodes.Add(this);

        private void OnDisable() => nodes.Remove(this);

        /// <summary>Turns this node into the given kind. Works in the editor too, where nodes are placed on the island.</summary>
        public void Setup(ResourceNodeDefinition newDefinition)
        {
            definition = newDefinition;
            Remaining = newDefinition.TotalAmount;
            Changed?.Invoke(this);
        }

        public Refusal CanWork(Hero hero) => new Refusal(RefusalReason.NotReady);

        public float GetWorkSeconds(Hero hero) => definition != null ? definition.SecondsPerCycle : 0f;

        public bool Work(Hero hero) => false;

        public IInteractable FindNext(Hero hero) => null;
    }
}

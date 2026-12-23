using System;
using System.Collections.Generic;
using UnityEngine;

namespace PGK
{
    /// <summary>
    /// The chest washed ashore with the castaway's equipment. Opening is not implemented yet: the chest refuses all work.
    /// </summary>
    public class SupplyChest : MonoBehaviour, IInteractable
    {
        [Tooltip("Name shown to the player.")]
        [SerializeField] private string displayName = "Skrzynia";
        [Tooltip("Given to the hero in this order. Put the bag first, so the rest fits in.")]
        [SerializeField] private List<ItemAmount> contents = new();
        [Tooltip("How close the hero has to stand, in metres.")]
        [SerializeField, Min(0.1f)] private float interactionRange = 1.6f;
        [SerializeField, Min(0.1f)] private float openSeconds = 1f;

#pragma warning disable CS0067 // Not raised until the chest can be opened.
        public event Action<SupplyChest> Opened;
#pragma warning restore CS0067

        public IReadOnlyList<ItemAmount> Contents => contents;
        public bool IsOpened { get; private set; }

        public string DisplayName => displayName;
        public bool IsAvailable => !IsOpened;
        public Vector3 Position => transform.position;
        public float InteractionRange => interactionRange;
        public HeroActivity Activity => HeroActivity.Gather;
        public ToolKind RequiredTool => null;

        public Refusal CanWork(Hero hero) => new Refusal(RefusalReason.NotReady);

        public float GetWorkSeconds(Hero hero) => openSeconds;

        public bool Work(Hero hero) => false;

        public IInteractable FindNext(Hero hero) => null;
    }
}

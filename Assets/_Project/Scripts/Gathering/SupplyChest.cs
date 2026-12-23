using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PGK
{
    /// <summary>The chest washed ashore with the castaway's equipment. It can be opened once.</summary>
    public class SupplyChest : MonoBehaviour, IInteractable
    {
        [Tooltip("Name shown to the player.")]
        [SerializeField] private string displayName = "Skrzynia";
        [Tooltip("Given to the hero in this order. Put the bag first, so the rest fits in. Pieces over the carry limit are lost.")]
        [SerializeField] private List<ItemAmount> contents = new();
        [Tooltip("How close the hero has to stand, in metres.")]
        [SerializeField, Min(0.1f)] private float interactionRange = 1.6f;
        [SerializeField, Min(0.1f)] private float openSeconds = 1f;

        [Header("Lid")]
        [Tooltip("Turns around its X axis. Optional.")]
        [SerializeField] private Transform lid;
        [SerializeField] private float lidAngle = -105f;
        [SerializeField, Min(0f)] private float lidSeconds = 0.5f;

        public event Action<SupplyChest> Opened;

        public IReadOnlyList<ItemAmount> Contents => contents;
        public bool IsOpened { get; private set; }

        public string DisplayName => displayName;
        public bool IsAvailable => !IsOpened;
        public Vector3 Position => transform.position;
        public float InteractionRange => interactionRange;
        public HeroActivity Activity => HeroActivity.Gather;
        public ToolKind RequiredTool => null;

        public Refusal CanWork(Hero hero) => IsOpened ? new Refusal(RefusalReason.NotReady) : Refusal.None;

        public float GetWorkSeconds(Hero hero) => openSeconds;

        public bool Work(Hero hero)
        {
            if (IsOpened)
            {
                return false;
            }

            // Marked first, so nothing that reacts to the new items can open the chest again.
            IsOpened = true;
            OpenLid();
            foreach (ItemAmount content in contents)
            {
                hero.Inventory.Add(content.Item, content.Amount);
            }

            Opened?.Invoke(this);
            return false;
        }

        public IInteractable FindNext(Hero hero) => null;

        private void OpenLid()
        {
            if (lid == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                StartCoroutine(TurnLid());
            }
            else
            {
                TurnLidTo(lidAngle);
            }
        }

        private IEnumerator TurnLid()
        {
            for (float time = 0f; time < lidSeconds; time += Time.deltaTime)
            {
                TurnLidTo(Mathf.SmoothStep(0f, lidAngle, time / lidSeconds));
                yield return null;
            }

            TurnLidTo(lidAngle);
        }

        private void TurnLidTo(float angle) => lid.localRotation = Quaternion.Euler(angle, 0f, 0f);
    }
}

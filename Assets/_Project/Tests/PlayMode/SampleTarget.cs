using UnityEngine;

namespace PGK.Tests
{
    /// <summary>
    /// The simplest target for the hero, for scenes that try out the controls without trees, chests or buildings.
    /// It counts finished cycles, shrinks with each of them and can point to the next target.
    /// </summary>
    public class SampleTarget : MonoBehaviour, IInteractable
    {
        [SerializeField] private string displayName = "Sample";
        [SerializeField] private HeroActivity activity = HeroActivity.Gather;
        [Tooltip("Empty when bare hands are enough.")]
        [SerializeField] private ToolKind requiredTool;
        [SerializeField, Min(0f)] private float workSeconds = 1f;
        [SerializeField, Min(0)] private int cyclesLeft = 3;
        [SerializeField, Min(0.1f)] private float interactionRange = 1.6f;
        [Tooltip("Where the hero goes after this one is finished. Optional.")]
        [SerializeField] private SampleTarget next;

        public int CyclesDone { get; private set; }

        public string DisplayName => displayName;
        public bool IsAvailable => cyclesLeft > 0;
        public Vector3 Position => transform.position;
        public float InteractionRange => interactionRange;
        public HeroActivity Activity => activity;
        public ToolKind RequiredTool => requiredTool;

        public Refusal CanWork(Hero hero)
        {
            bool isToolMissing = requiredTool != null && hero.Inventory.BestTool(requiredTool) == null;
            return isToolMissing ? new Refusal(RefusalReason.MissingTool, requiredTool) : Refusal.None;
        }

        public float GetWorkSeconds(Hero hero) => workSeconds;

        public bool Work(Hero hero)
        {
            CyclesDone++;
            cyclesLeft--;
            transform.localScale *= 0.85f;
            return cyclesLeft > 0;
        }

        public IInteractable FindNext(Hero hero) => next;
    }
}

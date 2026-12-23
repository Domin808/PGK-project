using System.Collections.Generic;
using UnityEngine;

namespace PGK
{
    /// <summary>
    /// Shows on the model what the hero is doing: the animation, the tool in his hand, the bag on his back
    /// and the ring of a selected hero. It only listens to <see cref="Hero"/> and never changes him.
    /// </summary>
    public class HeroAnimator : MonoBehaviour
    {
        private static readonly int ActivityParameter = Animator.StringToHash("Activity");
        private static readonly int WorkSpeedParameter = Animator.StringToHash("WorkSpeed");

        [SerializeField] private Hero hero;
        [Tooltip("Shown while the hero is selected. Optional.")]
        [SerializeField] private GameObject selectionRing;

        [Header("Model")]
        [Tooltip("Animator of the hero model. Its states and clips are named like the values of HeroActivity. Optional.")]
        [SerializeField] private Animator animator;
        [Tooltip("Place in the right hand where tools are attached. Optional.")]
        [SerializeField] private Transform handSocket;
        [Tooltip("Held while building, e.g. a hammer. Optional.")]
        [SerializeField] private GameObject buildPropPrefab;

        [Header("Work animations")]
        [Tooltip("When the tool hits, as a part of the animation. The hit is shown at the end of every work cycle.")]
        [SerializeField, Range(0f, 1f)] private float hitMoment = 0.6f;
        [Tooltip("Time of passing from walking to work, in seconds.")]
        [SerializeField, Min(0f)] private float workBlendSeconds = 0.12f;

        private readonly Dictionary<string, AnimationClip> clips = new();
        private readonly Dictionary<string, GameObject> modelParts = new();
        private readonly List<GameObject> wornParts = new();
        private readonly Dictionary<GameObject, GameObject> props = new();
        private GameObject heldProp;

        /// <summary>
        /// Speed at which an animation repeats a whole number of times in one work cycle, so hits keep pace with their effects.
        /// It repeats as many times as fits best without a big change of its natural speed, but at least once.
        /// </summary>
        public static float WorkSpeed(float clipSeconds, float cycleSeconds)
        {
            if (clipSeconds <= 0f || cycleSeconds <= 0f)
            {
                return 1f;
            }

            // Rounds down up to .6, because one slower swing looks better than two hasty ones.
            int repeats = Mathf.Max(1, Mathf.CeilToInt(cycleSeconds / clipSeconds - 0.6f));
            return repeats * clipSeconds / cycleSeconds;
        }

        private void Awake()
        {
            if (animator == null)
            {
                return;
            }

            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
            {
                clips[clip.name] = clip;
            }

            foreach (Transform part in animator.GetComponentsInChildren<Transform>(includeInactive: true))
            {
                modelParts[part.name] = part.gameObject;
            }
        }

        private void OnEnable()
        {
            hero.SelectionChanged += ShowSelection;
            hero.ActivityChanged += ShowActivity;
            hero.HeldItemChanged += OnHeldItemChanged;
            hero.WorkStarted += ShowWork;
            hero.Inventory.Changed += ShowWornItems;

            ShowSelection(hero.IsSelected);
            ShowActivity(hero.Activity);
            ShowWornItems();
        }

        private void OnDisable()
        {
            hero.SelectionChanged -= ShowSelection;
            hero.ActivityChanged -= ShowActivity;
            hero.HeldItemChanged -= OnHeldItemChanged;
            hero.WorkStarted -= ShowWork;
            hero.Inventory.Changed -= ShowWornItems;
        }

        private void OnHeldItemChanged(ItemDefinition item) => ShowHeldProp();

        private void ShowSelection(bool isSelected)
        {
            if (selectionRing != null)
            {
                selectionRing.SetActive(isSelected);
            }
        }

        private void ShowActivity(HeroActivity activity)
        {
            ShowHeldProp();
            if (animator != null)
            {
                animator.SetInteger(ActivityParameter, (int)activity);
            }
        }

        private void ShowWork()
        {
            string state = hero.Activity.ToString();
            if (animator == null || !clips.TryGetValue(state, out AnimationClip clip))
            {
                return;
            }

            float speed = WorkSpeed(clip.length, hero.Target.GetWorkSeconds(hero));
            animator.SetFloat(WorkSpeedParameter, speed);

            // The animation starts right after a hit, so the next hit comes exactly when the cycle ends.
            // Unity counts this offset in seconds of the animation played at its current speed.
            float secondsToHit = hitMoment * clip.length / speed;
            animator.CrossFadeInFixedTime(state, workBlendSeconds, 0, secondsToHit);
        }

        private void ShowHeldProp()
        {
            ItemDefinition tool = hero.HeldItem;
            GameObject toolPrefab = tool != null ? tool.HeldPrefab : null;
            GameObject prefab = hero.Activity == HeroActivity.Build ? buildPropPrefab : toolPrefab;

            if (heldProp != null)
            {
                heldProp.SetActive(false);
                heldProp = null;
            }

            if (prefab == null || handSocket == null)
            {
                return;
            }

            // The same few tools are used over and over, so each is created once and then only shown and hidden.
            if (!props.TryGetValue(prefab, out heldProp))
            {
                heldProp = Instantiate(prefab, handSocket);
                props.Add(prefab, heldProp);
            }

            heldProp.SetActive(true);
        }

        private void ShowWornItems()
        {
            foreach (GameObject part in wornParts)
            {
                part.SetActive(false);
            }

            wornParts.Clear();
            foreach (ItemAmount owned in hero.Inventory.Items)
            {
                if (modelParts.TryGetValue(owned.Item.WornPartName, out GameObject part))
                {
                    part.SetActive(true);
                    wornParts.Add(part);
                }
            }
        }
    }
}

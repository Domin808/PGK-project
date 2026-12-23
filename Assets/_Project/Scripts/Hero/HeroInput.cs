using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PGK
{
    /// <summary>
    /// Turns the mouse into orders: the left button selects the hero, the right one sends him to a place or to work.
    /// </summary>
    public class HeroInput : MonoBehaviour
    {
        [SerializeField] private GameSession session;
        [SerializeField] private InputActionAsset controls;
        [Tooltip("Appears where the hero is sent and has to disappear by itself. Optional.")]
        [SerializeField] private GameObject orderMarkerPrefab;

        [Header("What the mouse can hit")]
        [SerializeField] private LayerMask heroLayers;
        [SerializeField] private LayerMask interactableLayers;
        [Tooltip("Ground and water. A click on water is an order too, but one the hero has to refuse.")]
        [SerializeField] private LayerMask groundLayers;

        private InputAction selectAction;
        private InputAction orderAction;
        private InputAction pointAction;

        private Camera viewCamera;
        private IInteractable hovered;
        private Collider pointedCollider;
        private IInteractable pointedObject;

        public event Action<IInteractable> HoveredChanged;

        /// <summary>The player has sent the hero to this point on the ground.</summary>
        public event Action<Vector3> GroundOrdered;

        /// <summary>Set by the UI. While it returns true, clicks do not reach the world. May be null.</summary>
        public Func<bool> PointerOverUi { get; set; }

        /// <summary>The object under the cursor that a right click would use, or null.</summary>
        public IInteractable Hovered => hovered.Exists() ? hovered : null;

        private void Awake()
        {
            selectAction = controls.FindAction("Hero/Select", throwIfNotFound: true);
            orderAction = controls.FindAction("Hero/Order", throwIfNotFound: true);
            pointAction = controls.FindAction("Hero/Point", throwIfNotFound: true);
        }

        private void OnEnable()
        {
            selectAction.Enable();
            orderAction.Enable();
            // Shared with the camera, so it is not disabled in OnDisable.
            pointAction.Enable();
        }

        private void Start()
        {
            viewCamera = Camera.main;
            if (viewCamera == null)
            {
                Debug.LogError("HeroInput needs a main camera in the scene. Add Prefabs/Cameras/CameraRig.prefab.", this);
            }

            // Without a hero there is no one to give orders to. GameSession has already reported it.
            enabled = viewCamera != null && session.Hero != null;
        }

        private void OnDisable()
        {
            selectAction.Disable();
            orderAction.Disable();
            SetHovered(null);
        }

        private void Update()
        {
            if (session.IsPaused || IsPointerOverUi())
            {
                SetHovered(null);
                return;
            }

            Ray pointer = viewCamera.ScreenPointToRay(pointAction.ReadValue<Vector2>());
            SetHovered(FindInteractable(pointer));

            if (selectAction.WasPressedThisFrame())
            {
                session.Hero.SetSelected(Raycast(pointer, heroLayers, out _));
            }

            if (orderAction.WasPressedThisFrame())
            {
                GiveOrder(session.Hero, pointer);
            }
        }

        private bool IsPointerOverUi() => PointerOverUi != null && PointerOverUi();

        private void GiveOrder(Hero hero, Ray pointer)
        {
            if (!hero.IsSelected)
            {
                hero.Refuse(new Refusal(RefusalReason.HeroNotSelected));
            }
            else if (session.Placer.IsPlacing)
            {
                session.Placer.TryPlace(hero);
            }
            else if (Hovered == null)
            {
                SendToGround(hero, pointer);
            }
            else if (Hovered != hero.Target)
            {
                // Clicking again on what the hero already does is not a new order. It would only waste the started cycle.
                hero.InteractWith(Hovered);
            }
        }

        private void SendToGround(Hero hero, Ray pointer)
        {
            if (!Raycast(pointer, groundLayers, out RaycastHit hit))
            {
                hero.Refuse(new Refusal(RefusalReason.Unreachable));
                return;
            }

            if (!hero.MoveTo(hit.point))
            {
                return;
            }

            if (orderMarkerPrefab != null)
            {
                Instantiate(orderMarkerPrefab, hit.point, Quaternion.identity);
            }

            GroundOrdered?.Invoke(hit.point);
        }

        /// <summary>The usable object under the pointer. Hills hide objects, so the ground counts as well.</summary>
        private IInteractable FindInteractable(Ray pointer)
        {
            Raycast(pointer, interactableLayers | groundLayers, out RaycastHit hit);

            // This runs every frame, so components are searched only when the pointer moves to another collider.
            if (hit.collider != pointedCollider)
            {
                pointedCollider = hit.collider;
                pointedObject = pointedCollider != null ? pointedCollider.GetComponentInParent<IInteractable>() : null;
            }

            return pointedObject.IsUsable() ? pointedObject : null;
        }

        private static bool Raycast(Ray ray, LayerMask layers, out RaycastHit hit)
        {
            return Physics.Raycast(ray, out hit, Mathf.Infinity, layers, QueryTriggerInteraction.Ignore);
        }

        private void SetHovered(IInteractable interactable)
        {
            if (interactable != hovered)
            {
                hovered = interactable;
                HoveredChanged?.Invoke(interactable);
            }
        }
    }
}

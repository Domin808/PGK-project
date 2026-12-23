using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PGK
{
    /// <summary>
    /// Shows the island from above at a fixed angle. This object stands at the point the player looks at,
    /// and the camera is its child, moved back by the current distance.
    /// </summary>
    public class CameraRig : MonoBehaviour
    {
        [SerializeField] private Camera viewCamera;
        [SerializeField] private InputActionAsset controls;
        [Tooltip("The camera starts at this object and returns to it with the space bar.")]
        [SerializeField] private Transform focus;

        [Header("Angle, in degrees")]
        [SerializeField, Range(10f, 89f)] private float pitch = 50f;
        [SerializeField] private float yaw = 45f;

        [Header("Panning")]
        [Tooltip("Metres per second at the smallest distance.")]
        [SerializeField, Min(0f)] private float nearPanSpeed = 12f;
        [Tooltip("Metres per second at the largest distance.")]
        [SerializeField, Min(0f)] private float farPanSpeed = 30f;
        [Tooltip("Width in pixels of the screen edge that moves the camera.")]
        [SerializeField, Min(0f)] private float edgeMargin = 12f;

        [Header("Zoom, in metres from the point")]
        [SerializeField, Min(1f)] private float minDistance = 14f;
        [SerializeField, Min(1f)] private float maxDistance = 45f;
        [SerializeField, Min(1f)] private float startDistance = 26f;
        [Tooltip("Metres per one notch of the mouse wheel.")]
        [SerializeField, Min(0f)] private float zoomStep = 3f;
        [SerializeField, Min(0.01f)] private float zoomSmoothTime = 0.08f;

        [Header("Return to the focus")]
        [Tooltip("Seconds.")]
        [SerializeField, Min(0.01f)] private float returnDuration = 0.35f;

        [Header("Area the point stays in")]
        [SerializeField] private Vector2 areaCenter = Vector2.zero;
        [SerializeField, Min(1f)] private float areaRadius = 115f;

        [Header("Ground")]
        [SerializeField] private LayerMask groundLayers;
        [Tooltip("The point never goes lower, also where there is no ground.")]
        [SerializeField] private float waterLevel = 0f;
        [Tooltip("Ground is searched from this height down. Must be above the highest mountain.")]
        [SerializeField] private float groundSearchHeight = 100f;
        [SerializeField, Min(0.01f)] private float heightSmoothTime = 0.15f;
        [Tooltip("Smallest height of the camera above the ground right below it.")]
        [SerializeField, Min(0f)] private float cameraClearance = 2f;

        private InputActionMap cameraMap;
        private InputAction panAction;
        private InputAction zoomAction;
        private InputAction centerAction;
        private InputAction pointAction;

        private Vector3 point;
        private float distance;
        private float targetDistance;

        private bool isReturning;
        private float returnTime;
        private Vector3 returnStart;

        private bool isWindowActive;
        private bool isPointerKnown;

        public Camera Camera => viewCamera;

        /// <summary>Set by the UI. While it returns true, the mouse wheel does not zoom, so it can scroll a window. May be null.</summary>
        public Func<bool> PointerOverUi { get; set; }

        /// <summary>
        /// Sets the object the camera returns to with the space bar and shows it at once, without a movement.
        /// </summary>
        public void SetFocus(Transform newFocus)
        {
            focus = newFocus;
            JumpToFocus();
        }

        private void Awake()
        {
            cameraMap = controls.FindActionMap("Camera", throwIfNotFound: true);
            panAction = cameraMap.FindAction("Pan", throwIfNotFound: true);
            zoomAction = cameraMap.FindAction("Zoom", throwIfNotFound: true);
            centerAction = cameraMap.FindAction("CenterOnHero", throwIfNotFound: true);
            pointAction = controls.FindAction("Hero/Point", throwIfNotFound: true);

            distance = startDistance;
            targetDistance = startDistance;
            point = CameraMath.ClampToCircle(transform.position, areaCenter, areaRadius);
        }

        private void OnEnable()
        {
            cameraMap.Enable();
            // Shared with the hero controls, so it is not disabled in OnDisable.
            pointAction.Enable();
            isWindowActive = Application.isFocused;
        }

        private void Start()
        {
            point.y = GroundHeight(point);
            PlaceCamera();
            JumpToFocus();
        }

        private void OnDisable()
        {
            cameraMap.Disable();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            isWindowActive = hasFocus;
        }

        // Runs after Update, so the hero has already moved in this frame.
        private void LateUpdate()
        {
            if (Time.timeScale == 0f)
                return;

            float deltaTime = Time.deltaTime;
            Zoom(deltaTime);

            if (!isReturning && focus != null && centerAction.WasPressedThisFrame())
                StartReturn();

            if (isReturning && focus != null)
                Return(deltaTime);
            else
                Pan(deltaTime);

            PlaceCamera();
        }

        private void Zoom(float deltaTime)
        {
            bool isPointerOverUi = PointerOverUi != null && PointerOverUi();
            float scroll = isPointerOverUi ? 0f : zoomAction.ReadValue<Vector2>().y;
            targetDistance = CameraMath.ZoomedDistance(targetDistance, scroll, zoomStep, minDistance, maxDistance);
            distance = CameraMath.Smooth(distance, targetDistance, zoomSmoothTime, deltaTime);
        }

        private void Pan(float deltaTime)
        {
            Vector2 screenDirection = panAction.ReadValue<Vector2>() + ReadEdgeDirection();
            float speed = CameraMath.PanSpeed(distance, minDistance, maxDistance, nearPanSpeed, farPanSpeed);

            point += CameraMath.PanDirection(screenDirection, yaw) * (speed * deltaTime);
            point = CameraMath.ClampToCircle(point, areaCenter, areaRadius);
            point.y = CameraMath.Smooth(point.y, GroundHeight(point), heightSmoothTime, deltaTime);
        }

        private Vector2 ReadEdgeDirection()
        {
            Vector2 pointer = pointAction.ReadValue<Vector2>();

            // The position reads (0, 0), which is a screen corner, when the action is disabled
            // and until the mouse moves for the first time.
            isPointerKnown = pointAction.enabled && (isPointerKnown || pointer != Vector2.zero);
            if (!isPointerKnown || !isWindowActive)
                return Vector2.zero;

            return CameraMath.EdgeDirection(pointer, new Vector2(Screen.width, Screen.height), edgeMargin);
        }

        private void StartReturn()
        {
            isReturning = true;
            returnTime = 0f;
            returnStart = point;
        }

        private void Return(float deltaTime)
        {
            returnTime += deltaTime;
            float progress = Mathf.SmoothStep(0f, 1f, returnTime / returnDuration);

            // The focus may be walking, so its position is read in every frame.
            point = Vector3.Lerp(returnStart, FocusPoint(), progress);
            isReturning = returnTime < returnDuration;
        }

        private void JumpToFocus()
        {
            if (focus == null)
                return;

            isReturning = false;
            point = FocusPoint();
            PlaceCamera();
        }

        private Vector3 FocusPoint()
        {
            Vector3 focusPoint = CameraMath.ClampToCircle(focus.position, areaCenter, areaRadius);
            focusPoint.y = GroundHeight(focusPoint);
            return focusPoint;
        }

        private void PlaceCamera()
        {
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 toCamera = rotation * Vector3.back * distance;

            // Behind a steep slope the camera would end up inside the hill, so the whole rig moves up.
            Vector3 cameraPosition = point + toCamera;
            float lowestHeight = GroundHeight(cameraPosition) + cameraClearance;
            float lift = Mathf.Max(0f, lowestHeight - cameraPosition.y);

            transform.SetPositionAndRotation(point + Vector3.up * lift, rotation);
            viewCamera.transform.SetLocalPositionAndRotation(Vector3.back * distance, Quaternion.identity);
        }

        private float GroundHeight(Vector3 position)
        {
            var origin = new Vector3(position.x, groundSearchHeight, position.z);
            bool isGround = Physics.Raycast(origin, Vector3.down, out RaycastHit hit, Mathf.Infinity,
                groundLayers, QueryTriggerInteraction.Ignore);
            return isGround ? Mathf.Max(hit.point.y, waterLevel) : waterLevel;
        }
    }
}

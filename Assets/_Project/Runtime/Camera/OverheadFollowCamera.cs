using SphereCorridor.Foundation;
using SphereCorridor.Movement;
using UnityEngine;

namespace SphereCorridor.CameraSystem
{
    /// <summary>
    /// Follows the player from an elevated three-quarter angle with speed-based
    /// look-ahead. World X remains screen-horizontal and both corridor walls stay visible.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(100)]
    public sealed class OverheadFollowCamera : MonoBehaviour
    {
        private const string LogSubsystem = "Camera";

        [Header("Player tracking")]
        [SaintsField.Required("Assign the camera target.")]
        [SerializeField] private Transform target;
        [SaintsField.Required("Assign the player motor for speed look-ahead.")]
        [SerializeField] private PlayerMovementMotor motor;

        [Header("Camera settings")]
        [SaintsField.Required("Assign the camera definition.")]
        [SerializeField] private MovementCameraDefinition definition;

        private Camera sceneCamera;
        private readonly Plane[] viewPlanes = new Plane[6];
        private float followVelocity;
        private float laneVelocity;
        private float laneFocus;
        private float deckFocus;
        private float deckVelocity;
        private bool transferFramed;
        private Corridor.Generation.SplitJourney split;
        internal Corridor.Generation.SplitJourney Split
        {
            get => split;
            set { split = value; transferFramed = false; }
        }
        private bool configurationValid;
        private float forwardFocusX;
        private float? arenaCenter;
        private float zoom = 1f;
        private float zoomVelocity;
        private bool returning;
        internal SphereCorridor.Corridor.CorridorSegmentStreamer ActiveCorridor { private get; set; }

        // Ease out ahead of a near-side attack. Steering, hovering and firing never drive the camera.
        private float ExteriorZoom(float at)
        {
            if (ActiveCorridor == null) return 1f;
            float amount = 0;
            var segments = ActiveCorridor.LiveSegments;
            for (int i = 0; i < segments.Count; ++i)
            {
                var segment = segments[i];
                if (segment == null || segment.EndX < at - 14 || segment.StartX > at + 25 ||
                    !segment.TryGetComponent(out SphereCorridor.Corridor.Grid.GridSegmentAssembler grid)) continue;
                var drone = grid.Exterior;
                if (drone == null || (drone.Side > 0 && drone.Station == null)) continue;
                // Keep both borders readable throughout a flyby. No camera tracking of the insect.
                float distance = drone.transform.position.x - at;
                if (drone.IsFlyby)
                    distance = Mathf.Min(0f, segment.EndX - at) + Mathf.Max(0f, segment.StartX - at);
                float fade = Mathf.Clamp01(Mathf.Min((25f - distance) / 11f, (distance + 14f) / 10f));
                amount = Mathf.Max(amount, fade * fade * (3 - 2 * fade));
            }
            return 1f + .19f * amount;
        }

        internal void FrameArena(float center)
        {
            arenaCenter = center;
            returning = false;
            followVelocity = 0f;
        }

        internal void LeaveArena()
        {
            arenaCenter = null;
            returning = true;
            followVelocity = 0f;
        }

        /// <summary>
        /// Gets the current world X coordinate of the permitted rear screen margin.
        /// Only the vehicle is constrained by this inner margin.
        /// </summary>
        public float RearBoundaryX { get; private set; }

        /// <summary>Gets whether the camera has successfully projected its rear boundary.</summary>
        public bool HasRearBoundary { get; private set; }

        /// <summary>
        /// Assigns the generated movement-lab target, motor, and tuning asset.
        /// </summary>
        public void Configure(
            Transform followTarget,
            PlayerMovementMotor movementMotor,
            MovementCameraDefinition cameraDefinition)
        {
            target = followTarget;
            motor = movementMotor;
            definition = cameraDefinition;
        }

        /// <summary>
        /// Snaps to the initial composition before smooth following begins.
        /// </summary>
        private void Start()
        {
            sceneCamera = GetComponent<Camera>();
            configurationValid = sceneCamera != null && target != null && motor != null && definition != null;
            if (!configurationValid)
            {
                AppLog.Error(LogSubsystem, "Overhead camera references are incomplete.", this);
                enabled = false;
                return;
            }

            forwardFocusX = target.position.x;
            ApplyCameraPose(useSmoothing: false);
            UpdateRearBoundary();
            AppLog.Info(LogSubsystem, "Elevated three-quarter corridor camera initialized.", this);
        }

        /// <summary>
        /// Updates after movement so interpolation does not introduce visible follow jitter.
        /// </summary>
        private void LateUpdate()
        {
            if (configurationValid)
            {
                if (Time.deltaTime > 0f)
                {
                    ApplyCameraPose(useSmoothing: true);
                }
                UpdateRearBoundary();
            }
        }

        /// <summary>
        /// Computes a forward focus point and looks downward across the corridor width.
        /// </summary>
        private void ApplyCameraPose(bool useSmoothing, float? recoveryX = null)
        {
            float speedRatio = Mathf.Clamp01(motor.CurrentSpeed / definition.SpeedForMaximumLookAhead);
            float lookAhead = Mathf.Lerp(definition.MinimumLookAhead, definition.MaximumLookAhead, speedRatio);

            // Keep camera height tied to the corridor rather than to the jumping player.
            // This makes the sphere visibly rise and fall instead of having the camera
            // cancel its vertical motion.
            float requestedFocusX = (recoveryX ?? target.position.x) + lookAhead;
            // Track both directions after victory until the player reaches the open exit.
            bool manual = motor.Arena != null;
            forwardFocusX = arenaCenter ?? (manual || returning ? requestedFocusX :
                Mathf.Max(forwardFocusX, requestedFocusX));
            returning = false;

            // A damped camera looking at an undamped target yaws on every speed change.
            float x = useSmoothing
                ? Mathf.SmoothDamp(transform.position.x, forwardFocusX, ref followVelocity, definition.PositionSmoothTime)
                : forwardFocusX;
            Vector3 offset = new Vector3(0f, definition.Height, -definition.DepthDistance);
            float desired = 1f;
            if (arenaCenter.HasValue)
            {
                // Fit 40 m horizontally including a near-side jump. Keep the pitch constant.
                float halfHeight = Mathf.Tan(sceneCamera.fieldOfView * Mathf.Deg2Rad * .5f);
                float halfWidth = halfHeight * sceneCamera.aspect;
                float required = Mathf.Max(21f / Mathf.Max(.1f, halfWidth), 7.5f / halfHeight);
                desired = Mathf.Max(1f, (required + 7f) / offset.magnitude);
            }
            if (Split != null && !arenaCenter.HasValue)
            {
                float at = recoveryX ?? target.position.x;
                float delta = Mathf.Min(Mathf.Abs(at - Split.ForkStart - 20f),
                    Split.Pending ? 100f : Mathf.Abs(at - Split.JoinStart - 16f));
                float amount = Split.ExitCount > 2 ? .35f : .16f;
                desired += amount * Mathf.Clamp01((32f - delta) / 18f);
            }
            if (!arenaCenter.HasValue) desired = Mathf.Max(desired, ExteriorZoom(recoveryX ?? target.position.x));
            zoom = useSmoothing ? Mathf.SmoothDamp(zoom, desired, ref zoomVelocity, definition.PositionSmoothTime) : desired;
            // Use the deck, never the player's steering, roll or jump, for lateral framing.
            float travel = recoveryX ?? target.position.x;
            float centre = Split?.CorridorAt(travel).Centre ?? ActiveCorridor?.BendOffset(travel) ?? 0f;
            float height = Split?.FloorY(travel) ?? 0f;
            deckFocus = useSmoothing
                ? Mathf.SmoothDamp(deckFocus, height, ref deckVelocity, definition.PositionSmoothTime)
                : height;
            // Cut once at the portal instead of sweeping the camera across empty space.
            bool cut = Split != null && Split.Transferred && !transferFramed;
            if (cut)
            {
                transferFramed = true;
                laneVelocity = 0f;
            }
            laneFocus = useSmoothing && !cut
                ? Mathf.SmoothDamp(laneFocus, centre, ref laneVelocity, definition.PositionSmoothTime)
                : centre;
            transform.SetPositionAndRotation(new Vector3(x, definition.FocusHeight + deckFocus, laneFocus) + offset * zoom,
                Quaternion.LookRotation(-offset, Vector3.up));
        }

        internal void RecenterAfterRespawn(float x)
        {
            if (configurationValid)
            {
                followVelocity = laneVelocity = deckVelocity = 0f;
                zoomVelocity = 0f;
                forwardFocusX = x;
                ApplyCameraPose(false, x);
                UpdateRearBoundary();
            }
        }

        /// <summary>Test the whole deck and walls after crossing the gameplay margin.</summary>
        public bool IsBehindView(Bounds segmentBounds, float safetyMargin)
        {
            if (!HasRearBoundary || segmentBounds.max.x >= RearBoundaryX)
            {
                return false;
            }

            segmentBounds.Expand(new Vector3(2f * Mathf.Max(0f, safetyMargin), 0f, 0f));
            GeometryUtility.CalculateFrustumPlanes(sceneCamera, viewPlanes);
            return !GeometryUtility.TestPlanesAABB(viewPlanes, segmentBounds);
        }

        /// <summary>
        /// Projects the configured viewport margin onto the player's movement plane.
        /// Using the real camera ray keeps the boundary correct after aspect-ratio changes.
        /// </summary>
        private void UpdateRearBoundary()
        {
            Ray boundaryRay = sceneCamera.ViewportPointToRay(
                new Vector3(definition.RearViewportMargin, 0.5f, 0f));
            Plane movementPlane = new Plane(Vector3.up, new Vector3(0f, definition.FocusHeight + deckFocus, 0f));

            HasRearBoundary = movementPlane.Raycast(boundaryRay, out float enter);
            if (HasRearBoundary)
            {
                RearBoundaryX = boundaryRay.GetPoint(enter).x;
            }
        }
    }
}

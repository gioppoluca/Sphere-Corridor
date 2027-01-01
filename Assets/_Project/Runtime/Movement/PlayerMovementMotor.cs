using SphereCorridor.Foundation;
using SphereCorridor.Corridor.Grid;
using SphereCorridor.Combat;
using SphereCorridor.Corridor;
using SphereCorridor.Presentation;
using UnityEngine;

namespace SphereCorridor.Movement
{
    /// <summary>
    /// Implements the motor-controlled dynamic Rigidbody specified by the GDD.
    /// The root translates without physical rolling; a child shell supplies visual rotation.
    /// </summary>
    public sealed class PlayerMovementMotor : MonoBehaviour
    {
        private const string LogSubsystem = "Movement";
        internal Corridor.CorridorSegmentStreamer ActiveCorridor { get; set; }
        internal Corridor.Generation.SplitJourney Split { get; set; }
        private float deckSpeed;
        private Transform equipmentRing;
        private Quaternion forwardRing;
        private readonly System.Collections.Generic.List<FiringStation> ports = new System.Collections.Generic.List<FiringStation>();
        public FiringStation Station { get; private set; }
        public bool Docked => Station != null && Station.Cycle.Attached;

        internal void Register(FiringStation port)
        {
            if (!ports.Contains(port)) ports.Add(port);
        }

        internal void Unregister(FiringStation port)
        {
            if (Station == port) LeaveStation();
            ports.Remove(port);
        }

        internal void LeaveStation()
        {
            if (Station != null) Station.Interrupt();
            if (equipmentRing != null && Station != null) equipmentRing.localRotation = forwardRing;
            Station = null;
        }

        private void OnDisable() => LeaveStation();

        private bool DriveStation(float dt)
        {
            bool pressed = input.ConsumeInteractPressed();
            if (!Docked)
            {
                Station = null;
                if (Arena != null || WebFactor < 1f || hull == null || hull.HasSpawnProtection) return false;
                foreach (var port in ports)
                {
                    if (port == null || !port.Available) continue;
                    float distance = port.transform.position.x - body.position.x;
                    if (distance < -.8f || distance > 14f) continue;
                    Station = port;
                    break;
                }
            }
            if (Station == null) return false;
            bool attached = Docked;
            if (!Station.Drive(body.position, IsGrounded && !forcedAscent, pressed, input.FireHeld, dt,
                out var drive, out float turn))
            {
                if (attached) LeaveStation();
                return false;
            }
            input.ConsumeJumpPressed();
            ClearBufferedJump();
            TargetSpeed = drive.x;
            body.linearVelocity = drive;
            if (equipmentRing != null)
                equipmentRing.localRotation = Quaternion.AngleAxis(-90f * Station.Side * turn, Vector3.up) * forwardRing;
            visualShell.localRotation = shellRotation.Step(drive, true, dt, definition);
            return true;
        }
        internal FloorContact Contact { get; private set; }
        private FloorPanel supportPanel;
        private Health hull;
        private bool forcedAscent;
        public float WebFactor => Contact?.WebFactor ?? 1f;
        public float ForwardFactor => Contact?.ForwardFactor ?? 1f;

        internal void ResetSurface()
        {
            Contact?.Reset();
            forcedAscent = false;
        }

        public float Grip => Contact?.Grip ?? 1f;
        public string Surface => Contact?.Surface ?? "none";
        public float AlarmRemaining => Contact?.AlarmSeconds ?? 0f;
        internal void ResetDeckSpeed() => deckSpeed = 0f;

        private const int GroundHitCapacity = 8;

        [Header("Motion and input")]
        [SaintsField.Required("Assign the movement definition.")]
        [SerializeField] private PlayerMovementDefinition definition;
        internal PlayerMovementDefinition Definition => definition;
        [SaintsField.Required("Assign the player input reader.")]
        [SerializeField] private PlayerInputReader input;

        [Header("Physics")]
        [SaintsField.Required("Assign the player Rigidbody.")]
        [SerializeField] private Rigidbody body;
        [SaintsField.Required("Assign the sphere collider.")]
        [SerializeField] private SphereCollider bodyCollider;

        [Header("Presentation")]
        [SaintsField.Required("Assign the rotating visual shell.")]
        [SerializeField] private Transform visualShell;

        [Header("Ground detection")]
        [SerializeField] private LayerMask groundMask = ~0;

        private readonly RaycastHit[] groundHits = new RaycastHit[GroundHitCapacity];
        private ShellRotation shellRotation;
        private float coyoteTimeRemaining;
        private float jumpBufferRemaining;
        internal ArenaState Arena { get; set; }
        private bool wasGrounded;
        private bool configurationValid;
        private bool groundCapacityWarningIssued;

        /// <summary>
        /// Notifies presentation components after airborne movement reaches valid ground.
        /// The value is the positive downward impact speed measured before adhesion.
        /// </summary>
        public event System.Action<float> Landed;

        /// <summary>
        /// Gets the measured world speed along the corridor's positive X axis.
        /// </summary>
        public float CurrentSpeed => body == null ? 0f : body.linearVelocity.x;

        /// <summary>
        /// Gets the current world vertical speed for the debug overlay and camera diagnostics.
        /// </summary>
        public float VerticalSpeed => body == null ? 0f : body.linearVelocity.y;

        /// <summary>Current signed visual lean for movement diagnostics.</summary>
        public float ShellLeanDegrees => shellRotation?.LeanDegrees ?? 0f;

        /// <summary>Gets measured cross-corridor speed on the world Z axis.</summary>
        public float LateralSpeed => body == null ? 0f : body.linearVelocity.z;

        /// <summary>
        /// Gets whether the most recent physics probe found a valid walkable surface.
        /// </summary>
        public bool IsGrounded { get; private set; }

        /// <summary>
        /// Gets the last target speed selected by the hybrid movement rule.
        /// </summary>
        public float TargetSpeed { get; private set; }

        /// <summary>Discard a pending launch when a modal interface takes focus.</summary>
        public void ClearBufferedJump()
        {
            jumpBufferRemaining = 0f;
        }

        /// <summary>
        /// Gets the current normalized horizontal input for diagnostics.
        /// </summary>
        public float HorizontalInput => input == null ? 0f : input.Horizontal;

        /// <summary>Gets current cross-corridor input for diagnostics.</summary>
        public float LateralInput => input == null ? 0f : input.Lateral;

        /// <summary>
        /// Assigns generated scene references without exposing writable public fields.
        /// </summary>
        public void Configure(
            PlayerMovementDefinition movementDefinition,
            PlayerInputReader inputReader,
            Rigidbody rigidbodyComponent,
            SphereCollider sphereCollider,
            Transform shell)
        {
            definition = movementDefinition;
            input = inputReader;
            body = rigidbodyComponent;
            bodyCollider = sphereCollider;
            visualShell = shell;
        }

        /// <summary>
        /// Verifies authoring references and configures the Rigidbody as a stable 2.5D motor.
        /// </summary>
        private void Awake()
        {
            configurationValid = ValidateConfiguration();
            if (!configurationValid)
            {
                enabled = false;
                return;
            }

            hull = GetComponent<Health>();
            // Same direct-child contract as ModularSphereSetup.InstallRingPhysics.
            equipmentRing = transform.Find("Equipment Ring");
            if (equipmentRing != null) forwardRing = equipmentRing.localRotation;
            Contact = new FloorContact(hull);
            shellRotation = new ShellRotation(visualShell.localRotation);
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            // Rotation remains presentation-only, but Z is now a deliberate gameplay axis.
            body.constraints = RigidbodyConstraints.FreezeRotation;
            AppLog.Info(LogSubsystem, "M2 motor initialized with forward, lateral, and jump movement.", this);
        }

        /// <summary>
        /// Advances all motor state at Unity's fixed physics cadence.
        /// </summary>
        private void FixedUpdate()
        {
            if (!configurationValid)
            {
                return;
            }

            float deltaTime = Time.fixedDeltaTime;
            UpdateGroundState();
            if (hull != null && hull.IsDead) { LeaveStation(); return; }
            if (DriveStation(deltaTime)) return;
            UpdateForgivenessTimers(deltaTime);

            Vector3 velocity = body.linearVelocity;
            bool launching = jumpBufferRemaining > 0f && coyoteTimeRemaining > 0f;
            Contact.CheckPadExit(body.position);
            Contact.Step(launching ? null : supportPanel, ref velocity.x, definition.MaximumSpeed);
            if (hull != null && hull.IsDead) return;
            float acceleration;
            if (Arena != null)
            {
                TargetSpeed = Arena.Target(input.Horizontal, definition.InputDeadZone);
                acceleration = TargetSpeed * velocity.x <= 0f ? definition.BrakeDeceleration : definition.ForwardAcceleration;
            }
            else
            {
                TargetSpeed = PlayerMovementMath.CalculateTargetSpeed(velocity.x, input.Horizontal, definition, out acceleration);
            }

            if (!IsGrounded)
            {
                acceleration *= definition.AirControlMultiplier;
            }

            float forward = Contact.ForwardFactor * WebFactor;
            TargetSpeed *= forward;
            velocity.x = Mathf.MoveTowards(velocity.x, TargetSpeed, acceleration * Grip * deltaTime);
            if (forward < 1f)
            {
                float limit = definition.MaximumSpeed * forward;
                velocity.x = Mathf.Clamp(velocity.x, -limit, limit);
            }
            if (Arena != null)
            {
                Vector3 position = body.position;
                float corrected = Arena.ClampX(position.x);
                if (corrected != position.x)
                {
                    position.x = corrected;
                    body.position = position;
                }
                velocity.x = Arena.LimitSpeed(position.x, velocity.x, deltaTime);
            }
            float lateralAcceleration = definition.LateralAcceleration;
            if (!IsGrounded)
            {
                lateralAcceleration *= definition.AirControlMultiplier;
            }

            float lateralLimit = definition.MaximumLateralSpeed * WebFactor;
            float lateralTarget = input.Lateral * lateralLimit;
            velocity.z = Mathf.MoveTowards(velocity.z - deckSpeed, lateralTarget, lateralAcceleration * Grip * deltaTime);
            if (WebFactor < 1f) velocity.z = Mathf.Clamp(velocity.z, -lateralLimit, lateralLimit);
            deckSpeed = 0f;
            if (Split != null && Arena == null)
            {
                var point = body.position;
                if (Split.Pending && point.x < Split.BackLimit)
                {
                    point.x = Split.BackLimit;
                    body.position = point;
                    velocity.x = Mathf.Max(0f, velocity.x);
                }
                bool entered = Split.TryCommit(point.x, point.z, point.y - definition.SphereRadius);
                if (entered && Split.Transferred)
                {
                    point.z = Split.TransferZ(point.z);
                    body.position = point;
                    velocity.z = 0f;
                }
                if (!Split.Pending)
                {
                    if (point.x < Split.CommitX)
                    {
                        point.x = Split.CommitX;
                        body.position = point;
                    }
                    velocity.x = Mathf.Max(velocity.x, (Split.CommitX - point.x) / deltaTime);
                    float next = point.x + velocity.x * deltaTime;
                    if (Split.OnConnector(point.x) || Split.OnConnector(next))
                    {
                        float desiredZ = Split.Guide(point.x, next, point.z, velocity.z * deltaTime, out float drift);
                        deckSpeed = drift / deltaTime;
                        velocity.z = (desiredZ - point.z) / deltaTime;
                    }
                }
            }
            else if (Arena == null && ActiveCorridor?.Route?.Bend is Corridor.Generation.RoadShape bend)
            {
                var point = body.position;
                float at = point.x - ActiveCorridor.BendStart;
                float next = at + velocity.x * deltaTime;
                if (Mathf.Max(at, next) >= 0f && Mathf.Min(at, next) <= bend.ProjectedLength)
                {
                    float extent = ActiveCorridor.RunDefinition.Traversal.Extent;
                    float guided = point.z + bend.Sample(next).Z - bend.Sample(at).Z;
                    deckSpeed = (bend.SafeZ(next, guided, extent) - point.z) / deltaTime;
                    velocity.z = (bend.SafeZ(next, guided + velocity.z * deltaTime, extent) - point.z) / deltaTime;
                }
            }
            ApplyJumpAndGravity(ref velocity, deltaTime);
            if (IsGrounded && velocity.y < 0f && Split != null && Split.IsVertical && Arena == null)
            {
                float x = body.position.x;
                float rise = Split.FloorY(x + velocity.x * deltaTime) - Split.FloorY(x);
                velocity.y += rise / deltaTime;
            }

            // This is an intentional motor, not a force-only simulation: it owns
            // horizontal response and custom gravity while collisions remain dynamic.
            body.linearVelocity = velocity;
            visualShell.localRotation = shellRotation.Step(velocity, IsGrounded, deltaTime, definition);
        }

        /// <summary>
        /// Updates jump buffering and coyote time before evaluating a launch.
        /// </summary>
        private void UpdateForgivenessTimers(float deltaTime)
        {
            if (input.ConsumeJumpPressed())
            {
                jumpBufferRemaining = definition.JumpBufferTime;
            }
            else
            {
                jumpBufferRemaining = Mathf.Max(0f, jumpBufferRemaining - deltaTime);
            }

            if (IsGrounded)
            {
                coyoteTimeRemaining = definition.CoyoteTime;
            }
            else
            {
                coyoteTimeRemaining = Mathf.Max(0f, coyoteTimeRemaining - deltaTime);
            }
        }

        /// <summary>
        /// Applies buffered launch, variable jump height, custom gravity, and ground adhesion.
        /// </summary>
        private void ApplyJumpAndGravity(ref Vector3 velocity, float deltaTime)
        {
            if (velocity.y <= 0f) forcedAscent = false;
            if (Contact.LaunchImpulse > 0f)
            {
                velocity.y = Contact.LaunchImpulse;
                forcedAscent = true;
                IsGrounded = false;
                jumpBufferRemaining = coyoteTimeRemaining = 0f;
            }
            bool canLaunch = !forcedAscent && jumpBufferRemaining > 0f && coyoteTimeRemaining > 0f;
            if (canLaunch)
            {
                velocity.y = definition.JumpLaunchSpeed;
                jumpBufferRemaining = 0f;
                coyoteTimeRemaining = 0f;
                IsGrounded = false;
                AppLog.Info(LogSubsystem, $"Jump launched at {definition.JumpLaunchSpeed:F2} m/s.", this);
            }

            float gravityMultiplier = !forcedAscent && !input.JumpHeld && velocity.y > 0f
                ? definition.ReleasedJumpGravityMultiplier
                : 1f;

            velocity.y += definition.Gravity * gravityMultiplier * deltaTime;

            // A small downward velocity maintains stable contact without accumulating fall speed.
            if (IsGrounded && velocity.y < 0f)
            {
                velocity.y = -1f;
            }
        }

        /// <summary>
        /// Uses a non-allocating sphere cast and validated normals rather than collision flags.
        /// </summary>
        private void UpdateGroundState()
        {
            float probeRadius = definition.SphereRadius * definition.GroundProbeRadiusScale;
            float radiusDifference = definition.SphereRadius - probeRadius;
            Vector3 origin = body.position + Vector3.up * definition.GroundProbeStartOffset;
            float distance = definition.GroundProbeStartOffset + radiusDifference + definition.GroundProbeDistance;

            int hitCount = Physics.SphereCastNonAlloc(
                origin,
                probeRadius,
                Vector3.down,
                groundHits,
                distance,
                groundMask.value & Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);

            IsGrounded = false;
            supportPanel = null;
            for (int index = 0; index < hitCount; index++)
            {
                RaycastHit hit = groundHits[index];
                if (hit.collider == null || hit.collider == bodyCollider || hit.transform.IsChildOf(transform))
                {
                    continue;
                }

                if (hit.normal.y >= definition.MinimumGroundNormalY)
                {
                    IsGrounded = true;
                    // The jump probe extends below the body and overlaps lane edges. Require the
                    // actual contact patch under the centre, not just a neighbouring deck lip.
                    if (body.linearVelocity.y > .05f || !hit.collider.TryGetComponent(out FloorPanel panel))
                        continue;
                    Vector3 local = panel.transform.InverseTransformPoint(body.position);
                    if (Mathf.Abs(local.y - definition.SphereRadius) <= .035f && panel.Contains(local))
                    {
                        supportPanel = panel;
                        break;
                    }
                }
            }

            if (hitCount == GroundHitCapacity && !groundCapacityWarningIssued)
            {
                groundCapacityWarningIssued = true;
                AppLog.Warning(LogSubsystem, "Ground probe buffer reached capacity; inspect overlapping colliders.", this);
            }

            if (IsGrounded != wasGrounded)
            {
                if (IsGrounded)
                {
                    float impactSpeed = Mathf.Max(0f, -body.linearVelocity.y);
                    Landed?.Invoke(impactSpeed);
                }

                AppLog.Development(LogSubsystem, IsGrounded ? "Ground contact acquired." : "Ground contact lost.", this);
                wasGrounded = IsGrounded;
            }
        }

        /// <summary>
        /// Reports every missing dependency once instead of failing later with null references.
        /// </summary>
        private bool ValidateConfiguration()
        {
            if (definition == null || input == null || body == null || bodyCollider == null || visualShell == null)
            {
                AppLog.Error(LogSubsystem, "Movement motor references are incomplete.", this);
                return false;
            }

            if (!definition.IsValid(out string reason))
            {
                AppLog.Error(LogSubsystem, $"Movement definition is invalid: {reason}", definition);
                return false;
            }

            if (!Mathf.Approximately(bodyCollider.radius, definition.SphereRadius))
            {
                AppLog.Error(LogSubsystem, "SphereCollider radius differs from the movement definition.", this);
                return false;
            }

            return true;
        }

        /// <summary>
        /// Draws the current ground probe only when the object is selected in the Editor.
        /// </summary>
        private void OnDrawGizmosSelected()
        {
            if (definition == null || body == null)
            {
                return;
            }

            float probeRadius = definition.SphereRadius * definition.GroundProbeRadiusScale;
            float radiusDifference = definition.SphereRadius - probeRadius;
            Vector3 origin = body.position + Vector3.up * definition.GroundProbeStartOffset;
            float distance = definition.GroundProbeStartOffset + radiusDifference + definition.GroundProbeDistance;

            Gizmos.color = IsGrounded ? Color.green : Color.yellow;
            Gizmos.DrawWireSphere(origin + Vector3.down * distance, probeRadius);
        }
    }
}

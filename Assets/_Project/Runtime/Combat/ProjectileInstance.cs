using Stat = SphereCorridor.Corridor.Generation.ElementParameter;
using SphereCorridor.Foundation;
using SphereCorridor.Corridor.Grid;
using UnityEngine;

namespace SphereCorridor.Combat
{
    /// <summary>
    /// Runtime projectile driven by a trajectory asset. Swept volume queries prevent
    /// fast shots from tunnelling without giving the visual projectile physical force.
    /// </summary>
    public sealed class ProjectileInstance : MonoBehaviour
    {
        private const string LogSubsystem = "Combat";
        public float CollisionRadius => collisionRadius;
        private const int HitCapacity = 12;

        [SerializeField, Min(0.01f)] private float collisionRadius = 0.15f;
        [SerializeField] private LayerMask collisionMask = ~0;

        // The compound vehicle collides with invisible guides on Ignore Raycast.
        // Both the muzzle overlap and the subsequent sweep must pass through them.
        private int ShotMask => collisionMask.value & Physics.DefaultRaycastLayers;

        private readonly RaycastHit[] hits = new RaycastHit[HitCapacity];
        private readonly Collider[] overlaps = new Collider[HitCapacity];
        private ProjectilePoolFactory owningPool;
        private ProjectileSpawnRequest request;
        private Vector3 origin;
        private Vector3 direction;
        private float elapsed;
        private bool activeShot;
        private Presentation.ShotTrace trace;
        private Presentation.VFX.PulseTrace pulseTrace;
        private ReturnSettings bounce;
        private Collider reflector;
        private LineRenderer returnLine;
        private bool departed;
        public bool Returning { get; private set; }
        private bool Wave => !Returning && request.Weapon.Pattern == ShotPattern.Wave;
        private Vector3 WaveHalf => new Vector3(request.Weapon.WaveWidth * .5f, collisionRadius, collisionRadius);
        private bool measuringEntry;
        private SphereCollider interceptor;
        private TrailRenderer plume;
        private float turning, tracking;
        public bool Destructible => activeShot && interceptor != null && interceptor.enabled;
        public Vector3 Heading => direction;

        // A trigger can be targeted by weapons without pushing the vehicle or blocking movement.
        private void ArmMissile()
        {
            if (interceptor == null)
            {
                interceptor = gameObject.AddComponent<SphereCollider>();
                interceptor.isTrigger = true;
                plume = gameObject.AddComponent<TrailRenderer>();
                plume.time = .24f;
                plume.startWidth = .23f;
                plume.endWidth = .015f;
                plume.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var shell = GetComponentInChildren<MeshRenderer>(true);
                if (shell != null) plume.sharedMaterial = shell.sharedMaterial;
            }
            interceptor.radius = .32f / Mathf.Max(.001f, Mathf.Max(transform.lossyScale.x,
                Mathf.Max(transform.lossyScale.y, transform.lossyScale.z)));
            interceptor.enabled = true;
            plume.Clear();
            if (request.Faction == CombatFaction.Player && request.Weapon.Tracer != null)
                plume.sharedMaterial = request.Weapon.Tracer;
            else plume.sharedMaterial = GetComponentInChildren<MeshRenderer>(true)?.sharedMaterial;
            plume.enabled = true;
            turning = request.Stats?.Read(Stat.TurnRate, request.Weapon.TurnRate) ?? request.Weapon.TurnRate;
            tracking = request.Stats?.Read(Stat.TrackingTime, request.Weapon.TrackingTime) ?? request.Weapon.TrackingTime;
        }

        private bool IgnoreTrigger(Collider other)
        {
            if (!other.isTrigger) return false;
            return !other.TryGetComponent<ProjectileInstance>(out var missile) || missile == this ||
                !missile.Destructible || missile.request.Faction == request.Faction;
        }
        private LineRenderer beam;
        private MeshRenderer[] shell;

        /// <summary>Associates an instantiated projectile with the factory that reclaims it.</summary>
        public void ConfigurePool(ProjectilePoolFactory pool)
        {
            owningPool = pool;
        }

        internal bool IsInFlightFor(ProjectilePoolFactory factory) => activeShot && owningPool == factory;

        /// <summary>Drop per-shot state and references before the instance can be borrowed again.</summary>
        internal void ResetForPool(Transform parent)
        {
            activeShot = false;
            Returning = departed = false;
            reflector = null;
            bounce = default;
            if (returnLine != null) returnLine.enabled = false;
            if (interceptor != null)
            {
                interceptor.enabled = false;
                plume.enabled = false;
                plume.Clear();
            }
            turning = tracking = 0f;
            request = default;
            elapsed = 0f;
            origin = default;
            direction = default;
            trace?.Clear();
            pulseTrace?.Clear();
            if (beam != null) beam.enabled = false;
            if (shell != null) foreach (var mesh in shell) mesh.enabled = true;
            gameObject.SetActive(false);
            if (transform.parent != parent)
            {
                transform.SetParent(parent, false);
            }
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }

        /// <summary>Initializes all mutable state whenever a pooled instance is fired.</summary>
        public void Launch(in ProjectileSpawnRequest spawnRequest)
        {
            request = spawnRequest;
            origin = spawnRequest.Position;
            direction = spawnRequest.Direction.normalized;
            elapsed = 0f;
            activeShot = true;
            measuringEntry = owningPool != null && owningPool.EntryPlane.HasValue;
            transform.SetPositionAndRotation(origin, Quaternion.LookRotation(direction, Vector3.up));
            // A projectile has a radius. A sweep alone misses objects overlapping its
            // starting sphere, especially with the emitter already pressed against a wall.
            if (ResolveInitialContact())
            {
                if (Returning) gameObject.SetActive(true);
                else ReturnToPool();
                return;
            }

            if (request.Weapon.Pattern == ShotPattern.Seeker) ArmMissile();
            if (request.Weapon.IsBeam) EmitBeam();
            if (Returning) { gameObject.SetActive(true); return; }
            if (request.Pulse.Active)
            {
                shell ??= GetComponentsInChildren<MeshRenderer>(true);
                foreach (var mesh in shell) mesh.enabled = false;
                pulseTrace ??= new Presentation.VFX.PulseTrace(transform);
                pulseTrace.Show(request.Pulse);
            }
            else if (request.Faction == CombatFaction.Player && request.Weapon.Tracer != null)
            {
                if (Wave || request.Weapon.Pattern == ShotPattern.Seeker)
                {
                    shell ??= GetComponentsInChildren<MeshRenderer>(true);
                    foreach (var mesh in shell) mesh.enabled = false;
                }
                trace ??= new Presentation.ShotTrace(transform);
                trace.Show(request.Weapon, beam);
            }
            gameObject.SetActive(true);
        }

        // Damage is instantaneous. Only the tracer lives until the pool timeout.
        private void EmitBeam()
        {
            if (beam == null)
            {
                shell = GetComponentsInChildren<MeshRenderer>(true);
                var tracer = new GameObject("Laser");
                tracer.transform.SetParent(transform, false);
                beam = tracer.AddComponent<LineRenderer>();
                beam.useWorldSpace = true;
                beam.positionCount = 2;
                beam.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            beam.startWidth = beam.endWidth = .085f;
            foreach (var mesh in shell) mesh.enabled = false;
            beam.enabled = true;
            beam.sharedMaterial = request.Weapon.BeamMaterial;
            var delta = direction * request.Range;
            bool blocked = TryFindClosestHit(delta, out var hit);
            beam.SetPosition(0, origin);
            beam.SetPosition(1, blocked ? hit.point : origin + delta);
            if (blocked && !TryReturn(hit.collider, hit.point)) ApplyHit(hit.collider, hit.point);
        }

        private bool ResolveInitialContact()
        {
            int count = Wave
                ? Physics.OverlapBoxNonAlloc(origin, WaveHalf, overlaps, transform.rotation, ShotMask, QueryTriggerInteraction.Collide)
                : Physics.OverlapSphereNonAlloc(origin, collisionRadius, overlaps, ShotMask,
                QueryTriggerInteraction.Collide);
            if (count == HitCapacity)
            {
                // Overflow is exceptional. Query again rather than letting an omitted wall pass.
                System.Array.Clear(overlaps, 0, count);
                Collider[] all = Wave
                    ? Physics.OverlapBox(origin, WaveHalf, transform.rotation, ShotMask, QueryTriggerInteraction.Collide)
                    : Physics.OverlapSphere(origin, collisionRadius, ShotMask,
                    QueryTriggerInteraction.Collide);
                return ResolveNearest(all, all.Length);
            }

            return ResolveNearest(overlaps, count);
        }

        private bool ResolveNearest(Collider[] contacts, int count)
        {
            Collider nearest = null;
            Vector3 point = default;
            float best = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                Collider other = contacts[i];
                contacts[i] = null;
                if (other == null || IgnoreTrigger(other) || IsPartOfSource(other.transform) || Admits(other, direction))
                {
                    continue;
                }

                Vector3 candidate = other is MeshCollider mesh && !mesh.convex
                    ? other.bounds.ClosestPoint(origin)
                    : other.ClosestPoint(origin);
                float distance = (candidate - origin).sqrMagnitude;
                if (distance < best)
                {
                    nearest = other;
                    best = distance;
                    point = candidate;
                }
            }

            if (nearest == null)
            {
                return false;
            }

            if (!TryReturn(nearest, point)) ApplyHit(nearest, point);
            return true;
        }

        /// <summary>Evaluates trajectory and collision at the fixed simulation cadence.</summary>
        private void FixedUpdate()
        {
            if (!activeShot)
            {
                return;
            }

            if (request.Weapon == null)
            {
                ReturnToPool();
                return;
            }

            if (Returning) { TickReturn(); return; }
            float nextElapsed = elapsed + Time.fixedDeltaTime;
            // Sweep even the last fraction of a fast preview shot's fixed step.
            if (request.Pulse.Active) nextElapsed = Mathf.Min(nextElapsed, request.Lifetime);
            else if (nextElapsed >= request.Lifetime)
            {
                ReturnToPool();
                return;
            }

            if (request.Weapon.IsBeam)
            {
                trace?.Fade(1f - nextElapsed / request.Lifetime);
                elapsed = nextElapsed;
                return;
            }

            Vector3 desiredPosition;
            if (Destructible)
            {
                if (elapsed < tracking && request.Target != null && request.Target.gameObject.activeInHierarchy)
                {
                    Vector3 delta = request.Target.position - transform.position;
                    // Once the target has dodged past, do not loop back from off screen.
                    if (Vector3.Dot(direction, delta) <= 0f) tracking = 0f;
                    else direction = Vector3.RotateTowards(direction, delta.normalized,
                        turning * Mathf.Deg2Rad * Mathf.Min(tracking - elapsed, Time.fixedDeltaTime), 0f);
                }
                desiredPosition = transform.position + direction * (request.Speed * Time.fixedDeltaTime);
            }
            else desiredPosition = request.Weapon.Trajectory.EvaluatePosition(
                origin, direction, request.Speed, nextElapsed, request.Lifetime);
            Vector3 displacement = desiredPosition - transform.position;

            if (TryFindClosestHit(displacement, out RaycastHit hit))
            {
                if (TryReturn(hit.collider, hit.point)) return;
                ApplyHit(hit.collider, hit.point);
                ReturnToPool();
                return;
            }

            if (measuringEntry && owningPool.RecordEntry(desiredPosition, false)) measuringEntry = false;
            if (request.Pulse.Active)
            {
                if (nextElapsed >= request.Lifetime) { ReturnToPool(); return; }
                pulseTrace.Travel(request.Speed * nextElapsed);
            }
            transform.position = desiredPosition;
            if (displacement.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(displacement.normalized, Vector3.up);
            }

            elapsed = nextElapsed;
        }

        /// <summary>Finds the nearest non-source collider along this frame's swept path.</summary>
        private bool TryFindClosestHit(Vector3 displacement, out RaycastHit closest)
        {
            closest = default;
            float distance = displacement.magnitude;
            if (distance <= 0.0001f)
            {
                return false;
            }

            int count = Wave
                ? Physics.BoxCastNonAlloc(transform.position, WaveHalf, displacement / distance, hits,
                    transform.rotation, distance, ShotMask, QueryTriggerInteraction.Collide)
                : Physics.SphereCastNonAlloc(
                transform.position,
                collisionRadius,
                displacement / distance,
                hits,
                distance,
                ShotMask,
                QueryTriggerInteraction.Collide);

            var candidates = hits;
            if (count == HitCapacity)
            {
                candidates = Wave
                    ? Physics.BoxCastAll(transform.position, WaveHalf, displacement / distance, transform.rotation,
                        distance, ShotMask, QueryTriggerInteraction.Collide)
                    : Physics.SphereCastAll(transform.position, collisionRadius, displacement / distance,
                    distance, ShotMask, QueryTriggerInteraction.Collide);
                count = candidates.Length;
            }

            float closestDistance = float.PositiveInfinity;
            bool found = false;
            for (int index = 0; index < count; index++)
            {
                Collider collider = candidates[index].collider;
                if (collider == null || IgnoreTrigger(collider) || IsPartOfSource(collider.transform) || Admits(collider, displacement / distance))
                {
                    continue;
                }

                if (candidates[index].distance < closestDistance)
                {
                    closestDistance = candidates[index].distance;
                    closest = candidates[index];
                    found = true;
                }
            }

            return found;
        }

        // A retroreflector sends one finite, unguided pulse back down the incoming line.
        // Keep the original damage snapshot. The shooter can now be struck too.
        private bool TryReturn(Collider surface, Vector3 contact)
        {
            if (Returning || !surface.TryGetComponent<ReturnSurface>(out var mirror) ||
                !mirror.Settings.Valid || mirror.Signal == null) return false;
            Returning = true;
            reflector = surface;
            bounce = mirror.Settings;
            measuringEntry = false;
            elapsed = 0f;
            direction = -direction;
            origin = contact + direction * (collisionRadius + .01f);
            transform.SetPositionAndRotation(origin, Quaternion.LookRotation(direction, Vector3.up));
            shell ??= GetComponentsInChildren<MeshRenderer>(true);
            foreach (var mesh in shell) mesh.enabled = false;
            trace?.Clear();
            pulseTrace?.Clear();
            if (interceptor != null)
            {
                interceptor.enabled = false;
                plume.enabled = false;
                plume.Clear();
            }
            returnLine ??= Presentation.ShotTrace.Stroke(transform, "Return charge");
            returnLine.useWorldSpace = true;
            returnLine.sharedMaterial = mirror.Signal;
            returnLine.positionCount = 2;
            returnLine.enabled = true;
            DrawReturn(0);
            return true;
        }

        private void DrawReturn(float charge)
        {
            returnLine.startWidth = .16f;
            returnLine.endWidth = .018f;
            returnLine.SetPosition(0, transform.position);
            returnLine.SetPosition(1, transform.position + direction * (departed ? -.68f : .16f + .64f * charge));
        }

        private void TickReturn()
        {
            elapsed += Time.fixedDeltaTime;
            if (beam != null && elapsed >= request.Lifetime) beam.enabled = false;
            if (elapsed < bounce.warning) { DrawReturn(elapsed / bounce.warning); return; }
            if (!departed)
            {
                departed = true;
                if (beam != null) beam.enabled = false;
                if (ResolveInitialContact()) { ReturnToPool(); return; }
            }
            float distance = Mathf.Min(bounce.range, (elapsed - bounce.warning) * bounce.speed);
            var position = origin + distance * direction;
            if (TryFindClosestHit(position - transform.position, out var hit))
            {
                ApplyHit(hit.collider, hit.point);
                ReturnToPool();
                return;
            }
            transform.position = position;
            DrawReturn(1);
            if (distance >= bounce.range) ReturnToPool();
        }

        private static bool Admits(Collider surface, Vector3 velocity) =>
            surface.TryGetComponent<BoundaryOpening>(out var opening) && opening.Admits(velocity);

        /// <summary>Rejects the firing entity and all children without relying on layers alone.</summary>
        private bool IsPartOfSource(Transform candidate)
        {
            if (Returning) return reflector != null && reflector.transform == candidate;
            if (request.Source == null || candidate == null)
            {
                return false;
            }

            Transform sourceTransform = request.Source.transform;
            return candidate == sourceTransform || candidate.IsChildOf(sourceTransform);
        }

        /// <summary>Builds the shared packet and lets the receiver own all mitigation rules.</summary>
        private void ApplyHit(Collider target, Vector3 point)
        {
            if (!Returning && request.Pulse.Active && owningPool != null)
                owningPool.Spark(point, direction, request.Pulse);
            else if (owningPool != null && request.Faction == CombatFaction.Player && request.Weapon.Tracer != null)
                owningPool.Impact(point, request.Weapon.Tracer, request.Weapon.Pattern == ShotPattern.Seeker);
            if (measuringEntry && owningPool.RecordEntry(point, true)) measuringEntry = false;
            if (target.isTrigger && target.TryGetComponent<ProjectileInstance>(out var missile) &&
                missile.Destructible && missile.request.Faction != request.Faction)
            {
                missile.Recall();
                return;
            }
            Health health = target.GetComponentInParent<Health>();
            if (health == null)
            {
                AppLog.Development(LogSubsystem, $"Projectile blocked by '{target.name}'.", this);
                return;
            }

            DamagePacket packet = new DamagePacket(
                request.Payload,
                Returning ? (reflector != null ? reflector.gameObject : gameObject) : request.Source,
                Returning ? CombatFaction.Environment : request.Faction,
                point,
                direction,
                request.Weapon.DamageType);
            DamageResult result = health.ApplyDamage(packet);
            AppLog.Development(
                LogSubsystem,
                $"Projectile hit '{health.name}': accepted={result.Accepted}, immune={result.Immune}, " +
                $"healthDamage={result.HealthDamage:F2}.",
                health);
        }

        /// <summary>Returns through the owner so the weapon never knows pooling details.</summary>
        internal void Recall()
        {
            if (activeShot)
            {
                ReturnToPool();
            }
        }

        private void ReturnToPool()
        {
            if (owningPool != null)
            {
                owningPool.Release(this);
            }
            else
            {
                activeShot = false;
                Destroy(gameObject);
            }
        }

        /// <summary>Shows the swept collision radius for tuning in the Scene view.</summary>
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            if (activeShot && Wave)
            {
                var old = Gizmos.matrix;
                Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
                Gizmos.DrawWireCube(Vector3.zero, 2 * WaveHalf);
                Gizmos.matrix = old;
            }
            else Gizmos.DrawWireSphere(transform.position, collisionRadius);
        }
    }
}

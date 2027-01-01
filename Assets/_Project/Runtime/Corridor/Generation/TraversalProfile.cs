using Stat = SphereCorridor.Corridor.Generation.ElementParameter;
using System;
using SphereCorridor.Combat;
using SphereCorridor.Corridor.Grid;
using SphereCorridor.Movement;
using SphereCorridor.Enemies;
using UnityEngine;
using static SphereCorridor.Corridor.Generation.SegmentLayoutProfile;

namespace SphereCorridor.Corridor.Generation
{
    [CreateAssetMenu(fileName = "Traversal", menuName = "Sphere Corridor/Generation/Traversal")]
    public sealed class TraversalProfile : ScriptableObject
    {
        [SerializeField] private PlayerMovementDefinition movement;
        [SerializeField] private WeaponDefinition weapon;
        [SerializeField, Min(1)] private int version = 1;
        [SerializeField, Min(.001f)] private float physicsStep = .02f;
        [SerializeField, Min(.75f)] private float reactionSeconds = .75f;
        [SerializeField, Min(0f)] private float ringExtent = .73f;
        [SerializeField, Min(0f)] private float margin = .1f;
        [SerializeField, Min(0f)] private float muzzleOffset = .691f;
        [SerializeField, Min(0f)] private float sentryMuzzleOffset = .59f;
        [SerializeField, Min(0f)] private float boltRadius = .15f;
        [Tooltip("Estimated clear approach in metres. Verify in the gameplay camera.")]
        [SerializeField, Min(1f)] private float visibleDistance = 13f;
        [SerializeField, Min(.05f)] private float minimumJumpWindow = .15f;

        internal bool Matches(PlayerMovementDefinition motor, WeaponDefinition starter) =>
            motor == movement && starter == weapon;

        internal WeaponDefinition Starter => weapon;
        public int Version => version;
        public float PhysicsStep => physicsStep;
        public float ReactionSeconds => reactionSeconds;
        public float VisibleDistance => visibleDistance;
        public float Extent => Math.Max(movement.SphereRadius, ringExtent) + margin;
        public float WarningDistance => movement.MaximumSpeed * reactionSeconds;
        public float StopDistance => WarningDistance + Extent + movement.MaximumSpeed *
            (physicsStep + movement.MaximumSpeed / (2f * movement.BrakeDeceleration));
        public float Cruise => movement.CruiseSpeed;

        // Trigger is measured from the centre of the paired walls. Include one tick of sampling latency.
        public bool CanStopBefore(ClosingWallSettings trap) =>
            trap != null && trap.IsValid && trap.Fits(Lanes) &&
            trap.TriggerDistance <= visibleDistance &&
            trap.TriggerDistance >= StopDistance + ClosingWallSettings.HalfLength(CellSize) +
                movement.MaximumSpeed * physicsStep &&
            trap.WarningSeconds >= reactionSeconds + physicsStep;

        internal int RecoveryColumns(FloorTileDefinition tile, ElementStats stats = null)
        {
            float v = movement.MaximumSpeed;
            float brake = movement.BrakeDeceleration;
            // Do not assume the player could brake or steer normally during the affected cell.
            float stop = v * (physicsStep + v / (2f * brake));
            if (tile.Effect == FloorEffect.Launcher)
                stop += v * (2f * (stats?[Stat.LaunchSpeed] ?? tile.LaunchSpeed) / -movement.Gravity + physicsStep);
            if (tile.Effect == FloorEffect.Brake)
                stop += v * (stats?[Stat.SpeedFactor] ?? tile.SpeedFactor) * (stats?[Stat.Duration] ?? tile.Seconds);
            if (tile.Effect == FloorEffect.Slippery)
            {
                float residual = Math.Max(0, v * v - 2 * brake * (stats?[Stat.Grip] ?? tile.Grip) * CellSize);
                stop = Math.Max(stop, residual / (2 * brake) + v * physicsStep);
                float settle = movement.MaximumLateralSpeed / movement.LateralAcceleration;
                stop = Math.Max(stop, v * (settle + physicsStep));
            }
            if (tile.Effect == FloorEffect.Propulsion)
            {
                float boosted = Math.Min(v, Cruise + (stats?[Stat.SpeedGain] ?? tile.SpeedGain));
                stop = Math.Max(stop, (boosted * boosted - Cruise * Cruise) /
                    (2 * movement.ReturnToCruiseAcceleration));
            }
            return (int)Math.Ceiling((stop + Extent + WarningDistance) / CellSize);
        }

        // A complete rest-to-rest move, including two fixed ticks for changes of input.
        public int ShiftColumns
        {
            get
            {
                float v = movement.MaximumLateralSpeed;
                float a = movement.LateralAcceleration;
                double seconds = CellSize < v * v / a ? 2 * Math.Sqrt(CellSize / a) : CellSize / v + v / a;
                return (int)Math.Ceiling((seconds + 2 * physicsStep) * Cruise / CellSize);
            }
        }

        // Held jump. Gravity is applied on the launch tick. Round the flight DOWN to a whole tick.
        public float FlightSeconds => (float)Math.Floor(2d * movement.JumpLaunchSpeed /
            (-movement.Gravity * (double)physicsStep) - 1d) * physicsStep;
        public float JumpWindow => Math.Max(0f, FlightSeconds - (CellSize + 2 * Extent) / Cruise);
        // Conservative time above a raised lip with a fully held jump at cruise.
        internal bool CanReachLip(float height)
        {
            double gravity = -movement.Gravity;
            double speed = movement.JumpLaunchSpeed - gravity * physicsStep * .5;
            double discriminant = speed * speed - 2 * gravity * height;
            if (discriminant <= 0) return false;
            double above = 2 * Math.Sqrt(discriminant) / gravity - 2 * physicsStep;
            return above - 2 * Extent / Cruise >= minimumJumpWindow && CanJump;
        }

        public bool CanJump => JumpWindow >= minimumJumpWindow &&
            reactionSeconds * Cruise + Extent + Cruise * JumpWindow <= visibleDistance;

        // Straight head-on reference case. The sentry aims at the player's old position.
        // Count lateral displacement only after the reaction time and one input tick.
        public bool CanDodge(SentryDefinition drone, WeaponDefinition gun = null, ElementStats stats = null)
        {
            if (drone == null || !drone.IsValid) return false;
            if (gun == null) gun = drone.Weapon;
            float warning = stats?[Stat.Warning] ?? drone.WarningFor(gun);
            if (!drone.Accepts(gun) || !(gun.Trajectory is StraightProjectileTrajectoryDefinition))
                return false;
            if (drone.RamAttack)
            {
                float window = (stats?[Stat.RamWarning] ?? drone.RamWarning) - reactionSeconds - 2f * physicsStep;
                float gain = Math.Min(window, movement.MaximumLateralSpeed / movement.LateralAcceleration);
                if (window <= 0f || movement.LateralAcceleration * gain * (window - .5f * gain) < Extent + .94f)
                    return false;
            }
            float clearance = Extent + boltRadius;
            float distance = Math.Min(visibleDistance, stats?[Stat.Detection] ?? drone.DetectionRange);
            // The hunter may close on the player before its weapon acquires a fixed aim.
            if (drone.Style == Enemies.PatrolStyle.Hunt)
            {
                float delay = (stats?[Stat.HuntAlert] ?? drone.HuntAlert) + 2f * physicsStep;
                distance -= delay * (Cruise + (stats?[Stat.HuntSpeed] ?? drone.HuntSpeed));
                if (distance - Cruise * warning <= (stats?[Stat.MinimumShotDistance] ?? drone.MinimumShotDistance))
                    return false;
            }
            float muzzle = drone.FixedMount ? drone.BarrelLength : sentryMuzzleOffset;
            // A lateral escape from one straight bolt is insufficient for a fan or a guided missile.
            if (gun.Pattern == ShotPattern.Radial)
            {
                float jumpTime = warning - reactionSeconds - 2f * physicsStep;
                float rise = movement.JumpLaunchSpeed * jumpTime +
                    .5f * movement.Gravity * jumpTime * (jumpTime + physicsStep);
                if (!CanJump || jumpTime <= 0f || rise < clearance ||
                    distance - Cruise * (drone.BlinkWarning + warning + 2f * physicsStep) < clearance) return false;
            }
            if (gun.Pattern == ShotPattern.Seeker)
            {
                float shotSpeed = stats?[Stat.ShotSpeed] ?? gun.ProjectileSpeed;
                float interceptTime = Math.Max(0f, reactionSeconds + weapon.FireInterval + 2f * physicsStep - warning);
                if (distance - muzzle - Cruise * warning - clearance <
                    (Cruise + shotSpeed) * interceptTime || weapon.ProjectileSpeed * weapon.ProjectileLifetime < distance)
                    return false;
            }
            float remaining = distance - muzzle - Cruise * warning - clearance;
            if (drone.FixedMount)
            {
                // Hold the same lateral escape through the last shot, including FixedUpdate rounding.
                float spacing = (float)Math.Ceiling((stats != null && stats.Has(Stat.BurstSpacing) ? stats[Stat.BurstSpacing] : gun.BurstShotInterval) / physicsStep) * physicsStep;
                float last = warning + 2f * physicsStep + ((stats != null && stats.Has(Stat.BurstSize) ? stats.Integer(Stat.BurstSize) : gun.VolleySize) - 1) * spacing;
                if (distance - Cruise * last <= Math.Max(stats?[Stat.MinimumShotDistance] ?? drone.MinimumShotDistance, muzzle + clearance))
                    return false;
            }
            float time = warning + (gun.IsBeam ? 0f : remaining / ((stats?[Stat.ShotSpeed] ?? gun.ProjectileSpeed) + Cruise))
                - reactionSeconds - physicsStep;
            if (remaining <= 0 || time <= 0 || warning < reactionSeconds) return false;
            float acceleration = movement.LateralAcceleration;
            float ramp = Math.Min(time, movement.MaximumLateralSpeed / acceleration);
            return acceleration * ramp * (time - .5f * ramp) >= clearance;
        }

        // Only a straight, centred burst against a stationary obstacle is a valid proof.
        public int RequiredShots(SegmentPlaceableDefinition target, ElementStats stats = null)
        {
            if (target == null || target.Sentry != null || target.Retracts || target.HealthDefinition == null ||
                target.LocalScale.z * .5f <= Math.Abs(target.LocalOffset.z) ||
                target.LocalScale.y * .5f <= Math.Abs(target.LocalOffset.y - movement.SphereRadius)) return 0;
            var health = target.HealthDefinition;
            if (!health.IsValid(out _) || health.Faction == CombatFaction.Player ||
                target.PrefabOverride != null || target.FallbackShape != GridPrimitiveShape.Cube) return 0;
            float damage = weapon.NominalDamage * health.GetDamageMultiplier(weapon.DamageType);
            if (!(damage > 0) || health.InvulnerabilitySeconds > 0) return 0;
            return (int)Math.Ceiling((stats?[Stat.Integrity] ?? health.MaximumHealth) / damage);
        }

        public bool CanShoot(int shots, float face)
        {
            if (shots < 1 || face <= muzzleOffset || face > visibleDistance ||
                weapon.ProjectileSpeed <= Cruise) return false;
            double last = reactionSeconds + physicsStep + (shots - 1d) * (weapon.FireInterval + physicsStep);
            double travel = (face - muzzleOffset - last * Cruise) / weapon.ProjectileSpeed;
            return travel >= 0 && face - muzzleOffset <= weapon.ProjectileSpeed * weapon.ProjectileLifetime &&
                Cruise * (last + travel + physicsStep) + Extent < face;
        }

        internal void WriteSettings(System.IO.BinaryWriter w)
        {
            w.Write(physicsStep); w.Write(reactionSeconds); w.Write(ringExtent); w.Write(margin);
            w.Write(muzzleOffset); w.Write(sentryMuzzleOffset); w.Write(boltRadius);
            w.Write(visibleDistance); w.Write(minimumJumpWindow);
            w.Write(movement.SphereRadius); w.Write(movement.CruiseSpeed); w.Write(movement.MaximumSpeed);
            w.Write(movement.BrakeDeceleration); w.Write(movement.MaximumLateralSpeed);
            w.Write(movement.LateralAcceleration); w.Write(movement.JumpLaunchSpeed); w.Write(movement.Gravity);
            LevelFingerprint.Weapon(w, weapon);
        }

        internal void Validate()
        {
            if (movement == null || weapon == null) throw new InvalidOperationException("Missing movement or weapon.");
            if (!movement.IsValid(out string reason) || !weapon.IsValid(out reason))
                throw new InvalidOperationException(reason);
            if (weapon.IsBeam || !(weapon.Trajectory is StraightProjectileTrajectoryDefinition) || weapon.FireMode != WeaponFireMode.Automatic)
                throw new InvalidOperationException("Traversal requires the straight automatic starter weapon.");
            if (!(version > 0 && physicsStep >= .001f && physicsStep <= .1f && reactionSeconds >= .75f &&
                minimumJumpWindow >= .05f && ringExtent >= 0 && margin >= 0 && Extent < CellSize / 2 &&
                sentryMuzzleOffset >= 0 && boltRadius >= 0 && muzzleOffset >= 0 && muzzleOffset <= Extent &&
                Cruise > 0 && movement.BrakeDeceleration > 0 &&
                ShiftColumns > 0 && visibleDistance >= StopDistance &&
                visibleDistance >= Cruise * reactionSeconds + ShiftColumns * CellSize + Extent &&
                visibleDistance <= Columns * CellSize))
                throw new InvalidOperationException("Check ring clearance, timing and sight distance for braking.");
        }
    }
}

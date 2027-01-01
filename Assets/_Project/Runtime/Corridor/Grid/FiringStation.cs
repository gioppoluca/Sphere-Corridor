using SphereCorridor.Combat;
using SphereCorridor.Corridor.Generation;
using SphereCorridor.Enemies;
using SphereCorridor.Movement;
using UnityEngine;

namespace SphereCorridor.Corridor.Grid
{
    /// <summary>A socket on one guarded window. The player's motor remains the only body driver.</summary>
    public sealed class FiringStation : MonoBehaviour
    {
        private BoundaryOpening gate;
        private ExteriorDrone drone;
        private StationProfile profile;
        private Transform carriage;
        private LineRenderer shutter;
        private PlayerMovementMotor owner;
        private Health hull;
        private float transition;
        private float releaseX;
        private float nextShot;
        public StationCycle Cycle { get; private set; }
        public int Shots { get; private set; }
        public int Side => gate.Side;
        public bool Available => Cycle.State == StationState.Ready && !drone.Destroyed &&
            drone.Phase != StrafePhase.Departed;
        public Vector3 Axis => transform.forward * Side;
        public Vector3 Muzzle => carriage.position + Vector3.up * .6f + Axis * .26f;
        public bool InRange(Vector3 point, bool grounded)
        {
            var local = transform.InverseTransformPoint(point);
            return Available && StationCycle.InSocket(local.x, -Side * local.z, grounded);
        }

        internal void Configure(BoundaryOpening opening, ExteriorDrone target, StationProfile tuning, StationKind kind)
        {
            gate = opening;
            drone = target;
            profile = tuning;
            Cycle = new StationCycle(kind, profile);
            var rail = Instantiate(tuning.Base(kind), transform, false).transform;
            rail.localPosition = Vector3.forward * (-Side * .32f);
            carriage = Instantiate(tuning.Emitter, transform, false).transform;
            carriage.localRotation = Quaternion.Euler(0, Side > 0 ? 180 : 0, 0) * carriage.localRotation;
            carriage.localPosition = new Vector3(Cycle.Offset, 0, -Side * .32f);
            var shield = new GameObject("Port shutter");
            shield.transform.SetParent(transform, false);
            shutter = shield.AddComponent<LineRenderer>();
            shutter.useWorldSpace = false;
            shutter.enabled = false;
            shutter.sharedMaterial = profile.Weapon.BeamMaterial;
            shutter.positionCount = 2;
            shutter.startWidth = shutter.endWidth = .32f;
            shutter.SetPosition(0, new Vector3(-.84f, .52f, 0));
            shutter.SetPosition(1, new Vector3(.84f, .52f, 0));
        }

        internal void Bind(Health player)
        {
            if (hull == player) return;
            Detach();
            hull = player;
            owner = player != null ? player.GetComponent<PlayerMovementMotor>() : null;
            if (isActiveAndEnabled && owner != null) owner.Register(this);
        }

        private void OnEnable()
        {
            if (owner != null) owner.Register(this);
        }

        private void OnDisable() => Detach();

        private void Detach()
        {
            if (owner != null) owner.Unregister(this);
            Interrupt();
        }

        internal void Interrupt()
        {
            if (Cycle == null || !Cycle.Attached) return;
            Cycle.Close();
            if (gate != null) gate.SetPort(false, false);
            if (shutter != null) shutter.enabled = false;
        }

        // All coordinates are relative to the window. Travel and time advance together.
        internal bool Drive(Vector3 position, bool grounded, bool interact, bool fire, float dt,
            out Vector3 velocity, out float turn)
        {
            velocity = default;
            turn = 0f;
            if (!Cycle.Attached)
            {
                if (!interact || !InRange(position, grounded) || hull.HasSpawnProtection || !Cycle.Attach())
                    return false;
                interact = false;
                transition = 0f;
            }
            var p = transform.InverseTransformPoint(position);
            var goal = new Vector3(Cycle.Offset, .6f, -Side * 1.18f);
            bool releasing = Cycle.State == StationState.Releasing;
            transition += dt;
            bool failed = Cycle.State == StationState.Aligning && transition > .65f;
            Cycle.Step(dt, (goal - p).sqrMagnitude <= .0025f, fire, interact || failed,
                drone.Destroyed, drone.Phase == StrafePhase.Departed);
            if (Cycle.State == StationState.Releasing)
            {
                if (!releasing)
                {
                    transition = 0f;
                    releaseX = p.x;
                    hull.ProtectExit(profile.Grace);
                }
                goal.x = releaseX;
                goal.z = -Side * 1.65f;
                if (transition >= .28f || (transition >= .14f && (p - goal).sqrMagnitude <= .0025f))
                {
                    Interrupt();
                    return false;
                }
                turn = 1f - Mathf.Clamp01(transition / .14f);
            }
            else
            {
                goal.x = Cycle.Offset;
                turn = Cycle.State == StationState.Aligning ? Mathf.Clamp01(transition / .16f) : 1f;
            }
            carriage.localPosition = new Vector3(Cycle.Offset, 0, -Side * .32f);
            gate.SetPort(!Cycle.CanShoot, Cycle.CanShoot);
            shutter.enabled = !Cycle.CanShoot;
            Vector3 step = Vector3.MoveTowards(p, goal, 11f * dt) - p;
            velocity = transform.TransformDirection(step) / dt;
            return true;
        }

        // The beam resolves synchronously in the existing player pool. Unlock only this port.
        internal bool Shoot(IProjectileFactory pool, GameObject source, CombatFaction faction, bool module)
        {
            if (hull == null || hull.IsDead || Time.time < nextShot || drone.Destroyed || drone.Phase == StrafePhase.Departed) return false;
            Vector3 origin = Muzzle;
            if (module)
            {
                if (!Available || drone.Phase != StrafePhase.Firing) return false;
                Vector3 p = transform.InverseTransformPoint(source.transform.position);
                if (Mathf.Abs(p.x) > .6f || Mathf.Abs(p.y - .6f) > .22f ||
                    Mathf.Abs(p.x - transform.InverseTransformPoint(drone.Muzzle).x) > .24f) return false;
                origin = source.transform.position + Axis * .65f;
                gate.SetPort(false, true);
            }
            else if (!Cycle.CanShoot) return false;
            try
            {
                if (!pool.TrySpawn(new ProjectileSpawnRequest(origin, Axis, source, faction, profile.Weapon)))
                    return false;
                Shots++;
                nextShot = Time.time + profile.Weapon.FireInterval;
                return true;
            }
            finally
            {
                if (module) gate.SetPort(false, false);
            }
        }
    }
}

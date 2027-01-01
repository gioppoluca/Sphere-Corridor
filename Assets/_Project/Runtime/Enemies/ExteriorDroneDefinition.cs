using System;
using SphereCorridor.Combat;
using SphereCorridor.Corridor.Generation;
using UnityEngine;
using static SphereCorridor.Corridor.Generation.ElementParameter;

namespace SphereCorridor.Enemies
{
    [CreateAssetMenu(menuName = "Sphere Corridor/Combat/Exterior drone")]
    public sealed class ExteriorDroneDefinition : ScriptableObject
    {
        [SerializeField] private GameObject model;
        [SerializeField] private HealthDefinition health;
        [SerializeField] private Material warningMaterial;
        [SerializeField, Range(0, 100)] private int farPercent = 70;
        [SerializeField, Min(1)] private float detection = 13f;
        [SerializeField, Min(.1f)] private float speed = 3.5f;
        [SerializeField, Range(0f, .4f)] private float slope = .15f;

        [SerializeField] private StationProfile stations;
        public StationProfile Stations => stations;

        public const float MuzzleDistance = .94f;
        public const float Nose = .765f;
        [Header("Continuous flyby")]
        [SerializeField] private GameObject flybyModel;
        [SerializeField, Min(1)] private int flybyFrom = 16;
        [SerializeField, Range(0, 100)] private int flybyPercent = 45;
        public GameObject FlybyModel => flybyModel;
        public int FlybyFrom => flybyFrom;
        public int FlybyPercent => flybyPercent;
        public bool SelectFlyby(int level, int roll) => level >= flybyFrom && roll < flybyPercent;
        public GameObject Model => model;
        public Material Signal => warningMaterial;
        public HealthDefinition Health => health;
        public int FarPercent => farPercent;
        public float DetectionRange => detection;
        public float Speed => speed;
        public float Slope => slope;

        public bool IsValid => flybyFrom >= 1 && flybyPercent >= 0 && flybyPercent <= 100 &&
            (flybyPercent == 0 || flybyModel != null) && stations != null && stations.IsValid && model != null && warningMaterial != null && health != null &&
            health.IsValid(out _) && health.Faction == CombatFaction.Enemy && farPercent >= 0 &&
            farPercent <= 100 && slope >= 0 && slope <= .4f && speed > 0 && detection > 0;

        public static bool Accepts(WeaponDefinition gun) => gun != null && gun.IsValid(out _) &&
            !gun.IsBeam && gun.FireMode == WeaponFireMode.Burst &&
            gun.Trajectory is StraightProjectileTrajectoryDefinition;

        // A straight shot must clear both lips of the frame with its full radius.
        // Worst case includes the oblique projection and one tick of scheduling jitter.
        public bool Fits(ElementStats s, float radius, float height, float thickness, float step)
        {
            double projection = Math.Sqrt(1 + slope * slope);
            double width = SegmentLayoutProfile.CellSize - .24 - 2 * radius * projection - thickness * slope;
            double spacing = s[BurstSpacing];
            double sweep = s[PatrolSpeed] * (s.Integer(BurstSize) - 1) * spacing;
            return radius > 0 && MuzzleDistance > thickness + .04 + radius &&
                height > .72 + radius && step > 0 && spacing >= step &&
                2 * (spacing + step) * s[PatrolSpeed] <= width && sweep >= 2 && sweep <= 4 &&
                s[ShotSpeed] * (s[ShotLifetime] - step) >
                    (SegmentLayoutProfile.Lanes * SegmentLayoutProfile.CellSize + MuzzleDistance) * projection;
        }
    }

    /// <summary>One continuous traversal in local metres. Entry starts the clock once.</summary>
    public sealed class FlybyPass
    {
        private readonly double speed, spacing, start, length;
        private double elapsed;
        private int emitted;
        public float Offset => (float)(start - speed * elapsed);
        public StrafePhase Phase { get; private set; }

        public FlybyPass(float window, float segmentLength, float metresPerSecond, float secondsPerShot)
        {
            if (!(window > 0 && segmentLength > window && metresPerSecond > 0 && secondsPerShot > 0))
                throw new ArgumentOutOfRangeException(nameof(window));
            start = segmentLength - window;
            length = segmentLength;
            speed = metresPerSecond;
            spacing = secondsPerShot;
        }

        // Estimate the crossing once, without tracking the player or altering speed in flight.
        public static float PlanSpeed(float window, float length, float cruise, float shotSpeed, float patrolSpeed, float halfWidth)
        {
            float travel = (length - window) / Math.Max(.1f, window / cruise - (halfWidth + ExteriorDroneDefinition.MuzzleDistance) / shotSpeed);
            return Math.Min(patrolSpeed * 1.8f, travel);
        }

        public bool Step(float delta, bool entered)
        {
            if (Phase == StrafePhase.Waiting)
            {
                if (!entered) return false;
                Phase = StrafePhase.Firing;
            }
            else elapsed += delta;
            if (speed * elapsed + .000001 >= length) Phase = StrafePhase.Departed;
            if (Phase != StrafePhase.Firing || elapsed + .000001 < emitted * spacing) return false;
            emitted++;
            return true;
        }
    }

    public enum StrafePhase { Waiting, Warning, Firing, Pause, Departed }

    /// <summary>One outbound and one return pass. Interval is measured between burst starts.</summary>
    public sealed class StrafeCycle
    {
        private readonly double warning, spacing, interval, speed;
        private readonly int count;
        private double time;
        private int emitted;
        public StrafePhase Phase { get; private set; }
        public float Offset { get; private set; }
        public float WarningLeft { get; private set; }
        public int Pass { get; private set; }

        public StrafeCycle(ElementStats stats, float approachWarning = 0f)
        {
            // Extra lead on the first approach only. The return pass retains its interval.
            time = -approachWarning;
            warning = stats[Warning];
            spacing = stats[BurstSpacing];
            count = stats.Integer(BurstSize);
            interval = stats[FireInterval];
            speed = stats[PatrolSpeed];
            Offset = (float)(-speed * spacing * (count - 1) * .5);
        }

        public bool Step(float delta, bool trigger)
        {
            if (Phase == StrafePhase.Departed || (Phase == StrafePhase.Waiting && !trigger)) return false;
            if (Phase == StrafePhase.Waiting) Pass = 1;
            else time += delta;
            if (time >= interval && Pass == 1)
            {
                Pass++;
                time -= interval;
                emitted = 0;
            }
            double elapsed = time - warning;
            double duration = (count - 1) * spacing;
            Offset = (float)((Pass == 1 ? speed : -speed) *
                (Math.Min(duration, Math.Max(0, elapsed)) - duration * .5));
            WarningLeft = (float)Math.Max(0, -elapsed);
            if (elapsed < 0) { Phase = StrafePhase.Warning; return false; }
            if (emitted == count)
            {
                Phase = Pass == 1 ? StrafePhase.Pause : StrafePhase.Departed;
                return false;
            }
            Phase = StrafePhase.Firing;
            if (elapsed + .000001 < emitted * spacing) return false;
            emitted++;
            return true;
        }
    }
}

using System;
using UnityEngine;

namespace SphereCorridor.Combat
{
    public enum ShotPattern { Direct, Web, Seeker, Radial, Wave }

    [CreateAssetMenu(menuName = "Sphere Corridor/Combat/Weapon Table")]
    public sealed class WeaponTable : ScriptableObject
    {
        [SerializeField] private WeaponRow[] rows = Array.Empty<WeaponRow>();

        public WeaponRow Find(string id)
        {
            WeaponRow match = null;
            foreach (var row in rows)
            {
                if (row == null || row.StableId != id) continue;
                if (match != null) return null;
                match = row;
            }
            return match;
        }

        public bool IsValid(out string issue)
        {
            issue = "Empty weapon table.";
            if (rows == null || rows.Length == 0) return false;
            foreach (var row in rows)
            {
                issue = "Empty or duplicate ID " + row?.StableId;
                if (row == null || Find(row.StableId) == null) return false;
                if (!row.IsValid(out var reason))
                {
                    issue = row.StableId + " - " + reason;
                    return false;
                }
            }
            issue = string.Empty;
            return true;
        }

        public void Initialize(params WeaponRow[] values) => rows = (WeaponRow[])values.Clone();
    }

    [Serializable]
    public sealed class WeaponRow
    {
        [Header("Identity and payload")]
        [SerializeField] private string stableId = "player_plasma_pulse";
        [SerializeField] private DamageTypeDefinition damageType;
        [SerializeField, Min(0.01f)] private float damage = 1f;

        [SerializeField] private DamageExtras extras;
        public DamageExtras Extras => extras;

        [Header("Cadence")]
        [SerializeField] private WeaponFireMode fireMode = WeaponFireMode.Automatic;
        [SerializeField, Min(0.01f)] private float fireInterval = 0.25f;
        [SerializeField, Min(1)] private int burstShotCount = 3;
        [SerializeField, Min(0.01f)] private float burstShotInterval = 0.08f;

        [Header("Projectile")]
        [SerializeField] private ProjectileInstance projectilePrefab;
        [SerializeField] private ProjectileTrajectoryDefinition trajectory;
        [SerializeField, Min(0.01f)] private float projectileSpeed = 24f;
        [SerializeField, Min(0.01f)] private float projectileLifetime = 2f;

        [Header("Emission and enemy risk")]
        [SerializeField, Min(0)] private int riskBonus;
        [SerializeField] private bool instantBeam;
        [SerializeField, Min(0f)] private float beamRange;
        [SerializeField, Min(0f)] private float minimumWarning;
        [SerializeField] private Material beamMaterial;

        [SerializeField] private ShotPattern pattern;
        [SerializeField, Min(0f)] private float turnRate;
        [SerializeField, Min(0f)] private float trackingTime;
        [SerializeField, Min(0f)] private float slowTime;
        [SerializeField, Min(0f)] private float lockTime;
        [SerializeField, Min(0)] private int rays;
        [SerializeField, Min(0)] private float waveWidth;
        [SerializeField, Min(0)] private float acquisitionRange;
        [SerializeField, Range(0, 85)] private float acquisitionAngle;
        [SerializeField] private Material tracer;
        public float WaveWidth => waveWidth;
        public float AcquisitionRange => acquisitionRange;
        public float AcquisitionAngle => acquisitionAngle;
        public Material Tracer => tracer;
        public ShotPattern Pattern => pattern;
        public float TurnRate => turnRate;
        public float TrackingTime => trackingTime;
        public float SlowTime => slowTime;
        public float LockTime => lockTime;
        public int Rays => pattern == ShotPattern.Radial ? rays : 1;

        public int RiskBonus => riskBonus;
        public bool IsBeam => instantBeam;
        public float BeamRange => beamRange;
        public float MinimumWarning => minimumWarning;
        public Material BeamMaterial => beamMaterial;
        public int VolleySize => fireMode == WeaponFireMode.Burst ? burstShotCount : 1;
        public string StableId => stableId;
        public DamageTypeDefinition DamageType => damageType;
        public float Damage => damage;
        public float NominalDamage => DamageModifiers.Calculate(damage, extras.Bonus, extras.Percent);
        public WeaponFireMode FireMode => fireMode;
        public float FireInterval => fireInterval;
        public int BurstShotCount => burstShotCount;
        public float BurstShotInterval => burstShotInterval;
        public ProjectileInstance ProjectilePrefab => projectilePrefab;
        public ProjectileTrajectoryDefinition Trajectory => trajectory;
        public float ProjectileSpeed => projectileSpeed;
        public float ProjectileLifetime => projectileLifetime;


        public WeaponRow() { }

        public WeaponRow(DamageTypeDefinition type, ProjectileInstance prefab, ProjectileTrajectoryDefinition path)
        {
            damageType = type;
            projectilePrefab = prefab;
            trajectory = path;
        }

        /// <summary>Validates all relationships required to produce a shot.</summary>
        public bool IsValid(out string reason)
        {
            if (string.IsNullOrWhiteSpace(stableId) || damageType == null ||
                projectilePrefab == null || trajectory == null)
            {
                reason = "Weapon identity, damage type, projectile prefab, and trajectory are required.";
                return false;
            }

            if (!Enum.IsDefined(typeof(ShotPattern), pattern) ||
                (pattern == ShotPattern.Wave && (instantBeam || !Positive(waveWidth) || waveWidth > 4f ||
                    waveWidth < 2 * projectilePrefab.CollisionRadius)) ||
                (pattern == ShotPattern.Radial && (!instantBeam || rays < 3 || rays > 24 || fireMode != WeaponFireMode.Single)) ||
                (pattern == ShotPattern.Seeker && (instantBeam || !Positive(turnRate) || turnRate > 120 ||
                    !Positive(trackingTime) || trackingTime > projectileLifetime)) ||
                (pattern == ShotPattern.Web && (instantBeam || !Positive(slowTime) || slowTime > 3 ||
                    !Positive(lockTime) || lockTime > 1.5f)))
            {
                reason = "Invalid shot pattern, tracking, radial count or restraint duration.";
                return false;
            }
            if (riskBonus < 0 || !(minimumWarning >= 0 && minimumWarning < float.PositiveInfinity) ||
                (instantBeam && (beamMaterial == null || !(beamRange > 0f && beamRange < float.PositiveInfinity) ||
                 !(trajectory is StraightProjectileTrajectoryDefinition))))
            {
                reason = "Invalid risk, warning or beam parameters.";
                return false;
            }

            if (!Enum.IsDefined(typeof(WeaponFireMode), fireMode) ||
                !Positive(damage) || !Positive(NominalDamage) || !Positive(fireInterval) || !Positive(projectileSpeed) || !Positive(projectileLifetime))
            {
                reason = "Damage and timing values must be positive.";
                return false;
            }

            if (fireMode == WeaponFireMode.Burst && (burstShotCount < 1 || !Positive(burstShotInterval)))
            {
                reason = "Burst mode requires a positive shot count and interval.";
                return false;
            }

            reason = string.Empty;
            return true;
        }

        private static bool Positive(float value) => value > 0f && value < float.PositiveInfinity;
    }
}

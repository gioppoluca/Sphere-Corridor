using UnityEngine;

namespace SphereCorridor.Combat
{
    /// <summary>Stable reference for scenes and prefabs. Only the table owns combat tuning.</summary>
    [CreateAssetMenu(fileName = "Weapon", menuName = "Sphere Corridor/Combat/Weapon Definition")]
    public sealed class WeaponDefinition : ScriptableObject
    {
        [SerializeField] private WeaponTable table;
        [SerializeField] private string stableId;
        public string StableId => stableId;
        private WeaponRow Row => table == null ? null : table.Find(stableId);
        public DamageExtras Extras => Row.Extras;
        public float WaveWidth => Row.WaveWidth;
        public float AcquisitionRange => Row.AcquisitionRange;
        public float AcquisitionAngle => Row.AcquisitionAngle;
        public Material Tracer => Row.Tracer;
        public ShotPattern Pattern => Row.Pattern;
        public float TurnRate => Row.TurnRate;
        public float TrackingTime => Row.TrackingTime;
        public float SlowTime => Row.SlowTime;
        public float LockTime => Row.LockTime;
        public int Rays => Row.Rays;
        public int RiskBonus => Row.RiskBonus;
        public bool IsBeam => Row.IsBeam;
        public float BeamRange => Row.BeamRange;
        public float MinimumWarning => Row.MinimumWarning;
        public Material BeamMaterial => Row.BeamMaterial;
        public int VolleySize => Row.VolleySize;
        public DamageTypeDefinition DamageType => Row.DamageType;
        public float Damage => Row.Damage;
        public float NominalDamage => Row.NominalDamage;
        public WeaponFireMode FireMode => Row.FireMode;
        public float FireInterval => Row.FireInterval;
        public int BurstShotCount => Row.BurstShotCount;
        public float BurstShotInterval => Row.BurstShotInterval;
        public ProjectileInstance ProjectilePrefab => Row.ProjectilePrefab;
        public ProjectileTrajectoryDefinition Trajectory => Row.Trajectory;
        public float ProjectileSpeed => Row.ProjectileSpeed;
        public float ProjectileLifetime => Row.ProjectileLifetime;

        public void Bind(WeaponTable source, string id)
        {
            table = source;
            stableId = id;
        }

        public bool IsValid(out string reason)
        {
            var row = Row;
            reason = "Missing or duplicate weapon row " + stableId;
            return row != null && row.IsValid(out reason);
        }
    }
}

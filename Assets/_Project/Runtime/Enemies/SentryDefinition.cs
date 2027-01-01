using SphereCorridor.Combat;
using UnityEngine;

namespace SphereCorridor.Enemies
{
    public enum SquadRole { Armed, Scout, Coordinator, Support }
    public enum PatrolStyle { Sweep, Intercept, Crawler, Blink, Hunt }

    [CreateAssetMenu(fileName = "SentryPatrol", menuName = "Sphere Corridor/Combat/Sentry")]
    public sealed class SentryDefinition : ScriptableObject
    {
        [SerializeField] private SquadRole role;
        [SaintsField.FieldShowIf(nameof(role), SquadRole.Armed, order = -1)]
        [SerializeField] private WeaponDefinition weapon;
        [SaintsField.FieldShowIf(nameof(role), SquadRole.Support, order = -1)]
        [SerializeField, Range(1, 5)] private int repairCharges = 2;
        [SaintsField.FieldShowIf(nameof(role), SquadRole.Support, order = -1)]
        [SerializeField, Range(.5f, 4f)] private float repairSeconds = 1.15f;
        public SquadRole Role => role;
        public bool Specialist => role != SquadRole.Armed;
        public int RepairCharges => repairCharges;
        public float RepairSeconds => repairSeconds;
        [SerializeField] private DamageTypeDefinition impactType;
        [SerializeField] private Material warningMaterial;
        [SerializeField, Min(0f)] private float contactDamage = 1f;
        [SerializeField] private DamageExtras contactExtras;
        [SerializeField, Min(1f)] private float detectionRange = 14f;
        [SaintsField.FieldShowIf(nameof(fixedMount), false, order = -1)]
        [SerializeField, Min(0f)] private float patrolRadius = 0.55f;
        [SaintsField.FieldShowIf(nameof(fixedMount), false, order = -1)]
        [SerializeField, Min(0f)] private float patrolSpeed = 0.85f;
        [SerializeField, Min(1f)] private float minimumShotDistance = 2f;

        [SerializeField] private PatrolStyle style;
        [SerializeField] private Unity.Behavior.BehaviorGraph huntGraph;
        public Unity.Behavior.BehaviorGraph HuntGraph => huntGraph;
        [SaintsField.FieldShowIf(nameof(style), PatrolStyle.Hunt, order = -1)]
        [Tooltip("Clearance reserved at generation and on recovery, not a leash.")]
        [SerializeField, Range(0.5f, 4f)] private float huntReach = 4f;
        public float HuntReach => huntReach;
        [SaintsField.FieldShowIf(nameof(style), PatrolStyle.Hunt, order = -1)]
        [SerializeField, Range(1f, 7f)] private float huntSpeed = 4.2f;
        public float HuntSpeed => huntSpeed;
        [SaintsField.FieldShowIf(nameof(style), PatrolStyle.Hunt, order = -1)]
        [SerializeField, Range(0.15f, 0.45f)] private float huntAlert = 0.24f;
        public float HuntAlert => huntAlert;
        [SaintsField.FieldShowIf(nameof(style), PatrolStyle.Hunt, order = -1)]
        [SerializeField, Range(0.15f, 2f)] private float huntMemory = 0.65f;
        public float HuntMemory => huntMemory;
        [SaintsField.FieldShowIf(nameof(style), PatrolStyle.Hunt, order = -1)]
        [SerializeField, Range(7.1f, 11f)] private float tailSpeed = 9f;
        [SaintsField.FieldShowIf(nameof(style), PatrolStyle.Hunt, order = -1)]
        [SerializeField] private bool ramAttack;
        [SaintsField.FieldShowIf(nameof(ramAttack), true, order = -1)]
        [SerializeField, Range(1.3f, 2f)] private float ramWarning = 1.35f;
        [SaintsField.FieldShowIf(nameof(ramAttack), true, order = -1)]
        [SerializeField, Range(12f, 22f)] private float ramSpeed = 18f;
        [SaintsField.FieldShowIf(nameof(ramAttack), true, order = -1)]
        [SerializeField, Range(1, 8)] private int ramAttempts = 2;
        [SaintsField.FieldShowIf(nameof(ramAttack), true, order = -1)]
        [SerializeField, Range(.3f, 3f)] private float ramRecovery = .55f;
        public int RamAttempts => ramAttempts;
        public float RamRecovery => ramRecovery;
        public bool RamAttack => ramAttack;
        public float RamWarning => ramWarning;
        public float RamSpeed => ramSpeed;
        public static bool ValidRam(float warning, float speed, int attempts, float recovery) =>
            attempts >= 1 && attempts <= 8 && recovery >= .3f && recovery <= 3f &&
            warning >= 1.3f && warning <= 2f && speed >= 12f && speed <= 22f;
        public float TailSpeed => tailSpeed;
        public static bool ValidHunt(float huntReach, float huntSpeed, float huntAlert,
            float huntMemory, float tailSpeed) =>
            huntReach >= 0.5f && huntReach <= 4f &&
            huntSpeed >= 1f && huntSpeed <= 7f &&
            huntAlert >= 0.15f && huntAlert <= 0.45f &&
            huntMemory >= 0.15f && huntMemory <= 2f &&
            tailSpeed > 7f && tailSpeed <= 11f;

        public PatrolStyle Style => style;
        [SaintsField.FieldShowIf(nameof(style), PatrolStyle.Blink, order = -1)]
        [SerializeField, Range(.25f, 1f)] private float blinkWarning = .32f;
        public float BlinkWarning => blinkWarning;
        [SerializeField] private bool fixedMount;
        [SaintsField.FieldShowIf(nameof(fixedMount), true, order = -1)]
        [SerializeField, Min(0f)] private float barrelLength = .85f;

        public bool FixedMount => fixedMount;
        public float BarrelLength => barrelLength;
        public int VolleySize => Specialist ? 0 : weapon.VolleySize;

        public float WarningFor(WeaponDefinition gun) => gun.MinimumWarning;

        public bool Accepts(WeaponDefinition gun)
        {
            if (Specialist || gun == null || !gun.IsValid(out _) || gun.MinimumWarning < .75f || gun.FireInterval < WarningFor(gun) ||
                (gun.IsBeam && (gun.BeamRange < detectionRange || gun.FireMode != WeaponFireMode.Single))) return false;
            if ((gun.Pattern == ShotPattern.Radial) != (style == PatrolStyle.Blink)) return false;
            if (!fixedMount) return gun.FireMode == WeaponFireMode.Single;
            return barrelLength > 0f &&
                barrelLength < minimumShotDistance && (gun.FireMode == WeaponFireMode.Single ||
                (gun.FireMode == WeaponFireMode.Burst && gun.BurstShotCount >= 2 &&
                 gun.BurstShotCount <= 5 && gun.BurstShotInterval >= .06f));
        }

        public WeaponDefinition Weapon => weapon;
        public DamageTypeDefinition ImpactType => impactType;
        public Material WarningMaterial => warningMaterial;
        public DamageExtras ContactExtras => contactExtras;
        public float ContactDamage => contactDamage;
        public float DetectionRange => detectionRange;
        public float TelegraphSeconds => Specialist ? 0f : weapon.MinimumWarning;
        public float PatrolRadius => fixedMount ? 0f : patrolRadius;
        public float PatrolSpeed => fixedMount ? 0f : patrolSpeed;
        public float MinimumShotDistance => minimumShotDistance;

        public bool IsValid => Specialist
            ? System.Enum.IsDefined(typeof(SquadRole), role) && !fixedMount && style == PatrolStyle.Sweep &&
              !ramAttack && weapon == null && huntGraph != null && warningMaterial != null && impactType != null &&
              contactDamage >= 0f && detectionRange > 0f && PatrolSpeed >= 0f && PatrolRadius >= 0f &&
              (role != SquadRole.Support || (repairCharges >= 1 && repairCharges <= 5 && repairSeconds >= .5f && repairSeconds <= 4f))
            : System.Enum.IsDefined(typeof(PatrolStyle), style) &&
            (!fixedMount || style == PatrolStyle.Sweep) &&
            (!ramAttack || (style == PatrolStyle.Hunt && ValidRam(ramWarning, ramSpeed, ramAttempts, ramRecovery))) &&
            (style != PatrolStyle.Hunt || (huntGraph != null && ValidHunt(huntReach, huntSpeed, huntAlert, huntMemory, tailSpeed))) &&
            (style != PatrolStyle.Blink || (PatrolRadius > 0f && blinkWarning >= .25f && blinkWarning <= 1f)) && weapon != null && weapon.IsValid(out _) && impactType != null &&
            warningMaterial != null && contactDamage >= 0f &&
            minimumShotDistance >= 1f && detectionRange > minimumShotDistance &&
            PatrolRadius >= 0f && PatrolSpeed >= 0f && Accepts(weapon);
    }
}

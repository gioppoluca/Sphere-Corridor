using SphereCorridor.Combat;
using UnityEngine;

namespace SphereCorridor.Corridor.Grid
{
    public enum FloorEffect { None = 0, Electric = 1, Slippery = 2, Propulsion = 3, Fragile = 4, Disruptor = 5, Alarm = 6, Brake = 7, Launcher = 8, Phase = 9 }

    /// <summary>
    /// Immutable floor vocabulary entry. Visual form and behavior are data, allowing
    /// future ice, damage, boost, conveyor, or healing tiles to share one grid system.
    /// </summary>
    [CreateAssetMenu(fileName = "FloorTile", menuName = "Sphere Corridor/Grid/Floor Tile")]
    public sealed class FloorTileDefinition : ScriptableObject
    {
        [Header("Identity and traversal")]
#if UNITY_EDITOR
        [SaintsField.ValidateInput(nameof(ValidationMessage), order = -1)]
#endif
        [SerializeField] private string stableId = "standard_floor";
        [SerializeField] private FloorTraversalKind traversalKind = FloorTraversalKind.Walkable;

        [Header("Geometry and appearance")]
        [SerializeField] private GameObject prefabOverride;
        [SerializeField] private GridPrimitiveShape fallbackShape = GridPrimitiveShape.Cube;
        [SerializeField] private Material material;
        [SerializeField, Min(0.01f)] private float thickness = 1f;
        [SerializeField] private float surfaceElevation;
        [SerializeField, Tooltip("Merge adjacent identical cells into one static object.")]
        private bool mergeAdjacentCells = true;

        [Header("Modular deck")]
        [Tooltip("Visual-only 2 x 2 m model, top at Y=0, bottom at Y=-1. Leave empty for the geometric floor.")]
        [SerializeField] private GameObject surfaceModel;
        [Tooltip("Optional visual on the last walkable cell before a gap in this lane.")]
        [SerializeField] private GameObject gapApproachModel;

        [Tooltip("Optional visual trim at each walkable edge of a gap.")]
        [SerializeField] private GameObject gapLiner;

        [Header("Contact effect")]
        [SerializeField] private FloorEffect effect;
        [SaintsField.FieldShowIf(nameof(IsSpecial), true, order = -1)]
        [SerializeField] private Material marking;
        [SaintsField.FieldShowIf(nameof(effect), FloorEffect.Electric, order = -1)]
        [SerializeField] private DamageTypeDefinition damageType;
        [SaintsField.FieldShowIf(nameof(effect), FloorEffect.Electric, order = -1)]
        [SerializeField, Min(0)] private float damage;
        [SaintsField.FieldShowIf(nameof(effect), FloorEffect.Slippery, order = -1)]
        [SerializeField, Range(.05f, 1f)] private float grip = 1f;
        [SaintsField.FieldShowIf(nameof(effect), FloorEffect.Propulsion, order = -1)]
        [SerializeField, Min(0)] private float speedGain;
        [SaintsField.FieldShowIf(nameof(Timed), true, order = -1)]
        [SerializeField, Min(0)] private float seconds;
        [SaintsField.FieldShowIf(nameof(effect), FloorEffect.Phase, order = -1)]
        [SerializeField, Range(6f, 24f)] private float activationDistance = 13f;
        [SaintsField.FieldShowIf(nameof(effect), FloorEffect.Phase, order = -1)]
        [SerializeField, Range(.8f, 8f)] private float gapSeconds = 1.2f;
        [SaintsField.FieldShowIf(nameof(effect), FloorEffect.Phase, order = -1)]
        [SerializeField, Range(.8f, 8f)] private float supportSeconds = 1.2f;
        public float ActivationDistance => activationDistance;
        public float GapSeconds => gapSeconds;
        public float SupportSeconds => supportSeconds;
        [SaintsField.FieldShowIf(nameof(effect), FloorEffect.Alarm, order = -1)]
        [SerializeField, Min(0)] private float soundRadius;

        [SerializeField] private AudioClip cue;
        [SerializeField, Range(0f, 1f)] private float cueVolume = .26f;

        [SaintsField.FieldShowIf(nameof(effect), FloorEffect.Brake, order = -1)]
        [SerializeField, Range(.1f, .9f)] private float speedFactor = .4f;
        [SaintsField.FieldShowIf(nameof(effect), FloorEffect.Launcher, order = -1)]
        [SerializeField, Range(4f, 16f)] private float launchSpeed = 11f;
        public float SpeedFactor => speedFactor;
        public float LaunchSpeed => launchSpeed;
        private bool Timed => effect == FloorEffect.Phase || effect == FloorEffect.Brake || effect == FloorEffect.Fragile || effect == FloorEffect.Disruptor || effect == FloorEffect.Alarm;
        public AudioClip Cue => cue;
        public float CueVolume => cueVolume;
        public FloorEffect Effect => effect;
        public bool IsSpecial => effect != FloorEffect.None;
        public bool IsSafeSupport => IsWalkable && !IsSpecial;
        public Material Marking => marking;
        public DamageTypeDefinition DamageType => damageType;
        public float Damage => damage;
        public float Grip => grip;
        public float SpeedGain => speedGain;
        public float Seconds => seconds;
        public float SoundRadius => soundRadius;
        public string Symbol => effect switch
        {
            FloorEffect.Electric => "E", FloorEffect.Slippery => "G", FloorEffect.Propulsion => ">>",
            FloorEffect.Fragile => "F", FloorEffect.Disruptor => "D", FloorEffect.Alarm => "A",
            FloorEffect.Phase => "Ø", FloorEffect.Brake => "B", FloorEffect.Launcher => "^", _ => "V"
        };

        // Visual material choices do not affect replay identity.
        internal void WriteEffect(System.IO.BinaryWriter writer)
        {
            if (!IsSpecial) return;
            writer.Write((int)effect);
            writer.Write(damageType == null ? "" : damageType.StableId);
            writer.Write(damage); writer.Write(grip); writer.Write(speedGain);
            if (effect == FloorEffect.Brake) writer.Write(speedFactor);
            if (effect == FloorEffect.Launcher) writer.Write(launchSpeed);
            writer.Write(seconds); writer.Write(soundRadius);
            if (effect == FloorEffect.Phase)
            {
                writer.Write(activationDistance);
                writer.Write(gapSeconds);
                writer.Write(supportSeconds);
            }
        }

        public GameObject GapLiner => gapLiner;
        public GameObject SurfaceModel => surfaceModel;
        public GameObject GapApproachModel => gapApproachModel;
        public string StableId => stableId;
        public FloorTraversalKind TraversalKind => traversalKind;
        public GameObject PrefabOverride => prefabOverride;
        public GridPrimitiveShape FallbackShape => fallbackShape;
        public Material Material => material;
        public float Thickness => thickness;
        public float SurfaceElevation => surfaceElevation;
        public bool MergeAdjacentCells => !IsSpecial && mergeAdjacentCells;
        public bool IsWalkable => traversalKind != FloorTraversalKind.Gap;

        /// <summary>Configures the first geometric floor type generated by M2.1.</summary>
        public void Configure(
            string id,
            FloorTraversalKind kind,
            GameObject prefab,
            GridPrimitiveShape shape,
            Material renderMaterial,
            float tileThickness,
            float elevation,
            bool mergeRuns = true)
        {
            stableId = id;
            traversalKind = kind;
            prefabOverride = prefab;
            fallbackShape = shape;
            material = renderMaterial;
            thickness = Mathf.Max(0.01f, tileThickness);
            surfaceElevation = elevation;
            mergeAdjacentCells = mergeRuns;
        }

        /// <summary>Rejects floor types which cannot produce deterministic geometry.</summary>
        public bool IsValid(out string reason)
        {
            if (string.IsNullOrWhiteSpace(stableId))
            {
                reason = "Floor tile stable ID is empty.";
                return false;
            }

            if (IsSpecial)
            {
                bool valid = effect switch
                {
                    FloorEffect.Electric => damageType != null && !string.IsNullOrWhiteSpace(damageType.StableId) && damage > 0 && damage <= 100,
                    FloorEffect.Slippery => grip >= .05f && grip < 1f,
                    FloorEffect.Propulsion => speedGain > 0 && speedGain <= 20,
                    FloorEffect.Brake => speedFactor >= .1f && speedFactor <= .9f && seconds > 0 && seconds <= 3,
                    FloorEffect.Launcher => launchSpeed >= 4f && launchSpeed <= 16f,
                    FloorEffect.Phase => seconds >= .8f && seconds <= 8f && activationDistance >= 6f &&
                        activationDistance <= 24f && gapSeconds >= .8f && gapSeconds <= 8f &&
                        supportSeconds >= .8f && supportSeconds <= 8f,
                    FloorEffect.Fragile => seconds > 0 && seconds <= 30,
                    FloorEffect.Disruptor => seconds > 0 && seconds <= 30,
                    FloorEffect.Alarm => seconds > 0 && seconds <= 30 && soundRadius > 0 && soundRadius <= 80,
                    _ => false
                };
                if (!valid || traversalKind != FloorTraversalKind.Hazard || surfaceModel == null ||
                    surfaceElevation != 0f || marking == null || mergeAdjacentCells)
                {
                    reason = $"Invalid effect, model, marking or individual support on '{stableId}'.";
                    return false;
                }
            }

            if (surfaceModel != null && (prefabOverride != null || !IsWalkable ||
                surfaceModel.GetComponentInChildren<Collider>(true) != null ||
                surfaceModel.GetComponentInChildren<Rigidbody>(true) != null ||
                (gapApproachModel != null && (gapApproachModel.GetComponentInChildren<Collider>(true) != null ||
                 gapApproachModel.GetComponentInChildren<Rigidbody>(true) != null))))
            {
                reason = $"Floor '{stableId}' requires a walkable tile with visual-only models and no prefab override.";
                return false;
            }

            if (gapLiner != null && (IsWalkable || gapLiner.GetComponentInChildren<Collider>(true) != null ||
                gapLiner.GetComponentInChildren<Rigidbody>(true) != null))
            {
                reason = $"'{stableId}' requires a gap with visual-only trim.";
                return false;
            }

            if (thickness <= 0f)
            {
                reason = $"Floor tile '{stableId}' thickness must be positive.";
                return false;
            }

            reason = string.Empty;
            return true;
        }

#if UNITY_EDITOR
        private string ValidationMessage => IsValid(out string reason) ? string.Empty : reason;
#endif
    }
}

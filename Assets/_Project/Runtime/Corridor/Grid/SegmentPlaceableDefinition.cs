using SphereCorridor.Combat;
using SphereCorridor.Enemies;
using UnityEngine;

namespace SphereCorridor.Corridor.Grid
{
    /// <summary>
    /// Describes a content-grid object independently from its cell position. Footprint,
    /// health, visuals, and difficulty cost can be recombined without new code.
    /// </summary>
    [CreateAssetMenu(fileName = "Placeable", menuName = "Sphere Corridor/Grid/Placeable")]
    public sealed class SegmentPlaceableDefinition : ScriptableObject
    {
        [SaintsField.FieldShowIf(nameof(mechanism), Mechanism.Reflector, order = -1)]
        [SerializeField] private ReturnSettings returnShot;
        public ReturnSettings ReturnShot => returnShot;

        [Header("Identity and rendering")]
#if UNITY_EDITOR
        [SaintsField.ValidateInput(nameof(ValidationMessage), order = -1)]
#endif
        [SerializeField] private string stableId = "obstacle";
        [SerializeField] private GameObject prefabOverride;
        [SerializeField] private GridPrimitiveShape fallbackShape = GridPrimitiveShape.Cube;
        [SerializeField] private Material material;
        [SerializeField] private Vector3 localScale = Vector3.one;
        [SerializeField] private Vector3 localOffset;

        [Header("Footprint and traversal")]
        [SerializeField, Min(1)] private int footprintLengthCells = 1;
        [SerializeField, Min(1)] private int footprintWidthCells = 1;
        [SerializeField] private bool blocksNavigation = true;
        [SerializeField, Min(0f)] private float difficultyCost = 1f;

        [SerializeField, Min(0)] private int minimumTier;
        [SerializeField] private SegmentChallengeVector pressure;

        [Header("Optional sentry")]
        [SerializeField] private SentryDefinition sentry;

        public SentryDefinition Sentry => sentry;
        public int MinimumTier => minimumTier;
        public SegmentChallengeVector Pressure => pressure;

        [Header("Optional health")]
        [SerializeField] private HealthDefinition healthDefinition;

        [Header("Visual model in metres")]
        [SerializeField] private GameObject visualModel;

        [Header("Break on player impact")]
        [SerializeField] private DamageTypeDefinition impactDamageType;
        [SaintsField.FieldShowIf(nameof(BreaksOnImpact), true, order = -1)]
        [SerializeField, Min(0.01f)] private float impactCost = 1f;
        [SaintsField.FieldShowIf(nameof(BreaksOnImpact), true, order = -1)]
        [SerializeField] private DamageExtras impactExtras;
        private bool BreaksOnImpact => impactDamageType != null;
        public DamageExtras ImpactExtras => impactExtras;

        [Header("Mechanical hazards")]
        [SerializeField] private Mechanism mechanism;
        [SaintsField.FieldShowIf(nameof(TriggeredCycle), true, order = -1)]
        [Tooltip("Distance from the sphere to the centre of the mechanism when its first warning starts, in metres.")]
        [SerializeField, Range(6f, 24f)] private float activationDistance = 13f;
        public float ActivationDistance => activationDistance;
        public bool TriggeredCycle => IsDevice && mechanism != Mechanism.Reflector && mechanism != Mechanism.SwitchFence;
        [SaintsField.FieldShowIf(nameof(IsDevice), true, order = -1)]
        [SerializeField] private Material hazardSignal;
        [SaintsField.FieldShowIf(nameof(HasHazardType), true, order = -1)]
        [SerializeField] private DamageTypeDefinition hazardType;
        [SaintsField.FieldShowIf(nameof(DealsContactDamage), true, order = -1)]
        [SerializeField, Min(0)] private float hazardDamage;
        [SaintsField.FieldShowIf(nameof(DealsContactDamage), true, order = -1)]
        [SerializeField] private DamageExtras hazardExtras;

        public Mechanism Device => mechanism;
        public bool IsDevice => mechanism != Mechanism.None;
        public bool IsField => MechanismCycle.IsFence(mechanism);
        public Material HazardSignal => hazardSignal;
        public DamageTypeDefinition HazardType => hazardType;
        public float HazardDamage => hazardDamage;
        public DamageExtras HazardExtras => hazardExtras;
        private bool HasHazardType => IsDevice && mechanism != Mechanism.Reflector && mechanism != Mechanism.Smoke;
        private bool DealsContactDamage => HasHazardType && mechanism != Mechanism.Roller && mechanism != Mechanism.HingedPlate;
        private bool Cyclic => retracts || TriggeredCycle;

        [Header("Timing")]
        [SerializeField] private bool retracts;
        [SaintsField.FieldShowIf(nameof(retracts), true, order = -1)]
        [SerializeField] private GameObject gateSill;
        [SaintsField.FieldShowIf(nameof(retracts), true, order = -1)]
        [SerializeField] private GameObject gateSignal;
        [SaintsField.FieldShowIf(nameof(Cyclic), true, order = -1)]
        [SerializeField, Min(0.1f)] private float closedSeconds = 2.2f;
        [SaintsField.FieldShowIf(nameof(retracts), true, order = -1)]
        [SerializeField, Min(0.1f)] private float travelSeconds = 0.55f;
        [SaintsField.FieldShowIf(nameof(Cyclic), true, order = -1)]
        [SerializeField, Min(0.1f)] private float openSeconds = 2.6f;
        [SaintsField.FieldShowIf(nameof(Cyclic), true, order = -1)]
        [SerializeField, Min(0.1f)] private float warningSeconds = 1.2f;

        public GameObject VisualModel => visualModel;
        public DamageTypeDefinition ImpactDamageType => impactDamageType;
        public float ImpactCost => impactCost;
        public bool Retracts => retracts;
        public GameObject GateSill => gateSill;
        public GameObject GateSignal => gateSignal;
        public float ClosedSeconds => closedSeconds;
        public float TravelSeconds => travelSeconds;
        public float OpenSeconds => openSeconds;
        public float WarningSeconds => warningSeconds;
        public string StableId => stableId;
        public GameObject PrefabOverride => prefabOverride;
        public GridPrimitiveShape FallbackShape => fallbackShape;
        public Material Material => material;
        public Vector3 LocalScale => localScale;
        public Vector3 LocalOffset => localOffset;
        public int FootprintLengthCells => footprintLengthCells;
        public int FootprintWidthCells => footprintWidthCells;
        public bool BlocksNavigation => blocksNavigation;
        public float DifficultyCost => difficultyCost;
        public HealthDefinition HealthDefinition => healthDefinition;

        /// <summary>Assigns one fully parameterized geometric object vocabulary entry.</summary>
        public void Configure(
            string id,
            GameObject prefab,
            GridPrimitiveShape shape,
            Material renderMaterial,
            Vector3 scale,
            Vector3 offset,
            int footprintLength,
            int footprintWidth,
            bool blocks,
            float cost,
            HealthDefinition health)
        {
            stableId = id;
            prefabOverride = prefab;
            fallbackShape = shape;
            material = renderMaterial;
            localScale = scale;
            localOffset = offset;
            footprintLengthCells = Mathf.Max(1, footprintLength);
            footprintWidthCells = Mathf.Max(1, footprintWidth);
            blocksNavigation = blocks;
            difficultyCost = Mathf.Max(0f, cost);
            minimumTier = 0;
            pressure = default;
            sentry = null;
            healthDefinition = health;
            visualModel = gateSill = gateSignal = null;
            retracts = false;
            impactDamageType = null;
        }

        /// <summary>Rejects content which cannot be placed or identified reliably.</summary>
        public bool IsValid(out string reason)
        {
            if (string.IsNullOrWhiteSpace(stableId))
            {
                reason = "Placeable stable ID is empty.";
                return false;
            }

            if (IsDevice && ((mechanism == Mechanism.Reflector && !returnShot.Valid) || !System.Enum.IsDefined(typeof(Mechanism), mechanism) ||
                (TriggeredCycle && !(activationDistance >= 6f && activationDistance <= 24f)) ||
                footprintLengthCells != MechanismCycle.Columns(mechanism) ||
                footprintWidthCells != MechanismCycle.Lanes(mechanism) || blocksNavigation == IsField ||
                material == null || hazardSignal == null || visualModel == null || sentry != null || healthDefinition != null ||
                retracts || impactDamageType != null || prefabOverride != null ||
                !(warningSeconds >= .8f && warningSeconds <= 10f && closedSeconds >= .5f &&
                    closedSeconds <= 15f && openSeconds >= 1f && openSeconds <= 20f) ||
                (mechanism != Mechanism.Reflector && mechanism != Mechanism.Smoke &&
                    (hazardType == null || !(hazardDamage > 0 && hazardDamage <= 100)))))
            {
                reason = $"Invalid mechanism, timing, damage or swept area on '{stableId}'.";
                return false;
            }

            if (footprintLengthCells < 1 || footprintWidthCells < 1 ||
                localScale.x <= 0f || localScale.y <= 0f || localScale.z <= 0f)
            {
                reason = $"Placeable '{stableId}' has an invalid footprint or scale.";
                return false;
            }

            if (minimumTier < 0 || difficultyCost < 0f || float.IsNaN(difficultyCost) || float.IsInfinity(difficultyCost))
            {
                reason = $"'{stableId}' needs a nonnegative minimum tier and a finite nonnegative cost.";
                return false;
            }

            if (sentry != null && (!sentry.IsValid || healthDefinition == null ||
                healthDefinition.Faction != CombatFaction.Enemy || !healthDefinition.IsValid(out _) ||
                prefabOverride != null || fallbackShape != GridPrimitiveShape.Cube ||
                retracts || impactDamageType != null || difficultyCost <= 0f || pressure.Combat <= 0f))
            {
                reason = $"'{stableId}' needs valid sentry settings, enemy health, a box and positive combat risk.";
                return false;
            }

            if (visualModel != null && (prefabOverride != null || HasPhysics(visualModel) ||
                (fallbackShape != GridPrimitiveShape.Cube && fallbackShape != GridPrimitiveShape.Capsule)))
            {
                reason = $"'{stableId}' requires a visual-only model and a box or capsule without a prefab override.";
                return false;
            }

            if (impactDamageType != null && (healthDefinition == null || impactCost <= 0f || retracts))
            {
                reason = $"'{stableId}' needs health and a positive impact cost on a stationary object.";
                return false;
            }

            if (retracts && (fallbackShape != GridPrimitiveShape.Cube || prefabOverride != null ||
                healthDefinition != null || HasPhysics(gateSill) || HasPhysics(gateSignal) ||
                closedSeconds <= 0f || openSeconds <= 0f || travelSeconds <= 0f || warningSeconds <= 0f))
            {
                reason = $"'{stableId}' needs a solid box, visual-only indicators and positive gate timings.";
                return false;
            }

            reason = string.Empty;
            return true;
        }

        private static bool HasPhysics(GameObject model) => model != null &&
            (model.GetComponentInChildren<Collider>(true) != null || model.GetComponentInChildren<Rigidbody>(true) != null);

#if UNITY_EDITOR
        private string ValidationMessage => IsValid(out string reason) ? string.Empty : reason;
#endif
    }
}

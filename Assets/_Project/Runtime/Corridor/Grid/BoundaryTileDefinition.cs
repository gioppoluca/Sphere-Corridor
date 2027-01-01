using SphereCorridor.Combat;
using UnityEngine;

namespace SphereCorridor.Corridor.Grid
{
    /// <summary>Defines one reusable wall/breach/door tile for a boundary strip.</summary>
    [CreateAssetMenu(fileName = "BoundaryTile", menuName = "Sphere Corridor/Grid/Boundary Tile")]
    public sealed class BoundaryTileDefinition : ScriptableObject
    {
        [SaintsField.FieldShowIf(nameof(boundaryKind), BoundaryKind.Reflector, order = -1)]
        [SerializeField] private ReturnSettings returnShot;
        public ReturnSettings ReturnShot => returnShot;

        [Header("Identity and behavior")]
#if UNITY_EDITOR
        [SaintsField.ValidateInput(nameof(ValidationMessage), order = -1)]
#endif
        [SerializeField] private string stableId = "structural_wall";
        [SerializeField] private BoundaryKind boundaryKind = BoundaryKind.Structural;

        [Header("Geometry and appearance")]
        [SerializeField] private GameObject prefabOverride;
        [SerializeField] private GridPrimitiveShape fallbackShape = GridPrimitiveShape.Cube;
        [SerializeField] private Material material;
        [SerializeField, Min(0.01f)] private float height = 0.9f;
        [SerializeField, Min(0.01f)] private float thickness = 0.5f;

        [Header("Collision rules")]
        [SerializeField] private bool blocksActors = true;
        [SerializeField] private bool blocksProjectiles = true;
        [SerializeField, Tooltip("Merge adjacent identical boundary cells into one static object.")]
        private bool mergeAdjacentCells = true;

        [Header("Opening")]
        [SerializeField] private Material openingSignal;
        [SaintsField.FieldShowIf(nameof(boundaryKind), BoundaryKind.Destructible, order = -1)]
        [SerializeField, Tooltip("Remove the vehicle guide and allow outward fire when destroyed.")]
        private bool breachOnDestruction;
        public bool ExposesEdge => boundaryKind == BoundaryKind.Breach ||
            (boundaryKind == BoundaryKind.Destructible && breachOnDestruction);
        [SaintsField.FieldShowIf(nameof(ExposesEdge), true, order = -1)]
        [SerializeField] private AudioClip breachCue;
        public AudioClip BreachCue => breachCue;
        public Material OpeningSignal => openingSignal != null ? openingSignal : material;

        [Header("Framed opening")]
        [SaintsField.FieldShowIf(nameof(boundaryKind), BoundaryKind.Destructible, order = -1)]
        [SerializeField] private HealthDefinition panelHealth;
        [SaintsField.FieldShowIf(nameof(boundaryKind), BoundaryKind.Destructible, order = -1)]
        [SerializeField] private Material panelMaterial;
        [SaintsField.FieldShowIf(nameof(boundaryKind), BoundaryKind.Destructible, order = -1)]
        [SerializeField, Min(0f), Tooltip("Forward-facing target projection into the outside lane, in metres.")]
        private float latchDepth;

        [Header("Visual models without colliders")]
        [SerializeField] private GameObject surfaceModel;
        [SerializeField] private GameObject insertModel;
        [SaintsField.FieldShowIf(nameof(UsesLatchModel), true, order = -1)]
        [SerializeField] private GameObject latchModel;

        [Header("Paired closing walls")]
        [SaintsField.FieldShowIf(nameof(boundaryKind), BoundaryKind.ClosingWall, order = -1)]
        [SerializeField] private ClosingWallSettings closingWall;

        private bool UsesLatchModel => boundaryKind == BoundaryKind.Destructible || IsClosingWall;
        public bool IsClosingWall => boundaryKind == BoundaryKind.ClosingWall;
        public ClosingWallSettings ClosingWall => closingWall;

        public GameObject SurfaceModel => surfaceModel;
        public GameObject InsertModel => insertModel;
        public GameObject LatchModel => latchModel;

        public HealthDefinition PanelHealth => panelHealth;
        public Material PanelMaterial => panelMaterial;
        public float LatchDepth => latchDepth;
        public bool IsFramed => boundaryKind == BoundaryKind.Window || boundaryKind == BoundaryKind.Destructible;

        public string StableId => stableId;
        public BoundaryKind Kind => boundaryKind;
        public GameObject PrefabOverride => prefabOverride;
        public GridPrimitiveShape FallbackShape => fallbackShape;
        public Material Material => material;
        public float Height => height;
        public float Thickness => thickness;
        public bool BlocksActors => blocksActors;
        public bool BlocksProjectiles => blocksProjectiles;
        public bool MergeAdjacentCells => mergeAdjacentCells;

        /// <summary>Configures the first indestructible corridor wall vocabulary entry.</summary>
        public void ConfigureStructural(
            string id,
            Material renderMaterial,
            float wallHeight,
            float wallThickness)
        {
            stableId = id;
            boundaryKind = BoundaryKind.Structural;
            prefabOverride = null;
            fallbackShape = GridPrimitiveShape.Cube;
            material = renderMaterial;
            height = Mathf.Max(0.01f, wallHeight);
            thickness = Mathf.Max(0.01f, wallThickness);
            blocksActors = true;
            blocksProjectiles = true;
            mergeAdjacentCells = true;
            panelHealth = null;
            panelMaterial = null;
            latchDepth = 0f;
            surfaceModel = null;
            insertModel = null;
            latchModel = null;
            closingWall = null;
            breachOnDestruction = false;
            openingSignal = null;
        }

        public void ConfigureOpening(string id, Material frame, HealthDefinition health = null,
            Material insert = null, float targetDepth = 0f)
        {
            ConfigureStructural(id, frame, 1.2f, 0.5f);
            boundaryKind = health == null ? BoundaryKind.Window : BoundaryKind.Destructible;
            blocksProjectiles = health != null;
            mergeAdjacentCells = false;
            panelHealth = health;
            panelMaterial = insert;
            latchDepth = targetDepth;
        }

        private static bool IsVisualOnly(GameObject model)
        {
            return model == null || (model.GetComponentInChildren<Collider>(true) == null &&
                model.GetComponentInChildren<Rigidbody>(true) == null);
        }

        /// <summary>Checks the geometry required by the runtime assembler.</summary>
        public bool IsValid(out string reason)
        {
            if (string.IsNullOrWhiteSpace(stableId) || height <= 0f || thickness <= 0f)
            {
                reason = "Boundary ID, height, and thickness must be valid.";
                return false;
            }

            if (!IsVisualOnly(surfaceModel) || !IsVisualOnly(insertModel) || !IsVisualOnly(latchModel) ||
                (surfaceModel != null && prefabOverride != null))
            {
                reason = $"'{stableId}' needs visual-only models without a competing prefab override.";
                return false;
            }

            if (boundaryKind == BoundaryKind.Reflector && (!returnShot.Valid || !blocksActors || !blocksProjectiles ||
                mergeAdjacentCells || material == null || insertModel == null || openingSignal == null || surfaceModel != null ||
                prefabOverride != null || panelHealth != null))
            {
                reason = "Reflective surfaces need an individual solid panel and a return signal.";
                return false;
            }

            if (boundaryKind == BoundaryKind.Breach && (blocksActors || blocksProjectiles ||
                !mergeAdjacentCells || prefabOverride != null || surfaceModel != null || panelHealth != null ||
                latchDepth != 0f || openingSignal == null))
            {
                reason = $"'{stableId}' requires an unobstructed breach and a warning material.";
                return false;
            }

            if (IsClosingWall && (closingWall == null || !closingWall.IsValid ||
                !blocksActors || !blocksProjectiles || mergeAdjacentCells || latchDepth != 0f ||
                panelHealth != null || prefabOverride != null || surfaceModel == null ||
                insertModel == null || latchModel == null || latchModel.GetComponentInChildren<MeshFilter>(true) == null))
            {
                reason = $"'{stableId}' needs a paired drive, solid walls, three visual models and valid timing.";
                return false;
            }

            if (IsFramed && (mergeAdjacentCells || !blocksActors || prefabOverride != null ||
                height < 0.5f || blocksProjectiles != (boundaryKind == BoundaryKind.Destructible)))
            {
                reason = $"'{stableId}' needs an individual guarded frame, height >= 0.5 m, and cover only for intact panels.";
                return false;
            }

            if (boundaryKind == BoundaryKind.Destructible &&
                (panelHealth == null || !panelHealth.IsValid(out _) || latchDepth < 0f))
            {
                reason = $"'{stableId}' requires valid panel health and a non-negative latch depth.";
                return false;
            }

            if (boundaryKind != BoundaryKind.Breach && !blocksActors && blocksProjectiles)
            {
                reason = $"'{stableId}' cannot use projectile-only solids in this kit.";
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

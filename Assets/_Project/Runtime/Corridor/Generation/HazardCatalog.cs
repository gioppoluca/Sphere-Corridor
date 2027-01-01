using Stat = SphereCorridor.Corridor.Generation.ElementParameter;
using System;
using System.Collections.Generic;
using SphereCorridor.Corridor.Grid;
using SphereCorridor.Combat;
using SphereCorridor.Enemies;
using SphereCorridor.Progression;
using UnityEngine;

namespace SphereCorridor.Corridor.Generation
{
    /// <summary>A ticket represents a whole encounter, including all cells occupied by its anchor.</summary>
    [Serializable]
    public sealed class HazardRule
    {
        [Tooltip("Placeable, gap, active tile or optional wall module. Never a completed segment.")]
        [SerializeField] private ScriptableObject source;
        [Tooltip("Only used for floor and wall modules. Placeables supply their own Difficulty Cost.")]
        [SaintsField.FieldShowIf(nameof(Surface), true, order = -1)]
        [SerializeField, Min(0)] private int surfaceCost = 1;
        [SerializeField, Min(1)] private int minimumLevel = 1;
        [SerializeField, Range(0, 3)] private int minimumTier;
        [SerializeField, Min(0)] private int weightAtLevelOne = 1;
        [SerializeField] private int weightPerLevel;
        [Tooltip("Zero means no upper clamp.")]
        [SerializeField, Min(0)] private int maximumWeight;
        [SerializeField, Min(1)] private int maximumPerSegment = 1;
        [Tooltip("Number of ordinary segments to skip after using this type.")]
        [SerializeField, Min(0)] private int cooldownSegments;
        [Tooltip("Used only when the source has no pressure vector.")]
        [SerializeField] private SegmentChallengeVector fallbackPressure;

        [Tooltip("Stable hazard IDs required in this segment. An existing match is reused. Only their cost may exceed the budget.")]
        [SerializeField] private string[] requiredHazards = Array.Empty<string>();
        public IReadOnlyList<string> RequiredHazards => requiredHazards ?? Array.Empty<string>();
        internal int[] Dependencies { get; private set; } = Array.Empty<int>();

        // Resolve once on the plan copies. Cycles, typos and duplicates are authoring errors.
        internal static void ResolveDependencies(HazardRule[] rules)
        {
            var indices = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < rules.Length; ++i) indices.Add(rules[i].Id, i);
            var state = new byte[rules.Length];
            void Resolve(int i)
            {
                if (state[i] == 2) return;
                var rule = rules[i];
                if (state[i] == 1) throw new InvalidOperationException($"Ciclo nelle dipendenze di {rule.Id}.");
                state[i] = 1;
                if (rule.requiredHazards != null && rule.requiredHazards.Length > 0)
                {
                    var direct = (string[])rule.requiredHazards.Clone();
                    Array.Sort(direct, StringComparer.Ordinal);
                    var dependencies = new List<int>();
                    string previous = null;
                    foreach (string id in direct)
                    {
                        if (string.IsNullOrWhiteSpace(id) || !indices.TryGetValue(id, out int child) || id == previous)
                            throw new InvalidOperationException($"{rule.Id} richiede un ID assente o duplicato '{id}'.");
                        previous = id;
                        Resolve(child);
                        foreach (var nested in rules[child].Dependencies)
                            if (!dependencies.Contains(nested)) dependencies.Add(nested);
                        if (!dependencies.Contains(child)) dependencies.Add(child);
                    }
                    rule.requiredHazards = direct;
                    rule.Dependencies = dependencies.ToArray();
                }
                if (rule.Unit != null && rule.Unit.Specialist)
                {
                    int armed = 0;
                    bool tracker = false;
                    foreach (var id in rule.RequiredHazards)
                    {
                        var ally = rules[indices[id]].Unit;
                        if (ally == null || ally.Specialist || ally.FixedMount || ally.HuntGraph == null) continue;
                        ++armed;
                        tracker |= ally.Style == PatrolStyle.Hunt;
                    }
                    if (armed == 0 || (rule.Unit.Role == SquadRole.Scout && !tracker) ||
                        (rule.Unit.Role == SquadRole.Coordinator && armed < 2))
                        throw new InvalidOperationException($"{rule.Id} · Squadra incompleta.");
                }
                state[i] = 2;
            }
            for (int i = 0; i < rules.Length; ++i) Resolve(i);
        }

        [Header("Enemy loadout and loot")]
        [SaintsField.FieldShowIf(nameof(IsWindow), true, order = -1)]
        [SerializeField] private ExteriorDroneDefinition exterior;
        private bool IsWindow => source is BoundaryTileDefinition w && w.Kind == BoundaryKind.Window;
        public ExteriorDroneDefinition Exterior => exterior;
        [SaintsField.FieldShowIf(nameof(HasVariant), true, order = -1)]
        [SerializeField] private string variantId;
        [SaintsField.FieldShowIf(nameof(IsEnemy), true, order = -1)]
        [SerializeField] private WeaponDefinition weaponOverride;
        [SaintsField.FieldShowIf(nameof(CanDrop), true, order = -1)]
        [SerializeField, Range(0, 100)] private int dropPercent;
        private bool CanDrop => IsEnemy && exterior == null;
        [SerializeField] private LevelModifier[] modifiers = Array.Empty<LevelModifier>();
        private bool IsEnemy => exterior != null || source is SegmentPlaceableDefinition item && item.Sentry != null;
        private bool HasVariant => IsEnemy && weaponOverride != null;
        private bool Surface => !(source is SegmentPlaceableDefinition);
        public ElementStats Stats { get; private set; }
        public int DropPercent => Stats != null && Stats.Has(Stat.DropPercent) ? Stats.Integer(Stat.DropPercent) : dropPercent;
        public ElementStats Preview(int level, bool pureBase = false) =>
            ElementStats.ForRule(this, level, pureBase ? null : modifiers);

        internal HazardRule Resolve(int level)
        {
            var result = (HazardRule)MemberwiseClone();
            result.Stats = Preview(level);
            return result;
        }
        public WeaponDefinition Weapon => weaponOverride != null ? weaponOverride :
            (source as SegmentPlaceableDefinition)?.Sentry?.Weapon;
        public ScriptableObject Source => source;
        public SentryDefinition Unit => (source as SegmentPlaceableDefinition)?.Sentry;
        internal bool Requires(string id)
        {
            foreach (var required in RequiredHazards) if (required == id) return true;
            return false;
        }
        public string Id => weaponOverride != null ? variantId : source switch
        {
            SegmentPlaceableDefinition item => item.StableId,
            FloorTileDefinition floor => floor.StableId,
            BoundaryTileDefinition wall => wall.StableId,
            _ => string.Empty
        };
        internal int AuthoredCost => source is SegmentPlaceableDefinition item ? (int)item.DifficultyCost : surfaceCost;
        public int BaseCost => Stats?.Integer(Stat.BaseRisk) ?? AuthoredCost;
        public int Cost => checked(BaseCost + (Weapon?.RiskBonus ?? 0));
        public int MinimumTier => source is SegmentPlaceableDefinition item
            ? Math.Max(minimumTier, item.MinimumTier) : minimumTier;
        public int MinimumLevel => minimumLevel;
        internal int AuthoredQuota => maximumPerSegment;
        internal int AuthoredCooldown => cooldownSegments;
        internal int AuthoredDrop => dropPercent;
        public int MaximumPerSegment => Stats?.Integer(Stat.Quota) ?? maximumPerSegment;
        public int CooldownSegments => Stats?.Integer(Stat.Cooldown) ?? cooldownSegments;
        internal int MinimumRisk => exterior == null && source is BoundaryTileDefinition wall && wall.IsFramed &&
            !wall.ExposesEdge && wall.LatchDepth == 0f ? 0 : 1;
        public int Length => source is SegmentPlaceableDefinition item ? item.FootprintLengthCells :
            source is BoundaryTileDefinition wall && wall.Kind == BoundaryKind.Breach ? 2 : 1;
        public int Width => source is SegmentPlaceableDefinition item ? item.FootprintWidthCells : 1;
        public SegmentChallengeVector Pressure
        {
            get
            {
                if (source is SegmentPlaceableDefinition item)
                {
                    var v = item.Pressure;
                    if (v.Movement != 0 || v.Combat != 0 || v.Speed != 0 || v.Environment != 0 || v.Resource != 0)
                        return v;
                }
                return fallbackPressure;
            }
        }

        internal void WriteWeights(System.IO.BinaryWriter w)
        {
            w.Write(requiredHazards?.Length ?? 0);
            if (requiredHazards != null) foreach (string id in requiredHazards) w.Write(id);
            LevelModifier.Write(w, modifiers);
            w.Write(AuthoredCost); w.Write(maximumPerSegment); w.Write(cooldownSegments); w.Write(dropPercent);
            w.Write(weightAtLevelOne); w.Write(weightPerLevel); w.Write(maximumWeight);
        }

        public int WeightAt(int level) => Stats?.Level == level ? Stats.Integer(Stat.Weight) :
            modifiers == null || modifiers.Length == 0 ? BaseWeight(level) : Preview(level).Integer(Stat.Weight);

        internal int BaseWeight(int level)
        {
            if (level < 1) throw new ArgumentOutOfRangeException(nameof(level));
            long value = weightAtLevelOne + (level - 1L) * weightPerLevel;
            long limit = maximumWeight == 0 ? int.MaxValue : maximumWeight;
            return (int)Math.Max(0L, Math.Min(value, limit));
        }

        internal string Error()
        {
            if (source == null) return "Missing hazard source.";
            var sentry = (source as SegmentPlaceableDefinition)?.Sentry;
            if (exterior != null)
            {
                if (!IsWindow || !exterior.IsValid || !ExteriorDroneDefinition.Accepts(weaponOverride) ||
                    string.IsNullOrWhiteSpace(variantId) || dropPercent != 0)
                    return "An exterior pass needs a protected window, ID, straight burst and no loot.";
            }
            else if (dropPercent < 0 || dropPercent > 100 || (sentry == null && (weaponOverride != null || dropPercent > 0)))
                return "Only enemies can use weapon variants and drops.";
            if (exterior == null && weaponOverride != null && (string.IsNullOrWhiteSpace(variantId) ||
                !weaponOverride.IsValid(out _) || !sentry.Accepts(weaponOverride)))
                return "An enemy variant needs its own ID and a compatible weapon.";
            switch (source)
            {
                case SegmentPlaceableDefinition item:
                    if (!item.IsValid(out string itemError)) return itemError;
                    double cost = item.DifficultyCost;
                    if (cost < 1 || cost > int.MaxValue - (Weapon?.RiskBonus ?? 0) || cost != Math.Truncate(cost))
                        return "Difficulty Cost must be a positive whole number.";
                    break;
                case FloorTileDefinition floor:
                    if (!floor.IsValid(out string floorError)) return floorError;
                    if (floor.IsSafeSupport) return "Standard floors do not consume risk.";
                    break;
                case BoundaryTileDefinition wall:
                    if (!wall.IsValid(out string wallError)) return wallError;
                    if (wall.Kind == BoundaryKind.Structural || wall.Kind == BoundaryKind.Protective)
                        return "Safety boundaries do not consume risk.";
                    break;
                default:
                    return "Expected a placeable, a floor hazard or an optional boundary module.";
            }

            if (string.IsNullOrWhiteSpace(Id) || Id.Trim() != Id || Cost < MinimumRisk ||
                minimumLevel < 1 || minimumTier < 0 || MinimumTier > 3 || weightAtLevelOne < 0 ||
                maximumWeight < 0 || maximumPerSegment < 1 || cooldownSegments < 0)
                return "Invalid ID, cost, level, tier, weight, quota or cooldown.";

            var p = Pressure;
            if (!Valid(p.Movement) || !Valid(p.Combat) || !Valid(p.Speed) ||
                !Valid(p.Environment) || !Valid(p.Resource)) return "Invalid pressure.";
            return null;
        }

        private static bool Valid(float value) => value >= 0 && !float.IsInfinity(value);
    }

    [CreateAssetMenu(fileName = "HazardCatalog", menuName = "Sphere Corridor/Generation/Hazard Catalog")]
    public sealed class HazardCatalog : ScriptableObject
    {
        [SerializeField, Min(1)] private int contentVersion = 1;
        [SerializeField] private HazardRule[] rules = Array.Empty<HazardRule>();

        [Tooltip("Keep structural draws stable across catalog revisions. Zero follows Content Version.")]
        [SerializeField, Min(0)] private int structureSeedVersion;
        internal int StructureSeedVersion => structureSeedVersion > 0 ? structureSeedVersion : contentVersion;
        [SerializeField] private BonusCatalog bonuses;
        public BonusCatalog Bonuses => bonuses;
        public int ContentVersion => contentVersion;

        public IReadOnlyList<HazardRule> Entries => rules;

        internal HazardRule[] ValidatedRules(int level)
        {
            if (contentVersion < 1 || rules == null || rules.Length == 0)
                throw new InvalidOperationException("Set a positive catalog version and add at least one hazard.");

            if (bonuses == null) throw new InvalidOperationException("Assign a bonus catalog.");
            bonuses.Validate();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < rules.Length; i++)
            {
                HazardRule rule = rules[i];
                if (rule == null) throw new InvalidOperationException($"Empty hazard at index {i}.");
                string error = rule.Error();
                if (error != null) throw new InvalidOperationException($"Hazard {i} ({rule.Id}) · {error}");
                if (!ids.Add(rule.Id)) throw new InvalidOperationException($"Duplicate hazard ID '{rule.Id}'.");
            }

            // Inspector order is presentation only. Never reorder the definition in memory.
            var result = Array.ConvertAll(rules, rule => rule.Resolve(level));
            Array.Sort(result, (a, b) => string.CompareOrdinal(a.Id, b.Id));
            HazardRule.ResolveDependencies(result);
            return result;
        }
    }
}

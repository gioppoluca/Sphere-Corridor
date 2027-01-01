using System;
using System.Collections.Generic;
using System.IO;
using SphereCorridor.Combat;
using SphereCorridor.Corridor.Generation;
using UnityEngine;

namespace SphereCorridor.Progression
{
    public enum BonusKind { Repair, Shield, Laser, Spread, Broadside }
    public enum LevelTransfer { Discard, KeepRemaining }

    [Serializable]
    public sealed class BonusRule
    {
        [SerializeField] private string id;
        [SerializeField] private string label;
        [SerializeField] private BonusKind kind;
        [SerializeField, Min(1)] private int amount;
        [SerializeField, Min(1)] private int capacity;
        [SerializeField] private LevelTransfer levelTransfer;
        [SerializeField, Min(1)] private int minimumLevel = 1;
        [SerializeField, Min(0)] private int weight;
        [SerializeField] private GameObject model;

        [SerializeField] private LevelModifier[] modifiers = Array.Empty<LevelModifier>();

        public ElementStats Resolve(int level, bool pureBase = false)
        {
            var stats = ElementStats.ForBonus(id, level, weight, amount, pureBase ? null : modifiers);
            if (kind != BonusKind.Repair && stats.Integer(ElementParameter.Amount) > capacity)
                throw new InvalidOperationException($"{Id} · L{level} · Quantità superiore alla capienza.");
            return stats;
        }

        internal void WriteModifiers(BinaryWriter writer) => LevelModifier.Write(writer, modifiers);
        public string Id => id;
        public string Label => label;
        public BonusKind Kind => kind;
        public int Amount => amount;
        public int Capacity => capacity;
        public LevelTransfer Transfer => levelTransfer;
        public int MinimumLevel => minimumLevel;
        public int Weight => weight;
        public GameObject Model => model;
    }

    /// <summary>Effective weights and amounts for one level, shared by all branches.</summary>
    public sealed class LevelBonuses
    {
        private readonly Dictionary<BonusRule, ElementStats> entries = new Dictionary<BonusRule, ElementStats>();
        private readonly int total;
        public int Level { get; }
        public BonusCatalog Catalog { get; }

        public LevelBonuses(BonusCatalog catalog, int level)
        {
            Catalog = catalog;
            Level = level;
            long sum = 0;
            foreach (var row in catalog.Entries)
            {
                var stats = row.Resolve(level);
                entries.Add(row, stats);
                if (level >= row.MinimumLevel) sum += stats.Integer(ElementParameter.Weight);
            }
            if (sum > int.MaxValue) throw new InvalidOperationException("Somma dei pesi bonus troppo alta.");
            total = (int)sum;
        }

        public int Amount(BonusRule row) => entries[row].Integer(ElementParameter.Amount);
        internal BonusRule Choose(ref GenerationRandom rng)
        {
            if (total == 0) return null;
            int ticket = rng.Next(total);
            foreach (var row in Catalog.Entries)
                if (Level >= row.MinimumLevel && (ticket -= entries[row].Integer(ElementParameter.Weight)) < 0)
                    return row;
            throw new InvalidOperationException("Invalid reward ticket.");
        }
    }

    /// <summary>One table drives generation, pickup limits and the end-of-stage projection.</summary>
    [CreateAssetMenu(fileName = "BonusCatalog", menuName = "Sphere Corridor/Progression/Bonus Catalog")]
    public sealed class BonusCatalog : ScriptableObject
    {
        [SerializeField] private BonusRule[] entries = Array.Empty<BonusRule>();
        [SerializeField] private WeaponDefinition laserWeapon;
        [SerializeField, Range(1, 70)] private int spreadDegrees = 24;
        [SerializeField, Range(0, 100)] private int growthPerLevel = 12;
        [SerializeField, Range(0, 100)] private int maximumChance = 90;

        public IReadOnlyList<BonusRule> Entries => entries;
        public WeaponDefinition LaserWeapon => laserWeapon;
        public int SpreadDegrees => spreadDegrees;
        public int AllowancePercent(int level) => (int)Math.Min(maximumChance, Math.Max(0L, level - 1L) * growthPerLevel);

        public BonusRule Find(string id)
        {
            foreach (var row in entries) if (row.Id == id) return row;
            return null;
        }

        public BonusRule Find(BonusKind kind)
        {
            foreach (var row in entries) if (row.Kind == kind) return row;
            return null;
        }

        internal void Validate()
        {
            if (entries == null || entries.Length == 0 || spreadDegrees < 1 || spreadDegrees > 70 ||
                growthPerLevel < 0 || growthPerLevel > 100 || maximumChance < 0 || maximumChance > 100)
                throw new InvalidOperationException("Invalid bonus table or chance settings.");
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var kinds = new HashSet<BonusKind>();
            long weight = 0;
            foreach (var row in entries)
            {
                if (row == null || string.IsNullOrWhiteSpace(row.Id) || row.Id.Trim() != row.Id ||
                    string.IsNullOrWhiteSpace(row.Label) || !ids.Add(row.Id) || !kinds.Add(row.Kind) ||
                    !Enum.IsDefined(typeof(BonusKind), row.Kind) || !Enum.IsDefined(typeof(LevelTransfer), row.Transfer) ||
                    row.Amount < 1 || (row.Kind != BonusKind.Repair && row.Capacity < row.Amount) ||
                    row.MinimumLevel < 1 || row.Weight < 0 ||
                    row.Model == null || row.Model.GetComponentInChildren<Collider>(true) != null ||
                    row.Model.GetComponentInChildren<Rigidbody>(true) != null)
                    throw new InvalidOperationException("Invalid or duplicate bonus row: " + row?.Id);
                weight += row.Weight;
            }
            if (weight > int.MaxValue || (kinds.Contains(BonusKind.Laser) &&
                (laserWeapon == null || !laserWeapon.IsValid(out _) || !laserWeapon.IsBeam ||
                    laserWeapon.FireMode != WeaponFireMode.Automatic)))
                throw new InvalidOperationException("Invalid bonus weights or player beam.");
        }

        internal void Write(BinaryWriter writer)
        {
            writer.Write(growthPerLevel); writer.Write(maximumChance); writer.Write(spreadDegrees);
            writer.Write(entries.Length);
            foreach (var row in entries)
            {
                row.WriteModifiers(writer);
                writer.Write(row.Id); writer.Write((int)row.Kind); writer.Write(row.Amount); writer.Write(row.Capacity);
                writer.Write((int)row.Transfer); writer.Write(row.MinimumLevel); writer.Write(row.Weight);
            }
            writer.Write(laserWeapon != null);
            if (laserWeapon != null) LevelFingerprint.Weapon(writer, laserWeapon);
        }
    }
}

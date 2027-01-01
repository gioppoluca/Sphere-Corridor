using System;
using System.Collections.Generic;
using System.IO;

namespace SphereCorridor.Progression
{
    [Serializable]
    public struct BonusBalance
    {
        public string id;
        public float remaining;

        public BonusBalance(string id, float remaining)
        {
            this.id = id;
            this.remaining = remaining;
        }
    }

    /// <summary>One mutable inventory per attempt. Only the table selects what crosses a checkpoint.</summary>
    public sealed class BonusInventory
    {
        private readonly Dictionary<BonusKind, float> amounts = new Dictionary<BonusKind, float>();
        public BonusCatalog Catalog { get; }

        public LevelBonuses Rewards { get; }
        public BonusInventory(BonusCatalog catalog, IReadOnlyList<BonusBalance> entry = null, LevelBonuses rewards = null)
        {
            Catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            Rewards = rewards ?? new LevelBonuses(catalog, 1);
            if (Rewards.Catalog != catalog) throw new ArgumentException("Foreign bonus schedule.", nameof(rewards));
            if (entry == null) return;
            foreach (var value in entry)
            {
                var rule = Catalog.Find(value.id);
                if (rule == null || rule.Transfer != LevelTransfer.KeepRemaining ||
                    !(value.remaining > 0 && value.remaining <= rule.Capacity) ||
                    rule.Kind == BonusKind.Repair ||
                    (rule.Kind != BonusKind.Shield && value.remaining != Math.Floor(value.remaining)) ||
                    amounts.ContainsKey(rule.Kind))
                    throw new InvalidDataException("Saldo bonus non valido: " + value.id);
                amounts.Add(rule.Kind, value.remaining);
            }
        }

        public float Get(BonusKind kind) => amounts.TryGetValue(kind, out float value) ? value : 0f;

        public bool Add(BonusRule rule)
        {
            if (rule == null || rule.Kind == BonusKind.Repair || Catalog.Find(rule.Kind) != rule) return false;
            float old = Get(rule.Kind);
            if (old >= rule.Capacity) return false;
            amounts[rule.Kind] = Math.Min(rule.Capacity, old + Rewards.Amount(rule));
            return true;
        }

        internal void SetShieldBalance(float remaining)
        {
            if (!(remaining >= 0f && remaining <= Catalog.Find(BonusKind.Shield).Capacity))
                throw new ArgumentOutOfRangeException(nameof(remaining));
            amounts[BonusKind.Shield] = remaining;
        }

        public void Spend(BonusKind kind, float amount)
        {
            float balance = Get(kind);
            if (!(amount >= 0f && amount <= balance) || (kind != BonusKind.Shield && amount != Math.Floor(amount))) throw new ArgumentOutOfRangeException(nameof(amount));
            amounts[kind] = balance - amount;
        }

        public BonusBalance[] ForNextLevel()
        {
            var next = new List<BonusBalance>();
            foreach (var row in Catalog.Entries)
            {
                float value = Get(row.Kind);
                if (row.Transfer == LevelTransfer.KeepRemaining && value > 0f)
                    next.Add(new BonusBalance(row.Id, value));
            }
            return next.ToArray();
        }
    }
}

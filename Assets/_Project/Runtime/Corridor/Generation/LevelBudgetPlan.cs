using System;
using System.Collections.Generic;

namespace SphereCorridor.Corridor.Generation
{
    /// <summary>Versioned, platform-independent integer draws. Does not touch UnityEngine.Random.</summary>
    internal struct GenerationRandom
    {
        private uint state;

        public GenerationRandom(uint key, int stream)
        {
            state = Mix(key ^ (uint)stream);
        }

        public static uint Key(LevelGenerationProfile profile, int level, int tier, int seed)
        {
            unchecked
            {
                uint value = 2166136261u;
                foreach (char c in profile.ProfileId) value = (value ^ c) * 16777619u;
                value = Mix(value ^ LevelBudgetPlan.GeneratorVersion);
                value = Mix(value ^ (uint)profile.ProfileVersion);
                value = Mix(value ^ (uint)profile.Hazards.StructureSeedVersion);
                value = Mix(value ^ (uint)level);
                value = Mix(value ^ (uint)tier);
                return Mix(value ^ (uint)seed);
            }
        }

        internal static int StageSeed(int seriesSeed, int index) =>
            unchecked((int)Mix(Mix((uint)seriesSeed) + 0x9e3779b9u * (uint)index));

        private static uint Mix(uint value)
        {
            unchecked
            {
                value = (value ^ (value >> 16)) * 0x7feb352du;
                value = (value ^ (value >> 15)) * 0x846ca68bu;
                return value ^ (value >> 16);
            }
        }

        public int Next(int exclusive)
        {
            if (exclusive < 1) throw new ArgumentOutOfRangeException(nameof(exclusive));
            uint range = (uint)exclusive;
            // Discard the short interval so all remaining residues have equal size.
            uint threshold = unchecked(0u - range) % range;
            uint sample;
            do
            {
                state = unchecked(state + 0x9e3779b9u);
                sample = Mix(state);
            } while (sample < threshold);
            return (int)(sample % range);
        }
    }

    /// <summary>Finite logical plan. Budgets have zero-based ordinary indices, excluding both bays and arenas.</summary>
    public sealed class LevelBudgetPlan
    {
        public const uint GeneratorVersion = 3;
        private readonly uint key;
        private readonly int segmentCap;
        private readonly RemainderPolicy remainderPolicy;
        private readonly int[] firstAllowed, lastAllowed;
        internal GenerationRandom Stream(int channel) => new GenerationRandom(key, channel);
        public CampaignStage Stage { get; }
        internal bool IsBranch => firstAllowed != null;
        public int Level { get; }
        public int Tier { get; }
        public int Seed { get; }
        public int TotalRisk { get; }
        public int CappedRisk { get; }
        public int MidBossAfter { get; }
        public bool FinalBoss { get; }
        public Progression.BonusCatalog Bonuses => Rewards.Catalog;
        public Progression.LevelBonuses Rewards { get; }
        public IReadOnlyList<int> Budgets { get; }
        public IReadOnlyList<HazardRule> Rules { get; }
        public int SegmentCount => Budgets.Count + 2 + (MidBossAfter > 0 ? 1 : 0) + (FinalBoss ? 1 : 0);

        internal LevelBudgetPlan(int level, int tier, int seed, uint key, HazardRule[] rules, int count,
            int total, int cap, RemainderPolicy policy, bool midBoss, bool finalBoss, Progression.BonusCatalog bonuses, CampaignStage stage = null)
        {
            Stage = stage;
            Level = level;
            Tier = tier;
            Seed = seed;
            this.key = key;
            segmentCap = cap;
            remainderPolicy = policy;
            Rules = Array.AsReadOnly(rules);
            TotalRisk = total;
            MidBossAfter = midBoss ? count / 2 : 0;
            FinalBoss = finalBoss;
            Rewards = new Progression.LevelBonuses(bonuses, level);

            int[] amounts = new int[count];
            int remainder = total % count;
            int clipped = 0;
            var phase = new GenerationRandom(key, 1);
            int carry = phase.Next(count);
            for (int i = 0; i < count; i++)
            {
                int target = total / count;
                if (policy == RemainderPolicy.Spread)
                {
                    // Space extra points evenly, rotating the starting phase by seed.
                    carry += remainder;
                    target += carry / count;
                    carry %= count;
                }
                else if (i == count - 1)
                {
                    target += remainder;
                }

                amounts[i] = cap == 0 ? target : Math.Min(cap, target);
                clipped += target - amounts[i];
            }

            Budgets = Array.AsReadOnly(amounts);
            CappedRisk = clipped;
        }

        // Reuse the nominal rate and carried remainder. The final lump sum stays on the shared tail.
        internal LevelBudgetPlan(GeneratedLevel main, int first, int replaced, int length, int salt = 0)
        {
            var source = main.Plan;
            Stage = source.Stage;
            Rewards = source.Rewards;
            Level = source.Level;
            Tier = source.Tier;
            Seed = source.Seed;
            Rules = source.Rules;
            key = source.key ^ 0xD17B025Du ^ unchecked((uint)salt * 0x85ebca6bu);
            int n = source.Budgets.Count;
            int remainder = source.TotalRisk % n;
            var phase = source.Stream(1);
            int carry = (phase.Next(n) + first * remainder) % n;
            int[] amounts = new int[length];
            for (int i = 0; i < length; i++)
            {
                int amount = source.TotalRisk / n;
                if (source.remainderPolicy == RemainderPolicy.Spread)
                {
                    carry += remainder;
                    amount += carry / n;
                    carry %= n;
                }
                amounts[i] = source.segmentCap == 0 ? amount : Math.Min(source.segmentCap, amount);
                if (TotalRisk > int.MaxValue - amount) throw new InvalidOperationException("Branch risk overflow.");
                TotalRisk += amount;
                CappedRisk += amount - amounts[i];
            }
            Budgets = Array.AsReadOnly(amounts);

            // Protect cooldowns against the common prefix and the already composed shared tail.
            firstAllowed = new int[Rules.Count];
            lastAllowed = new int[Rules.Count];
            var indices = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < Rules.Count; i++)
            {
                indices.Add(Rules[i].Id, i);
                lastAllowed[i] = length - 1;
            }
            foreach (var segment in main.Segments)
            {
                int pos = segment.Index - first;
                if (pos >= 0 && pos < replaced) continue;
                foreach (var placement in segment.Placements)
                {
                    int i = indices[placement.Rule.Id];
                    int cooldown = placement.Rule.CooldownSegments;
                    if (pos < 0) firstAllowed[i] = Math.Max(firstAllowed[i], pos + cooldown + 1);
                    else lastAllowed[i] = Math.Min(lastAllowed[i], length + pos - replaced - cooldown - 1);
                }
            }
        }

        internal bool AllowedAtSeam(int rule, int index) =>
            firstAllowed == null || (firstAllowed[rule] <= index && index <= lastAllowed[rule]);

        // Separate streams keep a change in one segment from advancing the next segment's draws.
        internal GenerationRandom TypeStream(int index) => new GenerationRandom(key, 2 + index * 2);

        internal GenerationRandom PositionStream(int index, int layoutVersion) =>
            new GenerationRandom(key ^ unchecked((uint)layoutVersion * 0x85ebca6bu), 3 + index * 2);

        public HazardSelection BeginSelection() => new HazardSelection(this);
    }
}

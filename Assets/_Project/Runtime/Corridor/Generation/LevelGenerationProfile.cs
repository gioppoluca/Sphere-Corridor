using System;
using UnityEngine;

namespace SphereCorridor.Corridor.Generation
{
    public enum RemainderPolicy { Spread, LastTraversal }

    [CreateAssetMenu(fileName = "LevelProfile", menuName = "Sphere Corridor/Generation/Level Profile")]
    public sealed class LevelGenerationProfile : ScriptableObject
    {
        [SerializeField] private string profileId = "standard";
        [SerializeField, Min(1)] private int profileVersion = 1;
        [SerializeField] private HazardCatalog hazards;

        [Header("Ordinary segments only")]
        [SerializeField, Min(1)] private int minimumSegments = 11;
        [SerializeField, Min(1)] private int maximumSegments = 13;
        [Tooltip("Add one segment at each multiple. Zero disables growth.")]
        [SerializeField, Min(0)] private int levelsPerExtraSegment = 10;
        [SerializeField, Min(0)] private int initialRisk = 60;
        [SerializeField, Min(0)] private int riskPerLevel = 5;
        [SerializeField] private RemainderPolicy remainderPolicy;
        [Tooltip("Zero disables the cap. Excess risk is reported, never transferred.")]
        [SerializeField, Min(0)] private int segmentRiskCap;

        [Header("Extra arena reservations")]
        [Tooltip("Zero disables final bosses.")]
        [SerializeField, Min(0)] private int finalBossInterval = 5;
        [SerializeField] private bool includeMidBoss;

        public string ProfileId => profileId;
        public int ProfileVersion => profileVersion;
        public HazardCatalog Hazards => hazards;
        public RemainderPolicy Remainder => remainderPolicy;

        internal void WriteSettings(System.IO.BinaryWriter w)
        {
            w.Write(minimumSegments); w.Write(maximumSegments); w.Write(levelsPerExtraSegment);
            w.Write(initialRisk); w.Write(riskPerLevel); w.Write((int)remainderPolicy);
            w.Write(segmentRiskCap); w.Write(finalBossInterval); w.Write(includeMidBoss);
        }

        public LevelBudgetPlan Plan(int level, int tier, int seed) => Plan(level, tier, seed, null);

        internal LevelBudgetPlan Plan(int level, int tier, int seed, CampaignStage stage)
        {
            if (level < 1) throw new ArgumentOutOfRangeException(nameof(level));
            if (tier < 0 || tier > 3) throw new ArgumentOutOfRangeException(nameof(tier));
            if (string.IsNullOrWhiteSpace(profileId) || profileId.Trim() != profileId ||
                profileVersion < 1 || hazards == null)
                throw new InvalidOperationException("Set a stable profile ID, version and hazard catalog.");
            if (minimumSegments < 1 || maximumSegments < minimumSegments || levelsPerExtraSegment < 0 ||
                initialRisk < 0 || riskPerLevel < 0 || segmentRiskCap < 0 || finalBossInterval < 0 ||
                (includeMidBoss && minimumSegments < 2) ||
                (remainderPolicy != RemainderPolicy.Spread && remainderPolicy != RemainderPolicy.LastTraversal))
                throw new InvalidOperationException("Check length, growth, risk, remainder and arena settings.");

            int extra = levelsPerExtraSegment == 0 ? 0 : level / levelsPerExtraSegment;
            long total = initialRisk + riskPerLevel * (level - 1L);
            if (stage != null) total = checked(total * stage.PressurePercent + 50L) / 100L;
            if ((long)maximumSegments + extra > 4096 || total > int.MaxValue)
                throw new InvalidOperationException("Profile exceeds 4096 ordinary segments or Int32 risk.");

            var rules = hazards.ValidatedRules(level);
            uint key = GenerationRandom.Key(this, level, tier, seed);
            var length = new GenerationRandom(key, 0);
            int count = minimumSegments + extra + length.Next(maximumSegments - minimumSegments + 1);
            bool finalBoss = finalBossInterval > 0 && level % finalBossInterval == 0;
            return new LevelBudgetPlan(level, tier, seed, key, rules, count, (int)total, segmentRiskCap,
                remainderPolicy, includeMidBoss, finalBoss, hazards.Bonuses, stage);
        }
    }
}

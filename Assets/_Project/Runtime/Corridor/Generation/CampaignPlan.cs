using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace SphereCorridor.Corridor.Generation
{
    /// <summary>A frozen specification. It contains no scene objects or composed matrices.</summary>
    public sealed class CampaignStage
    {
        public CampaignPlan Series { get; }
        public int Index { get; }
        public int Level => Index;
        public int Tier { get; }
        public int Seed { get; }
        public string Mission => "reach_finish";
        public string Theme { get; }
        public int ThemeVersion { get; }
        public string Sector { get; }
        public string Situation { get; }
        public string Visual { get; }
        public int PressurePercent { get; }
        public int MaxRegions { get; }
        public int MaxExits { get; }
        public int OrdinaryCount { get; }
        public int OrdinaryRisk { get; }
        public int CappedRisk { get; }
        public int MidBossAfter { get; }
        public bool FinalBoss { get; }
        public long ArenaRisk { get; }
        public long JunctionRisk { get; }
        public bool Bend { get; }
        public IReadOnlyList<string> Junctions { get; }
        public long MainRisk => (long)OrdinaryRisk - CappedRisk + ArenaRisk + JunctionRisk;
        internal string GameplayKey { get; }
        internal bool SeparateFamilies { get; }
        internal int EnemyPercent { get; }
        private readonly Dictionary<string, int> multipliers;
        private readonly HashSet<string> enemies;

        internal CampaignStage(CampaignPlan series, CorridorRunDefinition run, int index, int tier, string mood, int seriesSeed)
        {
            Series = series;
            Index = index;
            Tier = tier;
            Seed = GenerationRandom.StageSeed(seriesSeed, index);
            var profile = run.Campaign;
            var difficulty = profile.ForTier(tier);
            var atmosphere = profile.ForMood(mood);
            var theme = profile.Select(atmosphere, Level, Tier, Seed);
            Theme = theme.id;
            ThemeVersion = theme.version;
            Sector = theme.sector;
            Situation = CampaignProfile.Draw(theme.situations, Seed, 2, Theme + ".situations",
                id => id == "standard" ? 1 : atmosphere.quietWeight);
            Visual = CampaignProfile.Draw(theme.visuals, Seed, 3, Theme + ".visuals",
                id => id == atmosphere.preferredAccent ? 4 : 1);
            PressurePercent = difficulty.pressurePercent;
            MaxRegions = difficulty.maxRegions;
            MaxExits = difficulty.maxExits;
            SeparateFamilies = theme.separateFamilies;
            EnemyPercent = theme.enemyPercent;
            enemies = new HashSet<string>(theme.enemies.Select(e => e.id), StringComparer.Ordinal);
            multipliers = theme.hazards.Concat(theme.enemies).ToDictionary(e => e.id, e => e.weight, StringComparer.Ordinal);
            GameplayKey = LevelFingerprint.Hash(w =>
            {
                w.Write("SC/stage/1"); w.Write(Mission); w.Write(Theme); w.Write(Sector); w.Write(Situation);
                w.Write(PressurePercent); w.Write(MaxRegions); w.Write(MaxExits); w.Write(SeparateFamilies); w.Write(EnemyPercent);
                foreach (var pair in multipliers.OrderBy(x => x.Key, StringComparer.Ordinal))
                { w.Write(pair.Key); w.Write(pair.Value); w.Write(enemies.Contains(pair.Key)); }
            });

            var plan = run.LevelProfile.Plan(Level, Tier, Seed, this);
            OrdinaryCount = plan.Budgets.Count;
            OrdinaryRisk = plan.TotalRisk;
            CappedRisk = plan.CappedRisk;
            MidBossAfter = plan.MidBossAfter;
            FinalBoss = plan.FinalBoss;
            if ((MidBossAfter > 0 && !run.Arena.IsValid(false, run.Traversal.Starter)) ||
                (FinalBoss && !run.Arena.IsValid(true, run.Traversal.Starter)))
                throw new InvalidOperationException("Arena incompatibile con l'arma iniziale.");
            ArenaRisk = run.Arena.ExtraRisk(plan);

            // Validate eligibility using the same weighted rules, without building any grids.
            int available = plan.Budgets.Max();
            long total = 0;
            bool affordable = false;
            foreach (var rule in plan.Rules)
            {
                if (rule.MinimumLevel > Level || rule.MinimumTier > Tier) continue;
                int weight = Weight(rule, rule.WeightAt(Level), 0, plan, true);
                total += weight;
                if (weight > 0 && rule.Cost > 0 && rule.Cost <= available && !IsEnemy(rule.Id)) affordable = true;
            }
            if (total > int.MaxValue || (available > 0 && !affordable))
                throw new InvalidOperationException($"Tabella {Theme}.hazards incompatibile con fascia o budget.");

            var slots = new List<string>();
            foreach (var slot in GeneratedGraph.Schedule(plan, run.Traversal, run.Junctions))
            {
                var j = slot.template;
                run.ValidateConnector(j, slot.count);
                if (!run.Junctions.Deltas.Any(delta => run.Junctions.MainLength + delta >= 1 &&
                    run.Junctions.MainLength + delta <= 4096))
                    throw new InvalidOperationException("Nessuna lunghezza di ramo consentita.");
                slots.Add(FormattableString.Invariant($"{slot.first}/{j.id}/{slot.count}"));
                JunctionRisk += (long)j.Cost(j.forkBase, Level) + j.Cost(j.joinBase, Level);
            }
            Junctions = slots.AsReadOnly();
            Bend = run.Junctions.PickBend(plan) != null;
        }

        public bool IsEnemy(string id) => enemies.Contains(id);
        public bool Allows(string id) => multipliers.TryGetValue(id, out int weight) && weight > 0;

        internal int Weight(HazardRule rule, int basis, int index, LevelBudgetPlan plan, bool check = false)
        {
            if (basis == 0 || !multipliers.TryGetValue(rule.Id, out int factor) || factor == 0) return 0;
            if (IsEnemy(rule.Id))
            {
                if (SeparateFamilies && EnemyPercent == 0) return 0;
                if (!check && !plan.IsBranch && ((index == 0 && Situation == "quiet_entry") ||
                    (index == plan.Budgets.Count - 1 && Situation == "quiet_exit"))) return 0;
            }
            long value = (long)basis * factor;
            if (value > int.MaxValue) throw new InvalidOperationException($"Peso eccessivo · {Theme}/{rule.Id}");
            return (int)value;
        }
    }

    /// <summary>Finite campaigns and a single requested continuous entry use the same stage function.</summary>
    public sealed class CampaignPlan
    {
        public const int Format = 1;
        public int Seed { get; }
        public int Tier { get; }
        public string Mood { get; }
        public bool Continuous { get; }
        public IReadOnlyList<CampaignStage> Stages { get; }
        public string RulesHash { get; }
        public string Identity { get; }
        private readonly CorridorRunDefinition run;

        public static CampaignPlan Create(CorridorRunDefinition run, int length, int tier, string mood, int seed) =>
            new CampaignPlan(run, length, tier, mood, seed, 1, false);

        public static CampaignPlan AtIndex(CorridorRunDefinition run, int index, int tier, string mood, int seed) =>
            new CampaignPlan(run, 1, tier, mood, seed, index, true);

        private CampaignPlan(CorridorRunDefinition source, int length, int tier, string mood, int seed, int first, bool continuous)
        {
            if (length < 1 || first < 1) throw new ArgumentOutOfRangeException(nameof(length), "Indice e lunghezza partono da 1.");
            if ((uint)tier > 3) throw new ArgumentOutOfRangeException(nameof(tier));
            run = source;
            Seed = seed;
            Tier = tier;
            Mood = mood;
            Continuous = continuous;
            RulesHash = CheckProfile();
            // Fail before allocating the list when the requested length exceeds the level generator.
            run.LevelProfile.Plan(continuous ? first : length, tier, seed);
            var stages = new List<CampaignStage>();
            for (int i = 0; i < length; ++i)
            {
                try { stages.Add(new CampaignStage(this, run, first + i, tier, mood, seed)); }
                catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException || ex is OverflowException)
                {
                    throw new InvalidOperationException($"Tappa {first + i} · {ex.Message}", ex);
                }
            }
            Stages = stages.AsReadOnly();
            Identity = LevelFingerprint.Hash(w =>
            {
                w.Write("SC/campaign/1"); w.Write(RulesHash); w.Write(Seed); w.Write(Tier);
                w.Write(Mood); w.Write(Continuous); w.Write(Stages.Count);
                foreach (var s in Stages)
                {
                    w.Write(s.Index); w.Write(s.Seed); w.Write(s.GameplayKey); w.Write(s.Visual);
                    w.Write(s.OrdinaryCount); w.Write(s.OrdinaryRisk); w.Write(s.CappedRisk);
                    w.Write(s.MidBossAfter); w.Write(s.FinalBoss); w.Write(s.ArenaRisk); w.Write(s.JunctionRisk);
                    w.Write(s.Bend); w.Write(s.Junctions.Count);
                    foreach (var j in s.Junctions) w.Write(j);
                }
            });
        }

        private string CheckProfile()
        {
            if (run == null || !run.UseGeneratedCourse || run.Campaign == null || run.LevelProfile == null ||
                run.Layout == null || run.Traversal == null || run.Junctions == null || run.Arena == null)
                throw new InvalidOperationException("Servono StandardRun e i profili di generazione, raccordi e campagna.");
            run.Layout.Validate();
            run.Traversal.Validate();
            var profile = run.LevelProfile;
            var baseline = profile.Plan(1, Tier, Seed);
            run.Campaign.Validate(baseline.Rules);
            return LevelFingerprint.Hash(w =>
            {
                w.Write(LevelBudgetPlan.GeneratorVersion); w.Write(JunctionGeometry.Revision);
                w.Write(profile.ProfileId); w.Write(profile.ProfileVersion); w.Write(profile.Hazards.ContentVersion);
                w.Write(run.Layout.LayoutVersion); w.Write(run.Traversal.Version);
                w.Write(LevelFingerprint.Rules(profile, run.Layout, run.Traversal, baseline));
                w.Write(run.Junctions.Fingerprint()); w.Write(run.Campaign.Fingerprint());
                run.WriteCampaignSettings(w);
                run.Arena.WriteCampaignSettings(w);
            });
        }

        public string Describe(int index)
        {
            var s = StageAt(index);
            string boss = s.FinalBoss ? "   BOSS" : "";
            string bend = s.Bend ? "   S" : "";
            return $"{s.Index:00}   {s.Theme} / {s.Sector}   {s.Situation}   {s.Visual}{boss}{bend}\n" +
                $"Seed {s.Seed}   ·   {s.OrdinaryCount} tratti   ·   {s.Junctions.Count} bivi   ·   rischio base {s.OrdinaryRisk - s.CappedRisk} + raccordi {s.JunctionRisk} + arene {s.ArenaRisk} = {s.MainRisk}";
        }

        private CampaignStage StageAt(int index)
        {
            if (index < Stages[0].Index || index > Stages[Stages.Count - 1].Index)
                throw new ArgumentOutOfRangeException(nameof(index), "Tappa fuori dal piano.");
            return Stages[index - Stages[0].Index];
        }

        public GeneratedRoute Open(int index)
        {
            var stage = StageAt(index);
            if (CheckProfile() != RulesHash) throw new InvalidOperationException("Profili modificati. Ricalcolare il piano.");
            var plan = run.LevelProfile.Plan(stage.Level, stage.Tier, stage.Seed, stage);
            var main = new GeneratedLevel(run.LevelProfile, run.Layout, run.Traversal, plan, 0, run.Junctions.PickBend(plan));
            var graph = new GeneratedGraph(main, run.Layout, run.Traversal, run.Junctions);
            var actual = graph.Regions.Select(r => FormattableString.Invariant($"{r.First}/{r.TemplateId}/{r.Branches.Count}"));
            if (!stage.Junctions.SequenceEqual(actual) || graph.ExtraRisk != stage.JunctionRisk ||
                (graph.Bend != null) != stage.Bend || main.Segments.Count != stage.OrdinaryCount)
                throw new InvalidOperationException($"La topologia della tappa {index} è cambiata.");
            return run.Playable(graph);
        }

        [Serializable]
        private sealed class Manifest
        {
            public int format, seed, tier, first, length, campaignVersion, generator, catalog, layout, traversal, geometry;
            public bool continuous;
            public string mood, rules, identity;
            public Entry[] entries;
        }

        [Serializable]
        private sealed class Entry
        {
            public int index, level, seed, tier, version, pressurePercent, ordinary, risk, capped, midBossAfter, maxRegions, maxExits;
            public long arenaRisk, junctionRisk;
            public bool finalBoss, bend;
            public string mission, theme, sector, situation, visual, rewards, gameplay;
            public string[] junctions;
        }

        private Manifest Capture() => new Manifest
        {
            format = Format, first = Stages[0].Index, length = Stages.Count, continuous = Continuous,
            seed = Seed, tier = Tier, mood = Mood, rules = RulesHash, identity = Identity,
            campaignVersion = run.Campaign.Version, generator = (int)LevelBudgetPlan.GeneratorVersion,
            catalog = run.LevelProfile.Hazards.ContentVersion, layout = run.Layout.LayoutVersion,
            traversal = run.Traversal.Version, geometry = JunctionGeometry.Revision,
            entries = Stages.Select(s => new Entry
            {
                index = s.Index, level = s.Level, seed = s.Seed, tier = s.Tier, version = s.ThemeVersion,
                mission = s.Mission, theme = s.Theme, sector = s.Sector, situation = s.Situation, visual = s.Visual,
                rewards = "none", pressurePercent = s.PressurePercent,
                ordinary = s.OrdinaryCount, risk = s.OrdinaryRisk, capped = s.CappedRisk,
                midBossAfter = s.MidBossAfter, finalBoss = s.FinalBoss, arenaRisk = s.ArenaRisk,
                maxRegions = s.MaxRegions, maxExits = s.MaxExits, junctionRisk = s.JunctionRisk,
                bend = s.Bend, junctions = s.Junctions.ToArray(), gameplay = s.GameplayKey
            }).ToArray()
        };

        public string ToJson(bool pretty = false)
        {
            if (CheckProfile() != RulesHash) throw new InvalidOperationException("Profili modificati. Ricalcolare il piano.");
            return JsonUtility.ToJson(Capture(), pretty);
        }

        public static CampaignPlan Load(CorridorRunDefinition run, string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new InvalidDataException("Piano vuoto.");
            Manifest saved;
            try { saved = JsonUtility.FromJson<Manifest>(json); }
            catch (ArgumentException ex) { throw new InvalidDataException("Piano non leggibile.", ex); }
            if (saved == null || saved.format != Format || saved.entries == null ||
                saved.length != saved.entries.Length || saved.length < 1 || saved.first < 1 ||
                (saved.continuous ? saved.length != 1 : saved.first != 1))
                throw new InvalidDataException("Versione o lunghezza del piano non valida.");
            var expected = new CampaignPlan(run, saved.length, saved.tier, saved.mood, saved.seed, saved.first, saved.continuous);
            if (saved.rules != expected.RulesHash || JsonUtility.ToJson(saved) != expected.ToJson())
                throw new InvalidDataException("Il piano non coincide con le regole o le schede registrate.");
            return expected;
        }
    }
}

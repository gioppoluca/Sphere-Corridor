using System;
using System.Collections.Generic;
using System.Linq;
using SphereCorridor.Corridor.Grid;
using UnityEngine;

namespace SphereCorridor.Corridor.Generation
{
    /// <summary>Authoring data. The campaign builder snapshots the selected tables for each stage.</summary>
    [CreateAssetMenu(fileName = "Campaign", menuName = "Sphere Corridor/Generation/Campaign")]
    public sealed class CampaignProfile : ScriptableObject
    {
        [Serializable]
        internal sealed class Ticket
        {
            public string id;
            [Min(0)] public int weight;
        }

        [Serializable]
        internal sealed class Mood
        {
            public string id;
            public Ticket[] themes;
            [Tooltip("Relative weight of the quiet entry and exit. Zero keeps the standard rhythm.")]
            [Min(0)] public int quietWeight = 1;
            [Tooltip("Optional HUD accent. Empty keeps the visual table unchanged.")]
            public string preferredAccent;
        }

        [Serializable]
        internal sealed class Difficulty
        {
            [Tooltip("Keep lives between levels. This rule belongs to the save, not to the procedural layout.")]
            public bool carryLives;
            [Tooltip("Show predictive advice for hazards and enemy attacks.")]
            public bool showHazardWarnings;
            [Tooltip("Show numeric countdowns. Never affects the simulation.")]
            public bool showHazardTimers;
            [Tooltip("Animate warning lights, bars and tile symbols independently of the HUD.")]
            public bool animateHazards = true;
            [Min(1)] public int pressurePercent;
            [Min(0)] public int maxRegions;
            [UnityEngine.Range(2, 6)] public int maxExits;
        }

        [Serializable]
        internal sealed class Theme
        {
            public string id;
            public string sector;
            [Min(1)] public int version;
            [Min(1)] public int minimumLevel;
            [UnityEngine.Range(0, 3)] public int minimumTier;
            [Tooltip("Off keeps the standard shared hazard ticket draw.")]
            public bool separateFamilies;
            [UnityEngine.Range(0, 100)] public int enemyPercent;
            public Ticket[] hazards, enemies, situations, visuals;
        }

        [SerializeField, Min(1)] private int version = 1;
        [SerializeField] private Difficulty[] difficulties = Array.Empty<Difficulty>();
        [SerializeField] private Mood[] moods = Array.Empty<Mood>();
        [SerializeField] private Theme[] themes = Array.Empty<Theme>();

        public int Version => version;
        public string[] MoodIds => moods?.Select(m => m?.id ?? "").ToArray() ?? Array.Empty<string>();

        private static bool ValidId(string id) => !string.IsNullOrWhiteSpace(id) &&
            id.All(c => c >= 'a' && c <= 'z' || c >= '0' && c <= '9' || c == '_');

        private static void Check(string name, Ticket[] rows, Func<string, bool> known, bool optional = false)
        {
            if (rows == null) throw new InvalidOperationException($"Tabella mancante · {name}");
            var ids = new HashSet<string>(StringComparer.Ordinal);
            long total = 0;
            foreach (var row in rows)
            {
                if (row == null || !ValidId(row.id) || !ids.Add(row.id) || !known(row.id) || row.weight < 0)
                    throw new InvalidOperationException($"Voce sconosciuta, duplicata o non valida · {name} / {row?.id}");
                total += row.weight;
            }
            if ((!optional && total == 0) || total > int.MaxValue)
                throw new InvalidOperationException($"Pesi non validi o tabella vuota · {name}");
        }

        internal void Validate(IReadOnlyList<HazardRule> rules)
        {
            if (version < 1 || difficulties == null || difficulties.Length != 4 ||
                moods == null || moods.Length == 0 || themes == null || themes.Length == 0)
                throw new InvalidOperationException("Profilo campagna incompleto.");
            foreach (var d in difficulties)
                if (d == null || d.pressurePercent < 1 || d.pressurePercent > 300 ||
                    d.maxRegions < 0 || d.maxRegions > 64 || d.maxExits < 2 || d.maxExits > 6)
                    throw new InvalidOperationException("Fascia di difficoltà non valida.");
            var sources = rules.ToDictionary(r => r.Id, IsEnemy, StringComparer.Ordinal);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var theme in themes)
            {
                if (theme == null || !ValidId(theme.id) || !ids.Add(theme.id) || !ValidId(theme.sector) ||
                    theme.version < 1 || theme.minimumLevel < 1 || theme.minimumTier < 0 || theme.minimumTier > 3 ||
                    theme.enemyPercent < 0 || theme.enemyPercent > 100)
                    throw new InvalidOperationException($"Tema non valido · {theme?.id}");
                Check(theme.id + ".hazards", theme.hazards, id => sources.TryGetValue(id, out bool enemy) && !enemy);
                Check(theme.id + ".enemies", theme.enemies, id => sources.TryGetValue(id, out bool enemy) && enemy, true);
                Check(theme.id + ".situations", theme.situations,
                    id => id == "standard" || id == "quiet_entry" || id == "quiet_exit");
                Check(theme.id + ".visuals", theme.visuals,
                    id => id == "ice" || id == "copper" || id == "mint" || id == "violet");
            }
            var labels = new HashSet<string>(StringComparer.Ordinal);
            foreach (var mood in moods)
            {
                if (mood == null || !ValidId(mood.id) || !labels.Add(mood.id))
                    throw new InvalidOperationException($"Atmosfera non valida · {mood?.id}");
                Check(mood.id, mood.themes, ids.Contains);
                if (mood.quietWeight < 0 || mood.quietWeight > 100)
                    throw new InvalidOperationException($"Peso delle pause non valido · {mood.id}");
            }
        }

        internal static bool IsEnemy(HazardRule rule) =>
            rule.Exterior != null || rule.Source is SegmentPlaceableDefinition item && item.Sentry != null;

        internal Difficulty ForTier(int tier) => difficulties[tier];
        public HazardIndicators CreateIndicators(int tier)
        {
            if (difficulties == null || (uint)tier >= (uint)difficulties.Length || difficulties[tier] == null)
                throw new ArgumentOutOfRangeException(nameof(tier));
            var row = difficulties[tier];
            return new HazardIndicators(row.showHazardWarnings, row.showHazardTimers, row.animateHazards);
        }

        public bool CarryLives(int tier)
        {
            if (difficulties == null || (uint)tier >= (uint)difficulties.Length || difficulties[tier] == null)
                throw new InvalidOperationException("Profilo di difficoltà mancante.");
            return difficulties[tier].carryLives;
        }

        internal Mood ForMood(string id) => moods.FirstOrDefault(m => m.id == id) ??
            throw new ArgumentException($"Atmosfera sconosciuta · {id}");

        internal Theme Select(Mood mood, int level, int tier, int seed)
        {
            var eligible = themes.Where(t => t.minimumLevel <= level && t.minimumTier <= tier).ToArray();
            string id = Draw(mood.themes.Where(row => eligible.Any(t => t.id == row.id)), seed, 1, mood.id);
            return eligible.Single(t => t.id == id);
        }

        internal static string Draw(IEnumerable<Ticket> rows, int seed, int stream, string name, Func<string, int> bias = null)
        {
            var active = rows.Select(r => (r.id, weight: checked(r.weight * (bias?.Invoke(r.id) ?? 1))))
                .Where(r => r.weight > 0).OrderBy(r => r.id, StringComparer.Ordinal).ToArray();
            if (active.Length == 0) throw new InvalidOperationException($"Nessuna voce compatibile · {name}");
            int ticket = new GenerationRandom(unchecked((uint)seed), stream).Next(active.Sum(r => r.weight));
            foreach (var row in active)
                if ((ticket -= row.weight) < 0) return row.id;
            throw new InvalidOperationException("Estrazione fuori intervallo.");
        }

        // Include all authoring fields, but never the Unity object name or instance ID.
        internal string Fingerprint() => LevelFingerprint.Hash(w =>
        {
            void Table(Ticket[] table)
            {
                w.Write(table.Length);
                foreach (var item in table.OrderBy(x => x.id, StringComparer.Ordinal))
                { w.Write(item.id); w.Write(item.weight); }
            }
            w.Write(version);
            foreach (var d in difficulties) { w.Write(d.pressurePercent); w.Write(d.maxRegions); w.Write(d.maxExits); }
            w.Write(moods.Length);
            foreach (var m in moods.OrderBy(x => x.id, StringComparer.Ordinal)) { w.Write(m.id); w.Write(m.quietWeight); w.Write(m.preferredAccent ?? ""); Table(m.themes); }
            w.Write(themes.Length);
            foreach (var t in themes.OrderBy(x => x.id, StringComparer.Ordinal))
            {
                w.Write(t.id); w.Write(t.version); w.Write(t.sector); w.Write(t.minimumLevel);
                w.Write(t.minimumTier); w.Write(t.separateFamilies); w.Write(t.enemyPercent);
                Table(t.hazards); Table(t.enemies); Table(t.situations); Table(t.visuals);
            }
        });
    }
}

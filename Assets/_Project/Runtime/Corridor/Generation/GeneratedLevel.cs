using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using SphereCorridor.Corridor.Grid;
using UnityEngine;
using static SphereCorridor.Corridor.Generation.SegmentLayoutProfile;

namespace SphereCorridor.Corridor.Generation
{
    /// <summary>A finite, reproducible course before the player has changed any cells.</summary>
    public sealed class GeneratedLevel
    {
        public const int FormatVersion = 1;
        public const int MaxFileBytes = 16 * 1024 * 1024;
        public LevelBudgetPlan Plan { get; }
        public LevelGraph Graph { get; }
        public RoadShape Bend { get; }
        public IReadOnlyList<ComposedSegment> Segments { get; }
        public string StartId => data.start;
        public string FinishId => data.finish;
        public int ContentVersion => data.catalog;
        public string LayoutHash => data.layoutHash;
        public string RunHash => data.runHash;
        public bool ChecksTraversal => data.traversalVersion > 0;
        public int UnspentRisk { get; }
        public long OverrunRisk { get; }
        public long SpentRisk => Plan.TotalRisk - Plan.CappedRisk - UnspentRisk + OverrunRisk;
        public SegmentAudit Audit { get; }
        private readonly Record data;

        // Only values and stable IDs cross the file boundary. One entry per anchor, not per occupied cell.
        [Serializable]
        internal sealed class Record
        {
            public int format, generator, catalog, profileVersion, layoutVersion, traversalVersion;
            public string profile, rulesHash, layoutHash, runHash;
            public int level, tier, seed, totalRisk, cappedRisk, columns, lanes, cellMillimetres, entry, exit;
            public string floor, wall, start, finish;
            public int midBossAfter;
            public bool finalBoss;
            public Segment[] segments;
        }

        [Serializable]
        internal sealed class Segment
        {
            public int budget, remaining, curveSkips;
            public float flybySpeed;
            public string action;
            public int actionColumn, shots;
            public int[] passage;
            public Anchor[] anchors;
        }

        [Serializable]
        internal sealed class Anchor
        {
            public string layer, id, bonus;
            public int x, lane, turns, length, width, cost;
        }

        public static GeneratedLevel Generate(LevelGenerationProfile profile, SegmentLayoutProfile layout,
            TraversalProfile traversal, int level, int tier, int seed, int inspect = 0)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            return new GeneratedLevel(profile, layout, traversal, profile.Plan(level, tier, seed), inspect);
        }

        internal GeneratedLevel(LevelGenerationProfile profile, SegmentLayoutProfile layout,
            TraversalProfile traversal, LevelBudgetPlan plan, int inspect, RoadShape bend = null)
        {
            Plan = plan;
            Bend = bend;
            var cursor = new SegmentComposer(plan, layout, traversal, bend);
            var results = new ComposedSegment[plan.Budgets.Count];
            Segments = Array.AsReadOnly(results);
            if (inspect > 0) Audit = new SegmentAudit(Math.Min(inspect, results.Length), plan.Rules.Count);
            data = new Record
            {
                format = FormatVersion, generator = (int)LevelBudgetPlan.GeneratorVersion,
                profile = profile.ProfileId, profileVersion = profile.ProfileVersion,
                catalog = profile.Hazards.ContentVersion, layoutVersion = layout.LayoutVersion,
                traversalVersion = traversal == null ? 0 : traversal.Version,
                level = plan.Level, tier = plan.Tier, seed = plan.Seed,
                totalRisk = plan.TotalRisk, cappedRisk = plan.CappedRisk,
                columns = Columns, lanes = Lanes, cellMillimetres = (int)(CellSize * 1000),
                entry = layout.EntryColumns, exit = layout.ExitColumns,
                floor = layout.Floor.StableId, wall = layout.Wall.StableId,
                start = "launch_bay", finish = "arrival_bay",
                midBossAfter = plan.MidBossAfter, finalBoss = plan.FinalBoss,
                segments = new Segment[results.Length],
                rulesHash = LevelFingerprint.Rules(profile, layout, traversal, plan)
            };
            while (cursor.NextSegment())
            {
                int i = cursor.Index;
                bool selected = Audit != null && Audit.Number == i + 1;
                if (selected) Audit.Begin(cursor);
                while (cursor.TryPlace(out _)) { }
                if (selected) Audit.End(cursor);
                var segment = cursor.Snapshot();
                results[i] = segment;
                UnspentRisk += segment.Remaining;
                OverrunRisk += segment.Overrun;
                data.segments[i] = Capture(segment);
            }
            data.layoutHash = LevelFingerprint.Hash(WriteLayout);
            data.runHash = LevelFingerprint.Hash(WriteRun);
            // Attach the selected shape to its ordinary node before adding any branch regions.
            Graph = new LevelGraph(this);
        }

        internal Record Recording => data;

        internal static Segment Capture(ComposedSegment source)
        {
            var result = new Segment
            {
                budget = source.Budget, remaining = source.Remaining, curveSkips = source.CurveSkips,
                flybySpeed = source.FlybySpeed,
                action = source.Traversal.Action.ToString(), actionColumn = source.Traversal.Column,
                shots = source.Traversal.Shots, passage = new int[Columns],
                anchors = new Anchor[source.Placements.Count]
            };
            for (int x = 0; x < Columns; x++) result.passage[x] = source.Passage[x];
            for (int i = 0; i < result.anchors.Length; i++)
            {
                var h = source.Placements[i];
                var r = h.Footprint;
                result.anchors[i] = new Anchor
                {
                    bonus = source.RewardIndex == i ? source.Reward.Id : string.Empty,
                    id = h.Rule.Id, layer = h.IsWall ? "wall" : h.Rule.Source is FloorTileDefinition ? "floor" : "object",
                    x = h.Column, lane = h.Lane, turns = h.QuarterTurns, cost = h.Rule.Cost,
                    length = r.width, width = r.height
                };
            }
            // Discovery order is useful in the live inspector but does not define a layout.
            Array.Sort(result.anchors, (a, b) =>
            {
                int order = a.x.CompareTo(b.x);
                if (order == 0) order = a.lane.CompareTo(b.lane);
                if (order == 0) order = string.CompareOrdinal(a.layer, b.layer);
                return order == 0 ? string.CompareOrdinal(a.id, b.id) : order;
            });
            return result;
        }

        private void WriteLayout(BinaryWriter w)
        {
            w.Write("SC/layout/1");
            if (Bend != null)
            {
                w.Write(Bend.ShapeId); w.Write(RoadShape.ShapeVersion); w.Write(Bend.Mirror);
                foreach (var point in Bend.ControlPoints) { w.Write(point.X); w.Write(point.Z); }
            }
            w.Write(data.columns); w.Write(data.lanes); w.Write(data.cellMillimetres);
            w.Write(data.floor); w.Write(data.wall); w.Write(data.start); w.Write(data.finish);
            w.Write(data.midBossAfter); w.Write(data.finalBoss); w.Write(data.segments.Length);
            foreach (var s in data.segments)
            {
                w.Write(s.anchors.Length);
                foreach (var h in s.anchors)
                {
                    w.Write(h.layer); w.Write(h.id); w.Write(h.x); w.Write(h.lane);
                    w.Write(h.turns); w.Write(h.length); w.Write(h.width);
                }
            }
        }

        private void WriteRun(BinaryWriter w)
        {
            w.Write("SC/run/1");
            w.Write(data.generator); w.Write(data.profile); w.Write(data.profileVersion);
            w.Write(data.catalog); w.Write(data.layoutVersion); w.Write(data.traversalVersion);
            w.Write(data.level); w.Write(data.tier); w.Write(data.seed);
            w.Write(data.rulesHash); w.Write(data.layoutHash);
            w.Write(data.entry); w.Write(data.exit); w.Write(data.totalRisk); w.Write(data.cappedRisk);
            foreach (var s in data.segments)
            {
                w.Write(s.flybySpeed);
                w.Write(s.budget); w.Write(s.remaining); w.Write(s.action); w.Write(s.actionColumn); w.Write(s.shots);
                foreach (int lane in s.passage) w.Write(lane);
                foreach (var h in s.anchors) { w.Write(h.cost); w.Write(h.bonus); }
            }
        }

        public string ToJson(bool pretty = false)
        {
            if (Bend != null) throw new InvalidOperationException("Esportare il grafo con la forma della strada.");
            if (Plan.Stage != null) throw new InvalidOperationException("Esportare il piano della campagna.");
            string json = JsonUtility.ToJson(data, pretty);
            if (Encoding.UTF8.GetByteCount(json) > MaxFileBytes)
                throw new InvalidOperationException("Il piano supera il limite di 16 MiB.");
            return json;
        }

        // Recreate every segment with the current rules. Never spawn objects directly from an unverified file.
        public static GeneratedLevel Load(string json, LevelGenerationProfile profile,
            SegmentLayoutProfile layout, TraversalProfile traversal, int inspect = 0)
        {
            if (profile == null || layout == null)
                throw new ArgumentException("Seleziona il profilo e la griglia.");
            if (string.IsNullOrWhiteSpace(json) || Encoding.UTF8.GetByteCount(json) > MaxFileBytes)
                throw new InvalidDataException("File vuoto o superiore a 16 MiB.");
            Record saved;
            try { saved = JsonUtility.FromJson<Record>(json); }
            catch (ArgumentException ex) { throw new InvalidDataException("JSON del livello non leggibile.", ex); }
            if (saved == null || saved.format != FormatVersion || saved.generator != LevelBudgetPlan.GeneratorVersion)
                throw new InvalidDataException("Formato o versione del generatore incompatibile.");
            if (saved.profile != profile.ProfileId || saved.profileVersion != profile.ProfileVersion ||
                profile.Hazards == null || saved.catalog != profile.Hazards.ContentVersion ||
                saved.layoutVersion != layout.LayoutVersion)
                throw new InvalidDataException("Profilo, catalogo o griglia diversi da quelli della registrazione.");
            if (saved.traversalVersion != (traversal == null ? 0 : traversal.Version))
                throw new InvalidDataException("Controlla Verifica manovre e la versione del profilo di manovra.");
            if (saved.level < 1 || saved.tier < 0 || saved.tier > 3 || saved.segments == null ||
                saved.segments.Length < 1 || saved.segments.Length > 4096)
                throw new InvalidDataException("Livello, fascia o numero di tratti non validi.");

            var plan = profile.Plan(saved.level, saved.tier, saved.seed);
            if (plan.Budgets.Count != saved.segments.Length)
                throw new InvalidDataException("Il numero di tratti non coincide con il piano.");
            for (int i = 0; i < saved.segments.Length; i++)
            {
                var s = saved.segments[i];
                if (s == null || s.passage == null || s.passage.Length != Columns ||
                    s.anchors == null || s.anchors.Length > Columns * (Lanes + 2))
                    throw new InvalidDataException($"Tratto {i + 1} incompleto.");
            }

            var verified = new GeneratedLevel(profile, layout, traversal, plan, inspect);
            if (saved.rulesHash != verified.data.rulesHash)
                throw new InvalidDataException("Parametri diversi a parità di versione. Controlla gli asset.");
            for (int i = 0; i < saved.segments.Length; i++)
                if (JsonUtility.ToJson(saved.segments[i]) != JsonUtility.ToJson(verified.data.segments[i]))
                    throw new InvalidDataException($"Il tratto {i + 1} differisce dal risultato riprodotto.");
            if (JsonUtility.ToJson(saved) != verified.ToJson())
                throw new InvalidDataException("Metadati o impronte diversi dal livello riprodotto.");
            return verified;
        }
    }

    /// <summary>Optional diagnostics for one ordinary segment. Excluded from both fingerprints.</summary>
    public sealed class SegmentAudit
    {
        private readonly HazardExclusion[] initial, final;
        private readonly int[] weights, rejections = new int[(int)TraversalRejection.Route + 1];
        public int Number { get; }
        public int Rejections(TraversalRejection reason) => rejections[(int)reason];
        public HazardExclusion Final(int i) => final[i];

        public HazardExclusion Initial(int i, out int weight)
        {
            weight = weights[i];
            return initial[i];
        }

        internal SegmentAudit(int number, int rules)
        {
            Number = number;
            initial = new HazardExclusion[rules];
            final = new HazardExclusion[rules];
            weights = new int[rules];
        }

        internal void Begin(SegmentComposer cursor)
        {
            for (int i = 0; i < initial.Length; i++) initial[i] = cursor.Evaluate(i, out weights[i]);
        }

        internal void End(SegmentComposer cursor)
        {
            for (int i = 0; i < final.Length; i++) final[i] = cursor.Evaluate(i, out _);
            for (int i = 0; i < rejections.Length; i++) rejections[i] = cursor.Rejections((TraversalRejection)i);
        }
    }
}

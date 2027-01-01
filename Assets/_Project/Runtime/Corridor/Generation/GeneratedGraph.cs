using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using static SphereCorridor.Corridor.Generation.SegmentLayoutProfile;

namespace SphereCorridor.Corridor.Generation
{
    /// <summary>A baked approach to a shared join. The unused opening is scenery with a closed barrier.</summary>
    public sealed class JoinVariant
    {
        public int Option { get; }
        public LevelEdge Arrival { get; }
        public string Id { get; }
        public ForkAction Enter { get; }
        public JoinAction Return { get; }
        public bool FadeUpperDeck => Enter == ForkAction.Descend;
        public int ClearExitMetres { get; }
        public JunctionGeometry Geometry { get; }
        public int RecoveryMetres => (int)(Columns * CellSize) - ClearExitMetres / 2;

        internal JoinVariant(ForkRegion plan, LevelEdge arrival, JunctionTemplate template, int index)
        {
            Arrival = arrival;
            Option = index;
            Id = (plan.Number == 1 ? "" : plan.Join.Id + "_") + template.id + "_return_" + (char)('a' + index);
            ClearExitMetres = template.clearExitMetres;
            Enter = ForkAction.Straight;
            Return = JoinAction.Straight;
            if (index == 0)
            {
                if (template.kind == ForkKind.Drop) Enter = ForkAction.JumpAcross;
                Geometry = new JunctionGeometry(plan, this);
                return;
            }
            switch (template.kind)
            {
                case ForkKind.Split:
                    Enter = ForkAction.Diagonal;
                    Return = JoinAction.Merge;
                    break;
                case ForkKind.Drop:
                    Enter = ForkAction.Descend;
                    Return = JoinAction.Climb;
                    break;
                case ForkKind.RaisedDeck:
                    Enter = ForkAction.JumpUp;
                    Return = JoinAction.Descend;
                    break;
                case ForkKind.WallDoor:
                    Enter = template.door == DoorPassage.Open ? ForkAction.ThroughDoor : ForkAction.Transfer;
                    Return = JoinAction.ReturnDoor;
                    break;
            }
            Geometry = new JunctionGeometry(plan, this);
        }
    }

    /// <summary>A single legal itinerary, including both bays and any shared arenas.</summary>
    public sealed class GraphPath
    {
        public IReadOnlyList<LevelNode> Nodes { get; }
        public JoinVariant Variant { get; }
        public long Ordinary { get; }
        public long Unspent { get; }
        public long Overrun { get; }
        public long Placed => Ordinary - Unspent + Overrun;
        public long WithJunctions { get; }

        internal GraphPath(GeneratedGraph plan, int[] choices, int focus)
        {
            var path = new List<LevelNode>();
            var last = new Dictionary<string, int>(StringComparer.Ordinal);
            int index = 0;
            int region = 0;
            if (plan.HasFork) Variant = plan.Regions[focus].Variants[choices[focus]];
            var node = plan.Graph.Start;
            while (true)
            {
                path.Add(node);
                var segment = node.Ordinary;
                if (segment != null)
                {
                    if (segment.Passage[0] != Lanes / 2 - 1 || segment.Passage[Columns - 1] != Lanes / 2 - 1)
                        throw new InvalidOperationException($"Unsafe connector at {node.Id}.");
                    foreach (var item in segment.Placements)
                    {
                        if (last.TryGetValue(item.Rule.Id, out int seen) && seen != index &&
                            index - seen <= item.Rule.CooldownSegments)
                            throw new InvalidOperationException($"Cooldown at {node.Id}: {item.Rule.Id}.");
                        last[item.Rule.Id] = index;
                    }
                    Ordinary += segment.Budget;
                    Unspent += segment.Remaining;
                    Overrun += segment.Overrun;
                    index++;
                }
                if (node == plan.Graph.Finish) break;
                var exits = plan.Graph.Exits(node);
                var edge = exits[exits.Count == 1 ? 0 : choices[region++]];
                node = edge.To;
            }
            Nodes = path.AsReadOnly();
            WithJunctions = Ordinary + plan.ExtraRisk;
        }
    }

    /// <summary>Immutable junction graph shared by Level Preview and gameplay. The v1 spine keeps its own identity.</summary>
    public sealed class GeneratedGraph
    {
        public GeneratedLevel Main { get; }
        public LevelGraph Graph { get; }
        public RoadShape Bend { get; }
        public IReadOnlyList<ForkRegion> Regions { get; }
        // Preview the first choice with subsequent regions on their main branch.
        public IReadOnlyList<GraphPath> Paths { get; }
        private ForkRegion Head => Regions.Count == 0 ? null : Regions[0];
        public IReadOnlyList<LevelNode> Alternative => Head?.Branches[1] ?? Array.Empty<LevelNode>();
        public int First => Head?.First ?? 0;
        public int MainLength => Head?.MainLength ?? 0;
        public int ForkRisk => Head?.ForkRisk ?? 0;
        public int JoinRisk => Head?.JoinRisk ?? 0;
        public long ExtraRisk { get; }
        public long UniqueRisk { get; }
        public long UniqueSpent { get; }
        public string TemplateId => Head?.TemplateId ?? "";
        public ForkKind? Kind => Head?.Kind;
        public int Side => Head?.Side ?? 0;
        public int DecisionMetres => Head?.DecisionMetres ?? 0;
        public int LipMillimetres => Head?.LipMillimetres ?? 0;
        public string ProfileHash { get; }
        public string GraphHash { get; }
        public bool HasFork => Kind.HasValue;

        public static GeneratedGraph Generate(LevelGenerationProfile profile, SegmentLayoutProfile layout,
            TraversalProfile traversal, JunctionProfile junctions, int level, int tier, int seed, int inspect = 0)
        {
            if (traversal == null || junctions == null)
                throw new ArgumentException("G2 richiede manovre e un profilo di raccordi.");
            var plan = profile.Plan(level, tier, seed);
            var main = new GeneratedLevel(profile, layout, traversal, plan, inspect, junctions.PickBend(plan));
            return new GeneratedGraph(main, layout, traversal, junctions);
        }

        internal GeneratedGraph(GeneratedLevel main, SegmentLayoutProfile layout,
            TraversalProfile traversal, JunctionProfile profile)
        {
            Main = main;
            ProfileHash = profile.Fingerprint();
            var regions = new List<ForkRegion>();
            var plan = main.Plan;
            foreach (var slot in Schedule(plan, traversal, profile))
            {
                var region = new ForkRegion(main, layout, traversal, profile, slot.template,
                    slot.first, regions.Count + 1, slot.count);
                regions.Add(region);
                ExtraRisk += (long)region.ForkRisk + region.JoinRisk;
            }
            Regions = regions.AsReadOnly();
            Bend = main.Bend;
            Graph = HasFork ? new LevelGraph(main.Graph, Regions) : main.Graph;
            foreach (var area in regions) area.Bind(Graph);
            UniqueRisk = Graph.Nodes.Sum(n => (long)n.OrdinaryBudget) + ExtraRisk;
            UniqueSpent = Graph.Nodes.Sum(n => (long)(n.Ordinary?.Spent ?? 0)) + ExtraRisk;
            var paths = new GraphPath[Head?.Branches.Count ?? 1];
            for (int i = 0; i < paths.Length; i++)
            {
                var choices = new int[regions.Count];
                if (HasFork) choices[0] = i;
                paths[i] = new GraphPath(this, choices, 0);
            }
            Paths = Array.AsReadOnly(paths);
            GraphHash = LevelFingerprint.Hash(WriteGraph);
        }

        // The manifest and the active graph use exactly the same topology draws.
        internal static IEnumerable<(int first, JunctionTemplate template, int count)> Schedule(
            LevelBudgetPlan plan, TraversalProfile traversal, JunctionProfile profile)
        {
            if (profile.SkipForks(plan)) yield break;
            int limit = Math.Min(profile.RegionLimit(plan.Level), plan.Stage?.MaxRegions ?? int.MaxValue);
            if (limit == 0 || profile.Pick(plan, traversal) == null) yield break;
            int channel = 0;
            foreach (int first in FindIntervals(plan, profile.MainLength, limit))
            {
                var template = profile.Pick(plan, traversal, channel);
                int count = template.kind != ForkKind.Split ? 2 :
                    Math.Min(profile.ExitCount(plan, 10006 + channel), plan.Stage?.MaxExits ?? 6);
                yield return (first, template, count);
                channel += 100;
            }
        }

        // One ordinary segment before and after the region, including around any intermediate arena.
        private static IEnumerable<int> FindIntervals(LevelBudgetPlan plan, int size, int limit)
        {
            var starts = new List<int>();
            int mid = plan.MidBossAfter;
            for (int i = 1; i + size < plan.Budgets.Count; i++)
                if (mid == 0 || i + size < mid || i > mid) starts.Add(i);
            if (starts.Count == 0) throw new InvalidOperationException("Nessuno spazio fra baie e arene per il bivio.");
            // Leave enough unchanged ordinary cells to isolate every pair of alternative rolls.
            int gap = Math.Max(1, plan.Rules.Select(rule => rule.CooldownSegments).DefaultIfEmpty().Max());
            int stride = size + Math.Min(4096, gap);
            var latest = new List<int>();
            for (int i = starts.Count - 1; i >= 0 && latest.Count < limit; --i)
                if (latest.Count == 0 || starts[i] + stride <= latest[latest.Count - 1]) latest.Add(starts[i]);
            var random = plan.Stream(10001);
            int min = 1;
            for (int k = latest.Count - 1; k >= 0; k--)
            {
                var available = starts.FindAll(x => x >= min && x <= latest[k]);
                int first = available[random.Next(available.Count)];
                yield return first;
                min = first + stride;
            }
        }

        internal static int FindLength(GeneratedLevel main, int first, int size, IReadOnlyList<int> deltas, int salt)
        {
            // A shorter B must not bring two existing common hazards inside their cooldown.
            var last = new Dictionary<string, int>(StringComparer.Ordinal);
            int minimum = 1;
            foreach (var segment in main.Segments)
            {
                int i = segment.Index;
                if (i >= first && i < first + size) continue;
                foreach (var h in segment.Placements)
                {
                    if (i < first) last[h.Rule.Id] = i;
                    else if (last.TryGetValue(h.Rule.Id, out int seen))
                        minimum = Math.Max(minimum, h.Rule.CooldownSegments - (i - size - seen) + 1);
                }
            }
            var options = new List<int>();
            foreach (int d in deltas)
                if (size + d >= minimum && size + d <= 4096) options.Add(size + d);
            if (options.Count == 0) throw new InvalidOperationException("Nessuna lunghezza alternativa valida.");
            return options[main.Plan.Stream(10002 + salt).Next(options.Count)];
        }

        public JoinVariant ResolveArrival(LevelEdge incoming)
        {
            foreach (var region in Regions)
                foreach (var variant in region.Variants)
                    if (variant.Arrival == incoming) return variant;
            throw new ArgumentException("Unknown Join arrival.", nameof(incoming));
        }

        private void WriteGraph(BinaryWriter w)
        {
            w.Write("SC/graph/4"); w.Write(JunctionGeometry.Revision); w.Write(Main.RunHash); w.Write(ProfileHash); w.Write(TemplateId);
            w.Write(First); w.Write(MainLength); w.Write(Side); w.Write(ForkRisk); w.Write(JoinRisk);
            w.Write(Graph.Edges.Count);
            foreach (var edge in Graph.Edges) w.Write(edge.Id);
            foreach (var region in Regions)
            {
                w.Write(region.TemplateId); w.Write(region.First); w.Write(region.Side);
                w.Write(region.ForkRisk); w.Write(region.JoinRisk); w.Write(region.Branches.Count);
            }
            foreach (var v in Regions.SelectMany(region => region.Variants))
            {
                w.Write(v.Id); w.Write(v.Arrival.Id); w.Write((int)v.Enter); w.Write((int)v.Return);
                w.Write(v.ClearExitMetres); w.Write(v.RecoveryMetres);
            }
            foreach (var node in Regions.SelectMany(area => area.Branches.Skip(1)).SelectMany(branch => branch))
            {
                var s = GeneratedLevel.Capture(node.Ordinary);
                w.Write(node.Id); w.Write(s.budget); w.Write(s.remaining); w.Write(s.action);
                w.Write(s.actionColumn); w.Write(s.shots);
                foreach (int lane in s.passage) w.Write(lane);
                w.Write(s.anchors.Length);
                foreach (var h in s.anchors)
                {
                    w.Write(h.id); w.Write(h.layer); w.Write(h.x); w.Write(h.lane);
                    w.Write(h.turns); w.Write(h.width); w.Write(h.length); w.Write(h.cost);
                }
            }
        }
    }
}

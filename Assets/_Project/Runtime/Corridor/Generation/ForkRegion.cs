using System;
using System.Collections.Generic;
using System.Linq;

namespace SphereCorridor.Corridor.Generation
{
    /// <summary>A single decision on the common spine. No branch contains another fork.</summary>
    public sealed class ForkRegion
    {
        public int Number { get; }
        public LevelNode Fork { get; }
        public LevelNode Join { get; }
        public int First { get; }
        public int MainLength => Branches[0].Count;
        public int MinimumLevel { get; }
        public int Weight { get; }
        public int ForkRisk { get; }
        public int JoinRisk { get; }
        public string TemplateId => Fork.SegmentId;
        public ForkKind Kind { get; }
        public int Side { get; }
        public int DecisionMetres { get; }
        public int LipMillimetres { get; }
        public IReadOnlyList<IReadOnlyList<LevelNode>> Branches { get; }
        public IReadOnlyList<JoinVariant> Variants { get; private set; }
        private JunctionTemplate template;

        internal ForkRegion(GeneratedLevel main, SegmentLayoutProfile layout, TraversalProfile traversal,
            JunctionProfile profile, JunctionTemplate definition, int first, int number, int count)
        {
            Number = number;
            First = first;
            template = definition;
            var plan = main.Plan;
            Kind = template.kind;
            MinimumLevel = template.minimumLevel;
            Weight = template.weight;
            int channel = (number - 1) * 100;
            Side = Kind == ForkKind.Split || Kind == ForkKind.WallDoor ?
                plan.Stream(10005 + channel).Next(2) * 2 - 1 : 0;
            DecisionMetres = template.decisionMetres;
            LipMillimetres = template.lipMillimetres;
            ForkRisk = template.Cost(template.forkBase, plan.Level);
            JoinRisk = template.Cost(template.joinBase, plan.Level);
            Fork = new LevelNode($"F{number:D2}", LevelNodeKind.Fork, template.id);
            Join = new LevelNode($"J{number:D2}", LevelNodeKind.Join, template.id + "_return");
            int size = profile.MainLength;
            var branches = new List<IReadOnlyList<LevelNode>>
            {
                main.Graph.Nodes.Where(n => n.Ordinary != null).Skip(first).Take(size).ToList().AsReadOnly()
            };
            for (int option = 1; option < count; ++option)
            {
                int salt = channel + (option - 1) * 10;
                int length = GeneratedGraph.FindLength(main, first, size, profile.Deltas, salt);
                var budget = new LevelBudgetPlan(main, first, size, length, salt);
                var cursor = new SegmentComposer(budget, layout, traversal);
                var nodes = new List<LevelNode>(length);
                string prefix = number == 1 ? "branch" : $"branch_{number:D2}";
                while (cursor.NextSegment())
                {
                    while (cursor.TryPlace(out _)) { }
                    var segment = cursor.Snapshot($"{prefix}_{(char)('a' + option)}_{cursor.Index + 1:D3}");
                    nodes.Add(new LevelNode($"{Fork.Id}_{(char)('A' + option)}_{segment.Index + 1:D3}",
                        LevelNodeKind.Traversal, segment.SegmentId, segment));
                }
                branches.Add(nodes.AsReadOnly());
            }
            Branches = branches.AsReadOnly();
        }

        internal void Bind(LevelGraph graph)
        {
            if (Variants != null) throw new InvalidOperationException("Already bound.");
            var variants = new List<JoinVariant>();
            foreach (var branch in Branches)
            {
                var arrival = graph.Exits(branch[branch.Count - 1]).Single();
                if (arrival.To != Join) throw new InvalidOperationException("Broken return.");
                variants.Add(new JoinVariant(this, arrival, template, variants.Count));
            }
            Variants = variants.AsReadOnly();
            template = null;
        }
    }
}

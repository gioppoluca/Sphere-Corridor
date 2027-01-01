using System;
using SphereCorridor.Corridor.Grid;
using static SphereCorridor.Corridor.Generation.SegmentLayoutProfile;

namespace SphereCorridor.Corridor.Generation
{
    /// <summary>One immutable projection of a precomputed course. Attempts own the route choice.</summary>
    public sealed class GeneratedRoute
    {
        public GeneratedLevel Level { get; }
        public RoadShape Bend => Level.Bend;
        public int BendIndex => Bend == null ? -1 : Count - (Level.Plan.FinalBoss ? 3 : 2);
        public LevelGraph Graph => Branches?.Graph ?? Level.Graph;
        public GeneratedGraph Branches { get; }
        public string Identity => Branches?.GraphHash ?? Level.RunHash;
        public int PathIndex { get; }
        public GraphPath Path { get; }
        public int RegionIndex { get; }
        public ForkRegion Region => Branches?.Regions[RegionIndex];
        public bool HasNext => Branches != null && RegionIndex + 1 < Branches.Regions.Count;
        private readonly int[] choices;
        public string History(bool pending) => choices == null ? "" : new string(Array.ConvertAll(
            new ArraySegment<int>(choices, 0, RegionIndex + (pending ? 0 : 1)).ToArray(), v => (char)('A' + v)));
        private readonly LevelEdge[] arrivals;
        public int Count => arrivals.Length + 1;
        public float TravelDistance => (Count - 1) * Columns * CellSize;
        private readonly SegmentLayoutProfile layout;

        internal GeneratedRoute(GeneratedLevel level, SegmentLayoutProfile layout)
        {
            Level = level ?? throw new ArgumentNullException(nameof(level));
            if (!level.ChecksTraversal || layout == null)
                throw new InvalidOperationException("Gameplay requires a validated traversal and a grid.");
            this.layout = layout;
            arrivals = new LevelEdge[Graph.Nodes.Count - 1];
            var current = Graph.Start;
            for (int i = 0; i < arrivals.Length; i++)
            {
                if (!Graph.TryGetExit(current, out var edge))
                    throw new InvalidOperationException($"Missing exit from {current.Id}.");
                arrivals[i] = edge;
                current = edge.To;
            }
            if (current != Graph.Finish)
                throw new InvalidOperationException("The route does not reach the finish.");
        }

        internal GeneratedRoute(GeneratedGraph graph, SegmentLayoutProfile layout, int choice, int focus = 0, int[] previous = null)
        {
            if (!graph.HasFork || (uint)choice >= (uint)graph.Regions[focus].Branches.Count)
                throw new ArgumentException("Invalid junction choice.");
            this.layout = layout;
            Level = graph.Main;
            Branches = graph;
            RegionIndex = focus;
            choices = previous == null ? new int[graph.Regions.Count] : (int[])previous.Clone();
            choices[focus] = choice;
            PathIndex = choice;
            Path = focus == 0 ? graph.Paths[choice] : new GraphPath(graph, choices, focus);
            int next = 0;
            arrivals = new LevelEdge[Path.Nodes.Count - 1];
            for (int i = 0; i < arrivals.Length; i++)
            {
                var links = Graph.Exits(Path.Nodes[i]);
                var edge = links[links.Count == 1 ? 0 : choices[next++]];
                if (edge.To != Path.Nodes[i + 1]) throw new InvalidOperationException("Broken path.");
                arrivals[i] = edge;
            }
        }

        internal GeneratedRoute Select(int index) =>
            index == PathIndex ? this : new GeneratedRoute(Branches, layout, index, RegionIndex, choices);

        public GeneratedRoute Advance() => HasNext ?
            new GeneratedRoute(Branches, layout, 0, RegionIndex + 1, choices) :
            throw new InvalidOperationException("No further fork.");

        internal GeneratedRoute Restart() => Branches == null ? this : new GeneratedRoute(Branches, layout, 0);

        public bool IsJunction(int index) => (uint)index < (uint)Count &&
            (NodeAt(index).Kind == LevelNodeKind.Fork || NodeAt(index).Kind == LevelNodeKind.Join ||
             NodeAt(index).Kind == LevelNodeKind.Bend);

        /// <summary>The start has no incoming edge. Other slots retain their exact approach.</summary>
        public LevelEdge ArrivalAt(int index)
        {
            if ((uint)index >= (uint)Count) throw new ArgumentOutOfRangeException(nameof(index));
            return index == 0 ? null : arrivals[index - 1];
        }

        public LevelNode NodeAt(int index) => ArrivalAt(index)?.To ?? Graph.Start;
        public bool IsArena(int index) => (uint)index < (uint)Count && NodeAt(index).IsArena;
        public ComposedSegment Ordinary(int index) => NodeAt(index).Ordinary;
        public string Id(int index) => NodeAt(index).Kind == LevelNodeKind.Join
            ? Branches.ResolveArrival(ArrivalAt(index)).Id : NodeAt(index).SegmentId;

        /// <summary>Called only for a live interior slot. The segment instance owns the returned asset.</summary>
        public SegmentBlueprintDefinition CreateBlueprint(int index)
        {
            var segment = Ordinary(index);
            if (segment != null) return segment.CreateBlueprint();
            if (!IsArena(index) && !IsJunction(index)) throw new ArgumentException("The terminal bays have their own blueprints.");
            // The streamed encounter owns its gates and guardian. Keep the deck clear for recovery.
            return ComposedSegment.CreateEmpty(layout, Id(index));
        }
    }
}

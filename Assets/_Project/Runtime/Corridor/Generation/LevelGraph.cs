using System;
using System.Collections.Generic;

namespace SphereCorridor.Corridor.Generation
{
    public enum LevelNodeKind { Start, Traversal, MidArena, FinalArena, Finish, Fork, Join, Bend }

    /// <summary>One occurrence in a level. SegmentId selects content, Id identifies this occurrence.</summary>
    public sealed class LevelNode
    {
        public string Id { get; }
        public string SegmentId { get; }
        public LevelNodeKind Kind { get; }
        public ComposedSegment Ordinary { get; }
        public int OrdinaryBudget => Ordinary?.Budget ?? 0;
        public bool IsArena => Kind == LevelNodeKind.MidArena || Kind == LevelNodeKind.FinalArena;

        internal LevelNode(string id, LevelNodeKind kind, string segmentId, ComposedSegment ordinary = null)
        {
            Id = id;
            Kind = kind;
            SegmentId = segmentId;
            Ordinary = ordinary;
        }
    }

    /// <summary>Arrival identity belongs to a connection, independently of the destination node.</summary>
    public sealed class LevelEdge
    {
        public string Id { get; }
        public LevelNode From { get; }
        public LevelNode To { get; }

        internal LevelEdge(LevelNode from, LevelNode to)
        {
            From = from;
            To = to;
            Id = from.Id + ">" + to.Id;
        }
    }

    /// <summary>A finite directed graph. A fork needs an explicit choice, never an implicit successor.</summary>
    public sealed class LevelGraph
    {
        private readonly Dictionary<LevelNode, IReadOnlyList<LevelEdge>> exits =
            new Dictionary<LevelNode, IReadOnlyList<LevelEdge>>();
        public IReadOnlyList<LevelNode> Nodes { get; }
        public IReadOnlyList<LevelEdge> Edges { get; }
        public LevelNode Start { get; }
        public LevelNode Finish { get; }

        internal LevelGraph(GeneratedLevel level)
        {
            var plan = level.Plan;
            var nodes = new List<LevelNode>(plan.SegmentCount);
            Start = new LevelNode("start", LevelNodeKind.Start, level.StartId);
            Finish = new LevelNode("finish", LevelNodeKind.Finish, level.FinishId);
            nodes.Add(Start);
            foreach (var segment in level.Segments)
            {
                nodes.Add(new LevelNode(segment.SegmentId, segment.Shape == null ? LevelNodeKind.Traversal :
                    LevelNodeKind.Bend, segment.SegmentId, segment));
                if (segment.Index + 1 == plan.MidBossAfter)
                    nodes.Add(new LevelNode("mid_arena", LevelNodeKind.MidArena, "mid_arena"));
            }
            if (plan.FinalBoss)
                nodes.Add(new LevelNode("final_arena", LevelNodeKind.FinalArena, "final_arena"));
            nodes.Add(Finish);
            if (nodes.Count != plan.SegmentCount)
                throw new InvalidOperationException("The graph does not cover the planned course.");

            var edges = new LevelEdge[nodes.Count - 1];
            for (int i = 0; i < edges.Length; i++)
                edges[i] = new LevelEdge(nodes[i], nodes[i + 1]);
            Nodes = nodes.AsReadOnly();
            Edges = Array.AsReadOnly(edges);
            IndexExits();
        }

        // Intervals are disjoint. Only the common spine can open a new region.
        internal LevelGraph(LevelGraph source, IReadOnlyList<ForkRegion> regions)
        {
            Start = source.Start;
            Finish = source.Finish;
            var nodes = new List<LevelNode> { Start };
            var edges = new List<LevelEdge>();
            int next = 0;
            for (int i = 1; i < source.Nodes.Count; i++)
            {
                var node = source.Nodes[i];
                var previous = nodes[nodes.Count - 1];
                if (next == regions.Count || node.Ordinary?.Index != regions[next].First)
                {
                    nodes.Add(node);
                    edges.Add(new LevelEdge(previous, node));
                    continue;
                }
                var region = regions[next++];
                nodes.Add(region.Fork);
                edges.Add(new LevelEdge(previous, region.Fork));
                foreach (var branch in region.Branches)
                {
                    previous = region.Fork;
                    foreach (var step in branch)
                    {
                        nodes.Add(step);
                        edges.Add(new LevelEdge(previous, step));
                        previous = step;
                    }
                    edges.Add(new LevelEdge(previous, region.Join));
                }
                nodes.Add(region.Join);
                i += region.MainLength - 1;
            }
            if (next != regions.Count) throw new InvalidOperationException("Overlapping junctions.");
            Nodes = nodes.AsReadOnly();
            Edges = edges.AsReadOnly();
            IndexExits();
        }

        private void IndexExits()
        {
            var order = new Dictionary<LevelNode, int>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var arrivals = new Dictionary<LevelNode, int>();
            var links = new Dictionary<LevelNode, List<LevelEdge>>();
            for (int i = 0; i < Nodes.Count; i++)
            {
                var node = Nodes[i];
                if (!ids.Add(node.Id)) throw new InvalidOperationException("Duplicate node ID.");
                order.Add(node, i);
                arrivals.Add(node, 0);
                links.Add(node, new List<LevelEdge>(1));
            }
            foreach (var edge in Edges)
            {
                if (order[edge.From] >= order[edge.To] || !ids.Add(edge.Id))
                    throw new InvalidOperationException("Invalid graph order or duplicate edge.");
                links[edge.From].Add(edge);
                arrivals[edge.To]++;
            }
            foreach (var node in Nodes)
            {
                int incoming = arrivals[node], outgoing = links[node].Count;
                if ((node.Kind == LevelNodeKind.Join ? incoming < 2 || incoming > 6 : incoming != (node == Start ? 0 : 1)) ||
                    (node.Kind == LevelNodeKind.Fork ? outgoing < 2 || outgoing > 6 : outgoing != (node == Finish ? 0 : 1)))
                    throw new InvalidOperationException($"Invalid connections at {node.Id}.");
                exits.Add(node, links[node].AsReadOnly());
            }
        }

        public IReadOnlyList<LevelEdge> Exits(LevelNode node) => exits[node];

        public bool TryGetExit(LevelNode node, out LevelEdge edge)
        {
            edge = exits.TryGetValue(node, out var links) && links.Count == 1 ? links[0] : null;
            return edge != null;
        }
    }
}

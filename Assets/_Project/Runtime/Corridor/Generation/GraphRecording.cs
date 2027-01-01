using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace SphereCorridor.Corridor.Generation
{
    /// <summary>Version 4 records the complete graph. Revalidate it before selecting a playable route.</summary>
    public static class GraphRecording
    {
        public const int FormatVersion = 4;

        [Serializable]
        private sealed class Header { public int format; }

        [Serializable]
        private sealed class Record
        {
            public int format;
            public GeneratedLevel.Record main;
            public string graphHash, profileHash, template;
            public int geometryVersion, first, mainCount, side, decisionMetres, lipMillimetres, forkRisk, joinRisk;
            public string[] nodes, edges;
            public GeneratedLevel.Segment[] alternative;
            public Return[] variants;
            public Area[] regions;
            public Curve bend;
        }

        [Serializable]
        private sealed class Curve
        {
            public string shapeId;
            public int version;
            public bool mirror;
            public int[] controlPoints;
        }

        [Serializable]
        private sealed class Area
        {
            public string id, template;
            public int first, side, forkRisk, joinRisk, decisionMetres, lipMillimetres;
            public int[] lengths;
        }

        [Serializable]
        private sealed class Return
        {
            public string id, arrival, enter, merge;
            public int clearExitMetres, recoveryMetres;
            public bool fadeUpperDeck, closedOtherEntrance, oneWayLanding;
            public int dividerMm, gapMm;
            public int[] forkSections, joinSections;
        }

        // Flatten each section as x, y, z, width. JsonUtility does not support jagged arrays.
        private static int[] Sections(System.Collections.Generic.IReadOnlyList<DeckSection> deck) =>
            deck.SelectMany(s => new[] { s.X, s.Y, s.Z, s.Width }).ToArray();

        private static Record Capture(GeneratedGraph plan) => new Record
        {
            format = FormatVersion, geometryVersion = JunctionGeometry.Revision, main = plan.Main.Recording, graphHash = plan.GraphHash,
            profileHash = plan.ProfileHash, template = plan.TemplateId, first = plan.First,
            mainCount = plan.MainLength, side = plan.Side, decisionMetres = plan.DecisionMetres,
            lipMillimetres = plan.LipMillimetres, forkRisk = plan.ForkRisk, joinRisk = plan.JoinRisk,
            nodes = plan.Graph.Nodes.Select(n => n.Id).ToArray(),
            edges = plan.Graph.Edges.Select(e => e.Id).ToArray(),
            bend = plan.Bend == null ? null : new Curve
            {
                shapeId = plan.Bend.ShapeId, version = RoadShape.ShapeVersion, mirror = plan.Bend.Mirror,
                controlPoints = Sections(plan.Bend.ControlPoints)
            },
            regions = plan.Regions.Select(r => new Area
            {
                id = r.Fork.Id, template = r.TemplateId, first = r.First, side = r.Side, forkRisk = r.ForkRisk,
                joinRisk = r.JoinRisk, decisionMetres = r.DecisionMetres, lipMillimetres = r.LipMillimetres,
                lengths = r.Branches.Select(b => b.Count).ToArray()
            }).ToArray(),
            alternative = plan.Regions.SelectMany(r => r.Branches.Skip(1)).SelectMany(b => b).Select(n => GeneratedLevel.Capture(n.Ordinary)).ToArray(),
            variants = plan.Regions.SelectMany(r => r.Variants).Select(v => new Return
            {
                id = v.Id, arrival = v.Arrival.Id,
                enter = v.Enter.ToString(), merge = v.Return.ToString(),
                clearExitMetres = v.ClearExitMetres, recoveryMetres = v.RecoveryMetres,
                fadeUpperDeck = v.FadeUpperDeck,
                closedOtherEntrance = v.Geometry.ClosedOtherEntrance,
                oneWayLanding = v.Geometry.OneWayLanding,
                dividerMm = v.Geometry.DividerMillimetres, gapMm = v.Geometry.JumpGapMillimetres,
                forkSections = Sections(v.Geometry.Fork), joinSections = Sections(v.Geometry.Join)
            }).ToArray()
        };

        private static void CheckSize(string json)
        {
            if (string.IsNullOrWhiteSpace(json) || Encoding.UTF8.GetByteCount(json) > GeneratedLevel.MaxFileBytes)
                throw new InvalidDataException("Registrazione vuota o superiore a 16 MiB.");
        }

        public static string ToJson(GeneratedGraph plan)
        {
            if (plan.Main.Plan.Stage != null) throw new InvalidOperationException("Esportare il piano della campagna.");
            string json = JsonUtility.ToJson(Capture(plan));
            CheckSize(json);
            return json;
        }

        public static int Version(string json)
        {
            CheckSize(json);
            return JsonUtility.FromJson<Header>(json)?.format ?? 0;
        }

        public static GeneratedGraph Load(string json, LevelGenerationProfile profile, SegmentLayoutProfile layout,
            TraversalProfile traversal, JunctionProfile junctions, int inspect = 0)
        {
            CheckSize(json);
            Record saved;
            try { saved = JsonUtility.FromJson<Record>(json); }
            catch (ArgumentException ex) { throw new InvalidDataException("JSON del grafo non leggibile.", ex); }
            if (saved?.format != FormatVersion || saved.main == null || saved.main.format != GeneratedLevel.FormatVersion ||
                saved.main.segments == null || saved.main.segments.Length < 1 || saved.main.segments.Length > 4096 ||
                saved.alternative == null || saved.alternative.Length > 4096 * 5 * 64 || saved.nodes == null ||
                saved.nodes.Length > 1400000 || saved.edges == null || saved.variants == null || saved.variants.Length > 384)
                throw new InvalidDataException("Struttura del grafo non valida.");
            if (junctions == null || saved.profileHash != junctions.Fingerprint())
                throw new InvalidDataException("Il profilo dei raccordi è diverso.");
            var main = saved.main;
            var expected = GeneratedGraph.Generate(profile, layout, traversal, junctions,
                main.level, main.tier, main.seed, inspect);
            if (!string.Equals(JsonUtility.ToJson(saved), ToJson(expected), StringComparison.Ordinal))
                throw new InvalidDataException("Il grafo rigenerato differisce dalla registrazione.");
            return expected;
        }
    }
}

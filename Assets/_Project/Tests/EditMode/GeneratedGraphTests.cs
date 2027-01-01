using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SphereCorridor.Corridor.Generation;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SphereCorridor.Tests.EditMode
{
    public sealed class GeneratedGraphTests
    {
        private const string Root = "Assets/_Project/Definitions/Generation/";
        private LevelGenerationProfile profile;
        private SegmentLayoutProfile layout;
        private TraversalProfile traversal;
        private JunctionProfile junctions;

        [SetUp]
        public void SetUp()
        {
            profile = Object.Instantiate(AssetDatabase.LoadAssetAtPath<LevelGenerationProfile>(Root + "StandardLevel.asset"));
            layout = AssetDatabase.LoadAssetAtPath<SegmentLayoutProfile>(Root + "StandardLayout.asset");
            traversal = AssetDatabase.LoadAssetAtPath<TraversalProfile>(Root + "StandardTraversal.asset");
            junctions = Object.Instantiate(AssetDatabase.LoadAssetAtPath<JunctionProfile>(Root + "StandardJunctions.asset"));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(profile);
            Object.DestroyImmediate(junctions);
        }

        private GeneratedGraph Make(int seed = 2202, int level = 10) =>
            GeneratedGraph.Generate(profile, layout, traversal, junctions, level, 1, seed);

        private GeneratedGraph Load(string json) => GraphRecording.Load(json, profile, layout, traversal, junctions);

        [Test]
        public void SinglePathBelowThresholdHasStandaloneAndGraphRepresentations()
        {
            var g = Make(2201, 5);
            Assert.That(g.HasFork, Is.False);
            Assert.That(g.Graph, Is.SameAs(g.Main.Graph));
            Assert.That(g.ExtraRisk, Is.Zero);
            Assert.That(Load(GraphRecording.ToJson(g)).Paths.Count, Is.EqualTo(1));
            Assert.That(GeneratedLevel.Load(g.Main.ToJson(), profile, layout, traversal).RunHash, Is.EqualTo(g.Main.RunHash));
            Assert.Throws<InvalidDataException>(() => GeneratedLevel.Load(GraphRecording.ToJson(g), profile, layout, traversal));
        }

        [Test]
        public void FourAndSevenShareOneTailAndOneBoss()
        {
            var g = Make();
            Assert.That(g.First, Is.EqualTo(4));
            Assert.That(g.MainLength, Is.EqualTo(4));
            Assert.That(g.Alternative.Count, Is.EqualTo(7));
            Assert.That(g.Paths[0].Ordinary, Is.EqualTo(105));
            Assert.That(g.Paths[1].Ordinary, Is.EqualTo(129));
            Assert.That(g.UniqueRisk, Is.EqualTo(162));
            var fork = g.Graph.Nodes.Single(n => n.Kind == LevelNodeKind.Fork);
            Assert.That(g.Graph.Exits(fork).Count, Is.EqualTo(2));
            Assert.That(g.Graph.TryGetExit(fork, out _), Is.False);
            foreach (var path in g.Paths)
            {
                Assert.That(path.Nodes.Count(n => n.IsArena), Is.EqualTo(1));
                Assert.That(path.Nodes.Last(), Is.SameAs(g.Graph.Finish));
                Assert.That(g.ResolveArrival(path.Variant.Arrival), Is.SameAs(path.Variant));
                Assert.That(path.Nodes.Select(n => n.SegmentId).Distinct().Count(), Is.EqualTo(path.Nodes.Count));
            }
            Assert.That(g.Paths[0].Variant.Arrival.To, Is.SameAs(g.Paths[1].Variant.Arrival.To));
            Assert.Throws<ArgumentException>(() => g.ResolveArrival(Make().Paths[0].Variant.Arrival));
        }

        [Test]
        public void ShorterRouteKeepsMainAndOwnsItsBlueprint()
        {
            JsonUtility.FromJsonOverwrite("{\"alternativeDeltas\":[-2]}", junctions);
            var g = Make();
            Assert.That(g.Paths[1].Ordinary, Is.EqualTo(88));
            Assert.That(g.UniqueRisk, Is.EqualTo(121));
            var grid = g.Alternative[0].Ordinary.CreateBlueprint();
            try
            {
                Assert.That(grid.IsValid(out string why), Is.True, why);
                Assert.That(grid.StableId, Is.EqualTo("branch_b_001"));
            }
            finally { Object.DestroyImmediate(grid); }
        }

        [Test]
        public void AllFamiliesHaveSafeClosedReturnsAndSeparateCharges()
        {
            foreach (int seed in new[] { 2201, 2202, 2203, 2207 })
            {
                var g = Make(seed);
                foreach (var path in g.Paths)
                {
                    Assert.That(path.WithJunctions, Is.EqualTo(path.Ordinary + g.ForkRisk + g.JoinRisk));
                    var v = path.Variant;
                    Assert.That(v.ClearExitMetres, Is.GreaterThanOrEqualTo(traversal.StopDistance));
                    Assert.That(v.Geometry.ClosedOtherEntrance, Is.True);
                    Assert.That(v.Geometry.Join.Last().Width, Is.EqualTo(12000));
                    Assert.That(v.Geometry.Join.Last().Y, Is.Zero);
                    Assert.That(v.Geometry.Join.Last().Z, Is.Zero);
                }
            }
            Assert.That(Make(2201).Paths[1].Variant.FadeUpperDeck, Is.True);
            Assert.That(Make(2201).Paths[0].Variant.Enter, Is.EqualTo(ForkAction.JumpAcross));
            Assert.That(Make(2203).Paths[1].Variant.Enter, Is.EqualTo(ForkAction.Diagonal));
            Assert.That(Make(2207).Paths[1].Variant.Geometry.OneWayLanding, Is.True);
            Assert.That(Make().Paths[1].Variant.Enter, Is.EqualTo(ForkAction.ThroughDoor));
        }

        [Test]
        public void EditingOnlyJunctionCostsNeverRerollsMatrices()
        {
            var before = Make();
            JsonUtility.FromJsonOverwrite("{\"templates\":[{\"id\":\"wall_gate\",\"kind\":3,\"door\":0,\"minimumLevel\":6,\"weight\":1,\"decisionMetres\":20,\"clearExitMetres\":14,\"lipMillimetres\":0,\"forkBase\":3,\"joinBase\":1,\"levelsPerPoint\":2,\"maximumRisk\":4}]}", junctions);
            var after = Make();
            Assert.That(after.ForkRisk, Is.EqualTo(4));
            Assert.That(after.JoinRisk, Is.EqualTo(3));
            Assert.That(after.UniqueRisk, Is.EqualTo(before.UniqueRisk + 7));
            Assert.That(after.Main.ToJson(), Is.EqualTo(before.Main.ToJson()));
            Assert.That(after.GraphHash, Is.Not.EqualTo(before.GraphHash));
            Assert.That(after.Alternative.Select(n => n.Ordinary.Remaining),
                Is.EqualTo(before.Alternative.Select(n => n.Ordinary.Remaining)));
            Assert.Throws<InvalidDataException>(() => Load(GraphRecording.ToJson(before)));
        }

        [Test]
        public void RoundTripRejectsEditedEdgesAndJoinRecipes()
        {
            var g = Make();
            string json = GraphRecording.ToJson(g);
            Assert.That(GraphRecording.ToJson(Load(json)), Is.EqualTo(json));
            Assert.Throws<InvalidDataException>(() => Load(json.Replace("J01", "J02")));
            Assert.Throws<InvalidDataException>(() => Load(json.Replace("wall_gate_return_b", "missing")));
            Assert.Throws<InvalidDataException>(() => Load(json.Replace(g.GraphHash, "bad")));
        }

        [Test]
        public void NoLegalAlternativeOrBrakingStripFailsBeforeLaunch()
        {
            JsonUtility.FromJsonOverwrite("{\"alternativeDeltas\":[-4]}", junctions);
            Assert.Throws<InvalidOperationException>(() => Make());
            JsonUtility.FromJsonOverwrite("{\"alternativeDeltas\":[1],\"templates\":[{\"id\":\"short\",\"kind\":0,\"minimumLevel\":1,\"weight\":1,\"decisionMetres\":20,\"clearExitMetres\":4}]}", junctions);
            Assert.Throws<InvalidOperationException>(() => Make());
        }

        [Test]
        public void IndependentRegionsKeepOneSharedSpineAndAllArrivals()
        {
            var graph = Make(2230, 50);
            Assert.That(graph.Regions.Count, Is.EqualTo(3));
            Assert.That(graph.Regions.Select(r => r.Branches.Count), Is.EqualTo(new[] { 6, 6, 2 }));
            int after = 0;
            foreach (var region in graph.Regions)
            {
                Assert.That(region.First, Is.GreaterThan(after));
                after = region.First + region.MainLength;
                Assert.That(graph.Graph.Exits(region.Fork).Count, Is.EqualTo(region.Branches.Count));
                foreach (var branch in region.Branches)
                {
                    Assert.That(branch.All(n => n.Kind == LevelNodeKind.Traversal), Is.True);
                    var edge = graph.Graph.Exits(branch.Last()).Single();
                    Assert.That(edge.To, Is.SameAs(region.Join));
                    Assert.That(graph.ResolveArrival(edge).Arrival, Is.SameAs(edge));
                }
            }
            Assert.That(graph.UniqueRisk, Is.EqualTo(graph.Graph.Nodes.Sum(n => (long)n.OrdinaryBudget) +
                graph.Regions.Sum(r => (long)r.ForkRisk + r.JoinRisk)));
            string json = GraphRecording.ToJson(graph);
            Assert.That(GraphRecording.Version(json), Is.EqualTo(GraphRecording.FormatVersion));
            Assert.That(Load(json).GraphHash, Is.EqualTo(graph.GraphHash));
            Assert.Throws<InvalidDataException>(() => Load(json.Replace("J02", "J07")));
            Assert.Throws<InvalidDataException>(() => Load(json.Replace("s_bend", "wrong_shape")));
        }

        [Test]
        public void BendReusesLastBudgetAndLeavesOtherMatricesUntouched()
        {
            var before = Make(2230, 50);
            JsonUtility.FromJsonOverwrite("{\"bendChancePercent\":0}", junctions);
            var after = Make(2230, 50);
            Assert.That(before.Bend, Is.Not.Null);
            Assert.That(after.Bend, Is.Null);
            Assert.That(before.Main.RunHash, Is.Not.EqualTo(after.Main.RunHash));
            for (int i = 0; i + 1 < before.Main.Segments.Count; i++)
                Assert.That(before.Main.Segments[i].Placements.Select(p => (p.Rule.Id, p.Column, p.Lane)),
                    Is.EqualTo(after.Main.Segments[i].Placements.Select(p => (p.Rule.Id, p.Column, p.Lane))));
            Assert.That(before.Graph.Nodes.Where(n => n.Ordinary != null).Select(n => n.Id),
                Is.EqualTo(after.Graph.Nodes.Where(n => n.Ordinary != null).Select(n => n.Id)));
            Assert.That(before.UniqueRisk, Is.EqualTo(after.UniqueRisk));
            Assert.That(before.Graph.Nodes.Count, Is.EqualTo(after.Graph.Nodes.Count));
            JsonUtility.FromJsonOverwrite("{\"maximumExits\":7}", junctions);
            Assert.Throws<InvalidOperationException>(() => Make(2230, 50));
        }

        [Test]
        public void LinearCurvesCarryRealCostAndRoundTripInBothDirections()
        {
            foreach (int seed in new[] { 158, 15, 211, 91 })
            {
                var graph = Make(seed, 20);
                Assert.That(graph.HasFork, Is.False);
                var segment = graph.Main.Segments.Last();
                Assert.That(segment.Shape, Is.Not.Null);
                Assert.That(segment.Shape.Mirror, Is.EqualTo(seed != 15));
                Assert.That(graph.Graph.Nodes.Single(n => n.Kind == LevelNodeKind.Bend).Ordinary, Is.SameAs(segment));
                Assert.That(segment.Placements.Count, Is.GreaterThan(0));
                Assert.That(segment.Remaining + segment.Placements.Sum(h => h.Rule.Cost), Is.EqualTo(segment.Budget));
                Assert.That(segment.Remaining, Is.GreaterThanOrEqualTo(0));
                Assert.That(segment.CurveSkips, Is.GreaterThan(0));
                Assert.That(segment.Traversal.Action, Is.Not.EqualTo(Crossing.Fire));
                string expected = seed == 158 ? "turret_pulse" : seed == 15 ? "gap" :
                    seed == 211 ? "vespa" : "closing_wall_trap";
                Assert.That(segment.Placements.Any(h => h.Rule.Id == expected), Is.True);
                if (seed == 91) Assert.That(segment.Traversal.Action, Is.EqualTo(Crossing.Wait));
                foreach (var h in segment.Placements)
                {
                    Assert.That(h.Rule.Length, Is.EqualTo(1));
                    Assert.That(h.Rule.Width, Is.EqualTo(1));
                    if (h.IsWall || h.Rule.Id.StartsWith("turret_", StringComparison.Ordinal))
                        Assert.That(segment.Shape.StraightCell(h.Column), Is.True);
                }
                var loaded = Load(GraphRecording.ToJson(graph));
                Assert.That(loaded.GraphHash, Is.EqualTo(graph.GraphHash));
                Assert.That(loaded.Main.Segments.Last().CurveSkips, Is.EqualTo(segment.CurveSkips));
            }
        }

        [Test]
        public void CurvedGuardClearsBothEndsOfTheRingAndRejectsOccludedWarnings()
        {
            foreach (int seed in new[] { 5, 15 })
            {
                var road = Make(seed, 20).Bend;
                float sign = road.Mirror ? -1f : 1f;
                Assert.That(road.ClearSight(13, 0, 10, traversal.Extent), Is.True);
                Assert.That(road.ClearSight(32, 5f * sign, 13, traversal.Extent), Is.False);
                Assert.That(road.ClearSight(3, 0, 10, .15f), Is.False);
                for (int step = 0; step <= 160; ++step)
                {
                    float x = step * .25f;
                    foreach (int side in new[] { -1, 1 })
                    {
                        float z = road.SafeZ(x, side * 99f, traversal.Extent);
                        for (int end = -1; end <= 1; ++end)
                        {
                            var frame = road.Sample(x + traversal.Extent * end);
                            Assert.That(Math.Abs(z - frame.Z) + traversal.Extent, Is.LessThan(frame.Width * .5f));
                        }
                    }
                }
            }
        }

        [Test]
        public void MidAndFinalArenasAreAlwaysShared()
        {
            JsonUtility.FromJsonOverwrite("{\"includeMidBoss\":true}", profile);
            var g = Make();
            foreach (var path in g.Paths)
                Assert.That(path.Nodes.Where(n => n.IsArena), Is.EqualTo(g.Main.Graph.Nodes.Where(n => n.IsArena)));
        }
    }
}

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
    public sealed class GeneratedLevelTests
    {
        private const string Root = "Assets/_Project/Definitions/Generation/";
        private LevelGenerationProfile profile;
        private SegmentLayoutProfile layout;
        private TraversalProfile traversal;

        [SetUp]
        public void SetUp()
        {
            profile = Object.Instantiate(AssetDatabase.LoadAssetAtPath<LevelGenerationProfile>(Root + "StandardLevel.asset"));
            layout = AssetDatabase.LoadAssetAtPath<SegmentLayoutProfile>(Root + "StandardLayout.asset");
            traversal = Object.Instantiate(AssetDatabase.LoadAssetAtPath<TraversalProfile>(Root + "StandardTraversal.asset"));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(profile);
            Object.DestroyImmediate(traversal);
        }

        private GeneratedLevel Generate(int seed = 2201, int inspect = 0) =>
            GeneratedLevel.Generate(profile, layout, traversal, 5, 1, seed, inspect);

        private GeneratedLevel Load(string json) => GeneratedLevel.Load(json, profile, layout, traversal, 1);

        [Test]
        public void RoundTripPreservesAllSegmentsAndAnArenaReservation()
        {
            var original = Generate();
            var replay = Load(original.ToJson(true));
            Assert.That(replay.ToJson(), Is.EqualTo(original.ToJson()));
            Assert.That(replay.Plan.FinalBoss, Is.True);
            Assert.That(replay.Segments.Count, Is.EqualTo(13));
            Assert.That(replay.Plan.SegmentCount, Is.EqualTo(16));
            Assert.That(replay.Segments.Sum(s => s.Budget - s.Remaining) + replay.UnspentRisk +
                replay.Plan.CappedRisk, Is.EqualTo(replay.Plan.TotalRisk));
            foreach (var segment in replay.Segments)
            {
                var blueprint = segment.CreateBlueprint();
                try { Assert.That(blueprint.IsValid(out string why), Is.True, why); }
                finally { Object.DestroyImmediate(blueprint); }
            }
        }

        [Test]
        public void LayoutMatchesTheReferenceAndInspectionDoesNotChangeTheRecording()
        {
            var a = Generate(2201, 1);
            var b = Generate(2201, 13);
            Assert.That(a.LayoutHash, Is.EqualTo("88a41dea78a1470e6571c808a3dde7d3718ba5fc9f1001eaeddc52655a4cc4ac"));
            Assert.That(a.RunHash.Length, Is.EqualTo(64));
            Assert.That(a.ToJson(), Is.EqualTo(b.ToJson()));
            Assert.That(a.Audit.Number, Is.EqualTo(1));
            Assert.That(b.Audit.Number, Is.EqualTo(13));
            Assert.That(b.Segments[0].Placements[0].Column, Is.EqualTo(12));
        }

        [Test]
        public void IdenticalEmptyLayoutsCanBelongToDifferentRuns()
        {
            JsonUtility.FromJsonOverwrite("{\"minimumSegments\":3,\"maximumSegments\":3,\"initialRisk\":0,\"riskPerLevel\":0}", profile);
            var one = Generate(0);
            var two = Generate(-1);
            Assert.That(one.LayoutHash, Is.EqualTo(two.LayoutHash));
            Assert.That(one.RunHash, Is.Not.EqualTo(two.RunHash));
            Assert.That(Load(two.ToJson()).Plan.Seed, Is.EqualTo(-1));
        }

        [Test]
        public void IntermediateAndFinalArenasAreIndependentOfOrdinaryRisk()
        {
            var original = Generate();
            JsonUtility.FromJsonOverwrite("{\"includeMidBoss\":true}", profile);
            var b = Load(Generate().ToJson());
            Assert.That(b.Plan.MidBossAfter, Is.EqualTo(6));
            Assert.That(b.Plan.FinalBoss, Is.True);
            Assert.That(b.Plan.SegmentCount, Is.EqualTo(17));
            Assert.That(b.Plan.TotalRisk, Is.EqualTo(original.Plan.TotalRisk));
            Assert.That(b.LayoutHash, Is.Not.EqualTo(original.LayoutHash));
            Assert.Throws<InvalidDataException>(() => Load(original.ToJson()));
        }

        [Test]
        public void VersionOneReplayRebuildsBothArenaConnectionsWithoutSpendingOrdinaryRisk()
        {
            JsonUtility.FromJsonOverwrite("{\"includeMidBoss\":true}", profile);
            var original = Generate();
            var restored = Load(original.ToJson());
            Assert.That(restored.Graph.Edges.Select(e => e.Id), Is.EqualTo(original.Graph.Edges.Select(e => e.Id)));
            var graph = restored.Graph;
            var mid = graph.Nodes.Single(n => n.Kind == LevelNodeKind.MidArena);
            var final = graph.Nodes.Single(n => n.Kind == LevelNodeKind.FinalArena);
            Assert.That(graph.Edges.Single(e => e.To == mid).From.Ordinary.Index, Is.EqualTo(5));
            Assert.That(graph.Edges.Single(e => e.From == mid).To.Ordinary.Index, Is.EqualTo(6));
            Assert.That(graph.Edges.Single(e => e.From == final).To, Is.SameAs(graph.Finish));
            Assert.That(mid.OrdinaryBudget + final.OrdinaryBudget, Is.Zero);
            Assert.That(graph.Nodes.Count(n => n.IsArena), Is.EqualTo(2));
            Assert.That(restored.ToJson(), Is.EqualTo(original.ToJson()));
        }

        [Test]
        public void ComparisonModeCannotMasqueradeAsAValidatedRun()
        {
            var geometry = GeneratedLevel.Generate(profile, layout, null, 5, 1, 2201);
            Assert.That(geometry.ChecksTraversal, Is.False);
            Assert.Throws<InvalidDataException>(() => Load(geometry.ToJson()));
            Assert.Throws<InvalidDataException>(() =>
                GeneratedLevel.Load(Generate().ToJson(), profile, layout, null));
            Assert.That(GeneratedLevel.Load(geometry.ToJson(), profile, layout, null).RunHash, Is.EqualTo(geometry.RunHash));
        }

        [Test]
        public void TuningChangesAreDetectedEvenWithoutAVersionBump()
        {
            var first = Generate();
            JsonUtility.FromJsonOverwrite("{\"margin\":0.101}", traversal);
            var second = Generate();
            Assert.That(second.LayoutHash, Is.EqualTo(first.LayoutHash));
            Assert.That(second.RunHash, Is.Not.EqualTo(first.RunHash));
            Assert.Throws<InvalidDataException>(() => Load(first.ToJson()));
        }

        [Test]
        public void ChangedOrMissingRecordsAreRejected()
        {
            var a = Generate();
            string json = a.ToJson();
            Assert.Throws<InvalidDataException>(() => Load(""));
            Assert.Throws<InvalidDataException>(() => Load("{}"));
            Assert.Throws<InvalidDataException>(() => Load(json.Replace("freight_case", "unknown_case")));
            Assert.Throws<InvalidDataException>(() => Load(json.Replace("launch_bay", "other_bay")));
            Assert.Throws<InvalidDataException>(() => Load(json.Replace(a.RunHash, a.LayoutHash)));
            Assert.Throws<InvalidDataException>(() => Load(json.Replace("Drive", "Jump")));
            Assert.That(Load(json).RunHash, Is.EqualTo(a.RunHash));
        }

        [Test]
        public void RunSettingsMustMatchTheFile()
        {
            var json = Generate().ToJson();
            JsonUtility.FromJsonOverwrite("{\"profileVersion\":2}", profile);
            Assert.Throws<InvalidDataException>(() => Load(json));
        }

        [Test]
        public void SignedSeedsAndSpecialActionsSurviveReplay()
        {
            foreach (int seed in new[] { int.MinValue, 0, int.MaxValue })
                Assert.That(Load(Generate(seed).ToJson()).Plan.Seed, Is.EqualTo(seed));
            var jump = Load(GeneratedLevel.Generate(profile, layout, traversal, 10, 1, 11).ToJson());
            var fire = Load(GeneratedLevel.Generate(profile, layout, traversal, 1, 1, 50).ToJson());
            Assert.That(jump.Segments[4].Traversal.Action, Is.EqualTo(Crossing.Jump));
            Assert.That(fire.Segments[6].Traversal.Shots, Is.EqualTo(3));
        }
    }
}

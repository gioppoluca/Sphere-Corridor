using System;
using System.Linq;
using NUnit.Framework;
using SphereCorridor.Corridor;
using SphereCorridor.Corridor.Generation;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SphereCorridor.Tests.EditMode
{
    public sealed class GeneratedRouteTests
    {
        private CorridorRunDefinition run;

        [SetUp]
        public void SetUp()
        {
            run = AssetDatabase.LoadAssetAtPath<CorridorRunDefinition>(
                "Assets/_Project/Definitions/Generation/StandardRun.asset");
            Assert.That(run.UseGeneratedCourse, Is.True);
        }

        [Test]
        public void OpeningCourseUsesTheValidatedPreviewAndKeepsBothBays()
        {
            var route = run.OpeningCourse();
            var preview = GeneratedLevel.Generate(run.LevelProfile, run.Layout, run.Traversal, 11, 1, 2201);
            Assert.That(route.Level.RunHash, Is.EqualTo(preview.RunHash));
            Assert.That(route.Level.LayoutHash, Is.EqualTo(preview.LayoutHash));
            Assert.That(route.Branches.Kind, Is.EqualTo(ForkKind.Drop));
            Assert.That(route.Count, Is.EqualTo(17));
            Assert.That(route.TravelDistance, Is.EqualTo(640f));
            Assert.That(route.Id(0), Is.EqualTo("launch_bay"));
            Assert.That(route.Id(16), Is.EqualTo("arrival_bay"));
            Assert.That(route.Ordinary(1).Placements.Any(h => h.Rule.Id == "sentry_drone" && h.Column == 14), Is.True);
            Assert.Throws<ArgumentException>(() => route.CreateBlueprint(0));
            Assert.Throws<ArgumentException>(() => route.CreateBlueprint(route.Count - 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => route.Ordinary(route.Count));
        }

        [Test]
        public void LinearReferencePreservesOpeningLayoutAndVisitsEachMatrixOnce()
        {
            var route = run.Generate(11, 1, 2201);
            var graph = route.Graph;
            Assert.That(route.Level.LayoutHash, Is.EqualTo("cfb3e892d5f7144d4e1760dbbbd356a8434dea174d17e28a921fe86c803cb48d"));
            Assert.That(graph.Nodes.Count, Is.EqualTo(15));
            Assert.That(graph.Edges.Count, Is.EqualTo(14));
            Assert.That(graph.Start.Kind, Is.EqualTo(LevelNodeKind.Start));
            Assert.That(graph.Finish.Kind, Is.EqualTo(LevelNodeKind.Finish));
            Assert.That(graph.Nodes.Select(n => n.Id).Distinct().Count(), Is.EqualTo(route.Count));
            Assert.That(graph.Edges.Select(e => e.Id).Distinct().Count(), Is.EqualTo(route.Count - 1));
            Assert.That(graph.Nodes.Sum(n => n.OrdinaryBudget), Is.EqualTo(route.Level.Plan.Budgets.Sum()));
            Assert.That(route.ArrivalAt(0), Is.Null);
            var node = graph.Start;
            int ordinary = 0;
            for (int i = 0; i < route.Count; i++)
            {
                Assert.That(route.NodeAt(i), Is.SameAs(node));
                if (node.Kind == LevelNodeKind.Traversal)
                    Assert.That(node.Ordinary, Is.SameAs(route.Level.Segments[ordinary++]));
                if (i == route.Count - 1) break;
                Assert.That(graph.TryGetExit(node, out var edge), Is.True);
                Assert.That(edge.From, Is.SameAs(node));
                Assert.That(route.ArrivalAt(i + 1), Is.SameAs(edge));
                node = edge.To;
            }
            Assert.That(ordinary, Is.EqualTo(route.Level.Segments.Count));
            Assert.That(node, Is.SameAs(graph.Finish));
            Assert.That(graph.TryGetExit(node, out _), Is.False);
            Assert.Throws<ArgumentOutOfRangeException>(() => route.ArrivalAt(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => route.NodeAt(route.Count));
        }

        [Test]
        public void RegenerationPreservesEdgeIdsAndKeepsSeparateOwnership()
        {
            var first = run.Generate(10, 1, -3);
            var next = run.Generate(10, 1, -3);
            Assert.That(next.Graph.Edges.Select(e => e.Id), Is.EqualTo(first.Graph.Edges.Select(e => e.Id)));
            Assert.That(first.Graph.TryGetExit(next.Graph.Start, out _), Is.False);
            Assert.That(first.ArrivalAt(first.Count - 1).From.Kind, Is.EqualTo(LevelNodeKind.FinalArena));
            Assert.That(first.Level.ToJson(), Is.EqualTo(next.Level.ToJson()));
        }

        [Test]
        public void ArenaIsExtraAndWalkableWithNoAddedRisk()
        {
            var route = run.Generate(5, 1, 2201);
            Assert.That(route.Count, Is.EqualTo(16));
            Assert.That(route.Id(13), Is.EqualTo("traversal_013"));
            Assert.That(route.Id(14), Is.EqualTo("final_arena"));
            Assert.That(route.IsArena(14), Is.True);
            Assert.That(route.Ordinary(14), Is.Null);
            Assert.That(route.Level.Plan.TotalRisk, Is.EqualTo(80));
            var grid = route.CreateBlueprint(14);
            try
            {
                Assert.That(grid.IsValid(out string why), Is.True, why);
                Assert.That(grid.LengthMeters, Is.EqualTo(40f));
                for (int x = 0; x < grid.LengthCells; x++)
                    for (int y = 0; y < grid.WidthCells; y++)
                    {
                        Assert.That(grid.GetFloorCell(x, y).Definition.IsWalkable, Is.True);
                        Assert.That(grid.GetContentCell(x, y).Definition, Is.Null);
                    }
            }
            finally { Object.DestroyImmediate(grid); }
        }

        [Test]
        public void MaterializationIsIndependentAndDoesNotAdvanceTheSeed()
        {
            var route = run.Generate(10, 1, 11);
            var first = route.CreateBlueprint(5);
            var other = route.CreateBlueprint(5);
            try
            {
                Assert.That(first, Is.Not.SameAs(other));
                Assert.That(route.Ordinary(5).Traversal.Action, Is.EqualTo(Crossing.Jump));
                var gap = route.Ordinary(5).Placements.Single(h => h.Rule.Id == "gap" &&
                    h.Column == 8 && h.Lane >= route.Ordinary(5).Passage[8] && h.Lane <= route.Ordinary(5).Passage[8] + 1);
                Assert.That(first.GetFloorCell(8, gap.Lane).Definition.IsWalkable, Is.False);
                Assert.That(other.GetFloorCell(8, gap.Lane).Definition, Is.SameAs(gap.Rule.Source));
                Assert.That(route.Level.RunHash, Is.EqualTo(run.Generate(10, 1, 11).Level.RunHash));
                Assert.That(route.Level.RunHash, Is.Not.EqualTo(run.Generate(10, 1, 4).Level.RunHash));
                Assert.That(run.Seed, Is.EqualTo(2201));
            }
            finally
            {
                Object.DestroyImmediate(first);
                Object.DestroyImmediate(other);
            }
        }

        [Test]
        public void RecordingOverridesOnlyTheOpeningRequest()
        {
            var copy = Object.Instantiate(run);
            var sample = run.Generate(10, 1, 11);
            var file = new TextAsset(sample.Level.ToJson());
            try
            {
                var serialized = new SerializedObject(copy);
                serialized.FindProperty("recording").objectReferenceValue = file;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(copy.OpeningCourse().Level.RunHash, Is.EqualTo(sample.Level.RunHash));
                Assert.That(copy.Generate(10, 1, -3).Level.Plan.Seed, Is.EqualTo(-3));
                Assert.That(run.OpeningCourse().Level.Plan.Seed, Is.EqualTo(2201));
            }
            finally
            {
                Object.DestroyImmediate(file);
                Object.DestroyImmediate(copy);
            }
        }

        [Test]
        public void InvalidRequestsCannotMutateTheCurrentCourse()
        {
            var route = run.OpeningCourse();
            string before = route.Level.ToJson();
            Assert.Throws<ArgumentOutOfRangeException>(() => run.Generate(0, 1, 3));
            Assert.Throws<ArgumentOutOfRangeException>(() => run.Generate(1, 4, 3));
            Assert.That(route.Level.ToJson(), Is.EqualTo(before));
        }
    }
}

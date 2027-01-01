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
    public sealed class SplitJourneyTests
    {
        private CorridorRunDefinition settings;
        private GeneratedRoute course;

        [SetUp]
        public void SetUp()
        {
            settings = AssetDatabase.LoadAssetAtPath<CorridorRunDefinition>(
                "Assets/_Project/Definitions/Generation/StandardRun.asset");
            course = settings.GeneratePlayable(10, 1, 2203);
        }

        private SplitJourney Attempt(GeneratedRoute route) => new SplitJourney(route, 10f, settings.Traversal.Extent);

        [Test]
        public void ChoiceIsLocalAndRetryCanTakeTheOtherPath()
        {
            var a = Attempt(course);
            Assert.That(a.TryCommit(a.CommitX - .01f, -3f), Is.False);
            Assert.That(a.TryCommit(a.CommitX, 0f), Is.True);
            Assert.That(a.Choice, Is.Zero);
            Assert.That(a.TryCommit(a.CommitX + 1f, -3f), Is.False);
            var b = Attempt(a.Selected);
            Assert.That(b.Pending, Is.True);
            Assert.That(b.TryCommit(b.CommitX, -2f), Is.True);
            Assert.That(b.Choice, Is.EqualTo(1));
            Assert.That(a.Selected.Identity, Is.EqualTo(b.Selected.Identity));
            Assert.That(a.Finish - b.Finish, Is.EqualTo(120f));
            Assert.That(b.Selected.Path.WithJunctions, Is.EqualTo(84L));
            Assert.That(a.Selected.Path.WithJunctions, Is.EqualTo(106L));
            Assert.That(b.Selected.NodeAt(b.JoinIndex(1)), Is.SameAs(a.Selected.NodeAt(a.JoinIndex(0))));
            Assert.That(b.Selected.Id(b.JoinIndex(1)), Is.EqualTo("split_return_b"));
            Assert.That(b.Selected.ArrivalAt(b.JoinIndex(1)), Is.SameAs(b.Selected.Path.Variant.Arrival));
            Assert.That(a.Selected.Path.Nodes.Where(n => n.IsArena), Is.EqualTo(b.Selected.Path.Nodes.Where(n => n.IsArena)));
        }

        [Test]
        public void BothMirrorsMeetTheOrdinaryGridAndHaveAStraightBrakingStrip()
        {
            foreach (var route in new[] { course, settings.GeneratePlayable(10, 1, 2229) })
            for (int path = 0; path < 2; path++)
            {
                var s = Attempt(route);
                s.TryCommit(s.CommitX, s.Side * 2f * path);
                var gate = s.Section(path, false, route.Branches.DecisionMetres);
                Assert.That(gate.Half, Is.EqualTo(2.9f).Within(.001f));
                Assert.That(Math.Abs(gate.Centre), Is.EqualTo(3.1f).Within(.001f));
                Assert.That(s.Section(path, false, 40f).Half, Is.EqualTo(6f).Within(.001f));
                Assert.That(s.Section(path, false, 40f).Centre, Is.EqualTo(s.Offset(path)).Within(.001f));
                Assert.That(s.Section(path, true, 0f).Centre, Is.EqualTo(s.Offset(path)).Within(.001f));
                Assert.That(s.Section(path, true, 26f).Centre, Is.Zero.Within(.001f));
                Assert.That(s.CorridorAt(s.JoinStart + 40f).Centre, Is.Zero.Within(.001f));
                Assert.That(s.Selected.Path.Variant.ClearExitMetres, Is.GreaterThanOrEqualTo(settings.Traversal.StopDistance));
                Assert.That(s.Progress(s.Finish), Is.EqualTo(1f));
            }
        }

        [Test]
        public void ForwardAndReverseSteeringRemainInsideTheChosenDeck()
        {
            foreach (var route in new[] { course, settings.GeneratePlayable(10, 1, 2229) })
            for (int path = 0; path < 2; path++)
            foreach (int steering in new[] { -1, 0, 1 })
            {
                var s = Attempt(route);
                float z = path * s.Side * 2f;
                float before = s.Progress(s.CommitX);
                s.TryCommit(s.CommitX, z);
                Assert.That(s.Progress(s.CommitX), Is.EqualTo(before));
                foreach (float start in new[] { s.CommitX, s.JoinStart })
                {
                    for (int i = 0; i < 400; i++)
                    {
                        float x = start + (i < 200 ? i : 400 - i) * .2f;
                        float next = x + (i < 200 ? .2f : -.2f);
                        z = s.Guide(x, next, z, steering * .14f, out _);
                        var width = s.CorridorAt(next);
                        Assert.That(Math.Abs(z - width.Centre), Is.LessThanOrEqualTo(width.Half - settings.Traversal.Extent));
                    }
                    z = s.Offset(path);
                }
            }
        }

        [Test]
        public void AllSeventyTwoItinerariesReachTheSameBossWithoutLosingEarlierChoices()
        {
            var route = settings.GeneratePlayable(50, 1, 2230);
            for (int first = 0; first < 6; ++first)
            for (int second = 0; second < 6; ++second)
            for (int third = 0; third < 2; ++third)
            {
                var a = Attempt(route);
                var b = Attempt(a.RouteFor(first).Advance());
                var c = Attempt(b.RouteFor(second).Advance());
                var chosen = c.RouteFor(third);
                Assert.That(chosen.HasNext, Is.False);
                Assert.That(chosen.History(false), Is.EqualTo(new string(new[]
                    { (char)('A' + first), (char)('A' + second), (char)('A' + third) })));
                Assert.That(chosen.Id(a.JoinIndex(first)), Is.EqualTo(a.RouteFor(first).Path.Variant.Id));
                Assert.That(chosen.Id(b.JoinIndex(second)), Is.EqualTo(b.RouteFor(second).Path.Variant.Id));
                Assert.That(chosen.Path.Nodes.Count(n => n.IsArena), Is.EqualTo(1));
                Assert.That(chosen.Path.Nodes.Last(), Is.SameAs(route.Graph.Finish));
                Assert.That(chosen.Identity, Is.EqualTo(route.Identity));
            }
        }

        [Test]
        public void SixGatesLeaveRoomForTheWholeRingWhenSteeringAgainstEitherRail()
        {
            var route = settings.GeneratePlayable(20, 1, 12);
            float reach = settings.Traversal.Extent;
            for (int i = 0; i < 6; ++i)
            foreach (int steer in new[] { -1, 0, 1 })
            {
                var s = Attempt(route);
                float z = s.Side * (2 * i - 5);
                Assert.That(s.TryCommit(s.CommitX, z), Is.True);
                Assert.That(s.Choice, Is.EqualTo(i));
                float margin = float.MaxValue;
                foreach (float start in new[] { s.CommitX, s.JoinStart })
                {
                    if (start == s.JoinStart) z = s.Offset(i);
                    for (int tick = 1; tick <= 400; ++tick)
                    {
                        float x = start + tick * .1f;
                        z = s.Guide(x - .1f, x, z, steer * .05f, out _);
                        for (int j = -1; j <= 1; ++j)
                        {
                            var gate = s.CorridorAt(x + j * reach);
                            margin = Math.Min(margin, gate.Half - Math.Abs(gate.Centre - z) - reach);
                        }
                    }
                }
                Assert.That(margin, Is.GreaterThan(.20f));
            }
        }

        [Test]
        public void BendHasMatchingTangentsAndUsesTheChosenDistance()
        {
            var a = Attempt(settings.GeneratePlayable(20, 1, 2201));
            var b = Attempt(a.RouteFor(1).Advance());
            b.TryCommit(b.CommitX, 4f * b.Side);
            var curve = b.Selected.Branches.Bend;
            Assert.That(curve.TravelLength, Is.GreaterThan(40f));
            Assert.That(curve.MinimumWidth, Is.EqualTo(12f).Within(.001f));
            Assert.That(curve.EntryTangent.LateralSlope, Is.Zero);
            Assert.That(curve.ExitTangent.LateralSlope, Is.Zero);
            Assert.That(curve.MaximumGrade, Is.Zero);
            Assert.That(b.CorridorAt(b.BendStart + 13f).Centre,
                Is.EqualTo(-b.CorridorAt(b.BendStart + 27f).Centre).Within(.001f));
            Assert.That(Math.Abs(b.CorridorAt(b.BendStart + 13f).Centre), Is.EqualTo(2.5f).Within(.001f));
            Assert.That(b.Finish, Is.EqualTo(10f + b.Selected.TravelDistance));
        }

        [Test]
        public void RecordingsPreserveIdentityForClassicAndDrop()
        {
            var copy = Object.Instantiate(settings);
            var recording = new TextAsset(GraphRecording.ToJson(course.Branches));
            try
            {
                var editor = new SerializedObject(copy);
                editor.FindProperty("recording").objectReferenceValue = recording;
                editor.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(copy.OpeningCourse().Identity, Is.EqualTo(course.Identity));
                Assert.That(settings.GeneratePlayable(10, 1, 2201).Branches.Kind, Is.EqualTo(ForkKind.Drop));
                var junctions = AssetDatabase.LoadAssetAtPath<JunctionProfile>(
                    "Assets/_Project/Definitions/Generation/StandardJunctions.asset");
                var drop = GeneratedGraph.Generate(settings.LevelProfile, settings.Layout, settings.Traversal, junctions, 10, 1, 2201);
                var other = new TextAsset(GraphRecording.ToJson(drop));
                try
                {
                    editor.FindProperty("recording").objectReferenceValue = other;
                    editor.ApplyModifiedPropertiesWithoutUndo();
                    Assert.That(copy.OpeningCourse().Identity, Is.EqualTo(drop.GraphHash));
                }
                finally { Object.DestroyImmediate(other); }
            }
            finally
            {
                Object.DestroyImmediate(recording);
                Object.DestroyImmediate(copy);
            }
        }
    }
}

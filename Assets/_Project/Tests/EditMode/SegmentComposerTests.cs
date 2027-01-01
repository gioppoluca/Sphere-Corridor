using System;
using System.Linq;
using NUnit.Framework;
using SphereCorridor.Corridor.Generation;
using SphereCorridor.Corridor.Grid;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SphereCorridor.Tests.EditMode
{
    public sealed class SegmentComposerTests
    {
        private const string Root = "Assets/_Project/Definitions/Generation/";
        private LevelGenerationProfile profile;
        private SegmentLayoutProfile layout;

        [SetUp]
        public void SetUp()
        {
            profile = AssetDatabase.LoadAssetAtPath<LevelGenerationProfile>(Root + "StandardLevel.asset");
            var source = AssetDatabase.LoadAssetAtPath<SegmentLayoutProfile>(Root + "StandardLayout.asset");
            Assert.That(profile, Is.Not.Null);
            Assert.That(source, Is.Not.Null);
            layout = Object.Instantiate(source);
        }

        [TearDown]
        public void TearDown()
        {
            if (layout != null) Object.DestroyImmediate(layout);
        }

        private SegmentComposer Start(int level, int seed = 2201)
        {
            var composer = new SegmentComposer(profile.Plan(level, 1, seed), layout);
            Assert.That(composer.NextSegment(), Is.True);
            return composer;
        }

        private static ComposedSegment Finish(SegmentComposer composer)
        {
            while (composer.TryPlace(out _)) { }
            return composer.Snapshot();
        }

        [Test]
        public void FirstPositionUsesAllInteriorSlotsButOnlyOneTypeTicket()
        {
            var composer = Start(5);
            Assert.That(composer.TryPlace(out var first), Is.True);
            Assert.That(first.Rule.Id, Is.EqualTo("slippery_tile"));
            Assert.That(first.Draw.Ticket, Is.EqualTo(51));
            Assert.That(first.Draw.TotalWeight, Is.EqualTo(53));
            Assert.That(first.PositionCount, Is.EqualTo(96));
            Assert.That(first.PositionTicket, Is.EqualTo(58));
            Assert.That(first.Column, Is.EqualTo(11));
            Assert.That(first.Lane, Is.EqualTo(4));
            Assert.That(composer.Remaining, Is.EqualTo(5));
        }

        [Test]
        public void InboundUsesTheWallNormalAndTheCentreMustCrossTheOpening()
        {
            foreach (int side in new[] { -1, 1 })
            {
                Assert.IsTrue(OpeningGeometry.Inbound(-side, side));
                Assert.IsTrue(OpeningGeometry.Inbound(-.4f * side, side));
                Assert.IsFalse(OpeningGeometry.Inbound(.4f * side, side));
                Assert.IsFalse(OpeningGeometry.Inbound(0f, side));
            }
            Assert.IsTrue(OpeningGeometry.CrossesEdge(-5, -2, 5, 2, 2));
            Assert.IsFalse(OpeningGeometry.CrossesEdge(-5, -2, 5, -.01f, 2));
            Assert.IsFalse(OpeningGeometry.CrossesEdge(2, -1, 2, 1, 2));
            Assert.IsFalse(OpeningGeometry.CrossesEdge(0, 1, 0, -1, 2));
            Assert.IsFalse(OpeningGeometry.CrossesEdge(0, 1, 0, 2, 2));
        }

        [Test]
        public void GeometryQueriesDoNotChangeEitherRandomStream()
        {
            var plan = profile.Plan(10, 1, 2201);
            var first = new SegmentComposer(plan, layout);
            var second = new SegmentComposer(plan, layout);
            while (first.NextSegment())
            {
                Assert.That(second.NextSegment(), Is.True);
                for (int i = plan.Rules.Count - 1; i >= 0; i--) first.Evaluate(i, out _);
                while (first.TryPlace(out var a))
                {
                    Assert.That(second.TryPlace(out var b), Is.True);
                    Assert.That(b.Rule.Id, Is.EqualTo(a.Rule.Id));
                    Assert.That(b.Column, Is.EqualTo(a.Column));
                    Assert.That(b.Lane, Is.EqualTo(a.Lane));
                    Assert.That(b.QuarterTurns, Is.EqualTo(a.QuarterTurns));
                    Assert.That(b.PositionTicket, Is.EqualTo(a.PositionTicket));
                    Assert.That(b.PositionCount, Is.EqualTo(a.PositionCount));
                }
                Assert.That(second.TryPlace(out _), Is.False);
                Assert.That(first.Remaining, Is.EqualTo(second.Remaining));
            }
            Assert.That(second.NextSegment(), Is.False);
        }

        [Test]
        public void FullBlueprintContainsGapsAndOneAnchorPerDrone()
        {
            var segment = Finish(Start(10, 236));
            var grid = segment.CreateBlueprint();
            try
            {
                Assert.That(grid.IsValid(out string reason), Is.True, reason);
                Assert.That(grid.LengthMeters, Is.EqualTo(40f));
                Assert.That(grid.WidthMeters, Is.EqualTo(12f));
                Assert.That(grid.GetFloorCell(17, 1).Definition.IsWalkable, Is.False);
                Assert.That(grid.GetFloorCell(10, 3).Definition.IsWalkable, Is.False);
                var drone = grid.GetContentCell(4, 2);
                Assert.That(drone.Definition.StableId, Is.EqualTo("sentry_drone"));
                Assert.That(drone.QuarterTurns, Is.Zero);
                Assert.That(grid.GetContentCell(4, 3).Definition, Is.Null);
                Assert.That(grid.GetContentRisk(out _), Is.EqualTo(5f));
                Assert.That(segment.Budget - segment.Remaining, Is.EqualTo(9));
            }
            finally
            {
                Object.DestroyImmediate(grid);
            }
        }

        [Test]
        public void TurnedRailReservesTwoColumnsAndCostsOnce()
        {
            var segment = Finish(Start(11, 7));
            var rail = segment.Placements.Single(p => p.Rule.Id == "breakaway_rail");
            Assert.That(rail.QuarterTurns, Is.EqualTo(1));
            Assert.That(rail.Footprint.width, Is.EqualTo(2));
            Assert.That(rail.Footprint.height, Is.EqualTo(1));
            Assert.That(rail.Rule.Cost, Is.EqualTo(2));
            var grid = segment.CreateBlueprint();
            try
            {
                Assert.That(grid.IsValid(out string reason), Is.True, reason);
                Assert.That(grid.GetContentCell(rail.Column, rail.Lane).QuarterTurns, Is.EqualTo(1));
                Assert.That(grid.GetContentCell(rail.Column + 1, rail.Lane).Definition, Is.Null);
            }
            finally
            {
                Object.DestroyImmediate(grid);
            }
        }

        [Test]
        public void SnapshotsSurviveLaterDrawsAndNextSegment()
        {
            var composer = Start(5);
            Assert.That(composer.TryPlace(out _), Is.True);
            var snapshot = composer.Snapshot();
            Finish(composer);
            Assert.That(composer.NextSegment(), Is.True);
            Finish(composer);
            Assert.That(snapshot.Index, Is.Zero);
            Assert.That(snapshot.Placements.Count, Is.EqualTo(1));
            Assert.That(snapshot.Remaining, Is.EqualTo(5));
        }

        [Test]
        public void ProtectedEndsAndPassageRemainClearOnEverySegment()
        {
            var composer = Start(100);
            do
            {
                var segment = Finish(composer);
                var reserved = new bool[20, 6];
                int paid = 0;
                foreach (var placement in segment.Placements)
                {
                    var r = placement.Footprint;
                    Assert.That(r.xMin, Is.GreaterThanOrEqualTo(2));
                    Assert.That(r.xMax, Is.LessThanOrEqualTo(18));
                    if (placement.Rule.Source is BoundaryTileDefinition wall && wall.Kind == BoundaryKind.Reflector)
                    {
                        Assert.IsTrue(placement.IsWall);
                        Assert.IsTrue(placement.Lane == 0 || placement.Lane == 5);
                        Assert.Greater(placement.Rule.Cost, 0);
                        paid += placement.Rule.Cost;
                        continue;
                    }
                    if (placement.Rule.Cost == 0)
                    {
                        Assert.IsTrue(placement.IsWall);
                        Assert.IsFalse(((BoundaryTileDefinition)placement.Rule.Source).ExposesEdge);
                        continue;
                    }
                    for (int x = r.xMin; x < r.xMax; x++)
                    {
                        for (int lane = r.yMin; lane < r.yMax; lane++)
                        {
                            Assert.That(reserved[x, lane], Is.False);
                            reserved[x, lane] = true;
                        }
                    }
                    paid += placement.Rule.Cost;
                }

                Assert.That(paid, Is.EqualTo(segment.Spent));
                Assert.That(segment.Remaining, Is.EqualTo(Math.Max(0, segment.Budget - paid)));
                Assert.That(segment.Overrun, Is.EqualTo(Math.Max(0, paid - segment.Budget)));
                if (segment.Overrun > 0) Assert.IsTrue(segment.Placements.Any(x => x.Draw.IsRequired));
                int previous = 2;
                Assert.That(segment.Passage[0], Is.EqualTo(2));
                Assert.That(segment.Passage[19], Is.EqualTo(2));
                for (int x = 0; x < 20; x++)
                {
                    int lane = segment.Passage[x];
                    Assert.That(Math.Abs(lane - previous), Is.LessThanOrEqualTo(1));
                    for (int y = Math.Min(lane, previous); y <= Math.Max(lane, previous) + 1; y++)
                        Assert.That(reserved[x, y], Is.False);
                    previous = lane;
                }

                var grid = segment.CreateBlueprint();
                try
                {
                    Assert.That(grid.IsValid(out string reason), Is.True, reason);
                    foreach (int x in new[] { 0, 1, 18, 19 })
                    {
                        Assert.That(grid.GetNearBoundary(x).Definition, Is.EqualTo(layout.Wall));
                        Assert.That(grid.GetFarBoundary(x).Definition, Is.EqualTo(layout.Wall));
                        for (int y = 0; y < 6; y++)
                            Assert.That(grid.GetFloorCell(x, y).Definition, Is.EqualTo(layout.Floor));
                    }
                }
                finally
                {
                    Object.DestroyImmediate(grid);
                }
            } while (composer.NextSegment());
        }

        [Test]
        public void NoSpaceStopsWithoutSpendingOnAnImpossiblePlacement()
        {
            JsonUtility.FromJsonOverwrite("{\"entryColumns\":9,\"exitColumns\":10}", layout);
            var plan = profile.Plan(100, 1, 2201);
            var composer = new SegmentComposer(plan, layout);
            composer.NextSegment();
            var segment = Finish(composer);
            Assert.That(segment.Remaining, Is.Positive);
            Assert.That(segment.Placements.Count, Is.LessThanOrEqualTo(4));
            Assert.That(segment.Placements.Sum(p => p.Rule.Cost) + segment.Remaining, Is.EqualTo(segment.Budget));
            Assert.That(Enumerable.Range(0, plan.Rules.Count).Any(i =>
                composer.Evaluate(i, out _) == HazardExclusion.Space), Is.True);
            Assert.That(composer.TryPlace(out _), Is.False);
            Assert.That(composer.Remaining, Is.EqualTo(segment.Remaining));
        }

        [Test]
        public void OverlappingSafetyZonesAreRejected()
        {
            JsonUtility.FromJsonOverwrite("{\"entryColumns\":10,\"exitColumns\":10}", layout);
            Assert.Throws<InvalidOperationException>(() => Start(1));
        }
    }
}

using System.Linq;
using NUnit.Framework;
using SphereCorridor.Corridor;
using SphereCorridor.Corridor.Generation;
using SphereCorridor.Corridor.Grid;
using SphereCorridor.Movement;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SphereCorridor.Tests.EditMode
{
    public sealed class ClosingWallTests
    {
        private CorridorRunDefinition run;
        private BoundaryTileDefinition wall;
        private const string Id = "closing_wall_trap";

        [SetUp]
        public void SetUp()
        {
            run = AssetDatabase.LoadAssetAtPath<CorridorRunDefinition>(
                "Assets/_Project/Definitions/Generation/StandardRun.asset");
            wall = (BoundaryTileDefinition)run.LevelProfile.Plan(18, 1, 137).Rules.Single(r => r.Id == Id).Source;
        }

        [Test]
        public void OpeningsAreLiveInTheThemeAndReserveExactlyTheirOwnFootprint()
        {
            foreach (var expected in new[] { (6, 1, "firing_window", 0), (8, 5, "flush_panel", 0),
                (12, 2, "hull_breach", 0), (12, 26, "hull_breach", 5) })
            {
                var stage = CampaignPlan.AtIndex(run, expected.Item1, 1, "balanced", 33).Stages[0];
                Assert.IsTrue(stage.Allows(expected.Item3));
                var segment = run.GeneratePlayable(expected.Item1, 1, expected.Item2).Ordinary(1);
                var item = segment.Placements.Single(v => v.Rule.Id == expected.Item3);
                Assert.AreEqual(expected.Item4, item.Lane);
                bool breach = expected.Item3 == "hull_breach";
                Assert.AreEqual(breach ? 2 : 0, item.Rule.Cost);
                Assert.AreEqual(breach ? 2 : 1, item.Footprint.width);
                Assert.AreEqual(segment.Budget - segment.Remaining, segment.Placements.Sum(h => h.Rule.Cost));
                var grid = segment.CreateBlueprint();
                try
                {
                    Assert.IsTrue(grid.IsValid(out var reason), reason);
                    for (int x = item.Column; x < item.Footprint.xMax; x++)
                    {
                        var side = item.Lane == 0 ? grid.GetNearBoundary(x) : grid.GetFarBoundary(x);
                        Assert.AreSame(item.Rule.Source, side.Definition);
                        Assert.AreEqual(breach, side.Definition.ExposesEdge);
                        if (!breach) continue;
                        Assert.IsTrue(grid.GetFloorCell(x, item.Lane).Definition.IsSafeSupport);
                        Assert.IsNull(grid.GetContentCell(x, item.Lane).Definition);
                        Assert.That(item.Lane, Is.Not.InRange(segment.Passage[x], segment.Passage[x] + 1));
                    }
                }
                finally { Object.DestroyImmediate(grid); }
            }
        }

        [Test]
        public void ChargesBothWallsOnceAndEnforcesCooldown()
        {
            var early = run.LevelProfile.Plan(17, 1, 112).BeginSelection();
            early.NextSegment();
            Assert.IsFalse(early.TryDraw(out _, r => r.Id == Id));
            var cursor = run.LevelProfile.Plan(18, 1, 137).BeginSelection();
            cursor.NextSegment();
            int original = cursor.Remaining;
            Assert.IsTrue(cursor.TryDraw(out _, r => r.Id == Id));
            Assert.AreEqual(original - 5, cursor.Remaining);
            Assert.IsFalse(cursor.TryDraw(out _, r => r.Id == Id));
            cursor.NextSegment();
            Assert.IsFalse(cursor.TryDraw(out _, r => r.Id == Id));
            cursor.NextSegment();
            Assert.IsTrue(cursor.TryDraw(out _, r => r.Id == Id));
        }

        [Test]
        public void MaskBlocksAllLanesAndBrakingFits()
        {
            Assert.AreEqual(0b111111, wall.ClosingWall.SweptMask(6));
            Assert.IsFalse(wall.ClosingWall.Fits(5));
            Assert.IsTrue(run.Traversal.CanStopBefore(wall.ClosingWall));
            var shortSight = Object.Instantiate(run.Traversal);
            try
            {
                JsonUtility.FromJsonOverwrite("{\"visibleDistance\":12}", shortSight);
                Assert.IsFalse(shortSight.CanStopBefore(wall.ClosingWall));
            }
            finally { Object.DestroyImmediate(shortSight); }
        }

        [Test]
        public void BaseSphereCanBrakeEvenWithALateSensorTick()
        {
            var motor = AssetDatabase.LoadAssetAtPath<PlayerMovementDefinition>(
                "Assets/_Project/Definitions/PlayerMovementDefinition.asset");
            var rules = run.Traversal;
            float dt = rules.PhysicsStep;
            int latency = Mathf.CeilToInt(rules.ReactionSeconds / dt) + 1;
            float limit = wall.ClosingWall.TriggerDistance -
                ClosingWallSettings.HalfLength(SegmentLayoutProfile.CellSize) - rules.Extent;
            for (int step = 1; step <= 110; step++)
            {
                float speed = motor.MaximumSpeed * step / 110f;
                // Sampled up to one physics tick after crossing the threshold.
                float distance = speed * dt;
                for (int tick = 0; tick < latency; tick++)
                {
                    float target = PlayerMovementMath.CalculateTargetSpeed(speed, 1f, motor, out float rate);
                    speed = Mathf.MoveTowards(speed, target, rate * dt);
                    distance += speed * dt;
                }
                for (int tick = 0; speed > 0f && tick < 200; tick++)
                {
                    float target = PlayerMovementMath.CalculateTargetSpeed(speed, -1f, motor, out float rate);
                    speed = Mathf.MoveTowards(speed, target, rate * dt);
                    distance += speed * dt;
                }
                Assert.AreEqual(0f, speed);
                Assert.Less(distance, limit);
            }
        }

        [Test]
        public void GeneratedPairHasNoConflictingHazardsInEitherOrder()
        {
            var route = run.GeneratePlayable(18, 1, 137);
            Assert.AreEqual(route.Level.LayoutHash, run.GeneratePlayable(18, 1, 137).Level.LayoutHash);
            Assert.AreEqual(9, route.Ordinary(1).Placements.Single(p => p.IsWallPair).Column);
            int pairs = 0;
            for (int seed = 0; seed < 18; seed++)
            foreach (var segment in run.GeneratePlayable(20, 1, seed).Level.Segments)
            {
                var walls = segment.Placements.Where(h => h.IsWallPair).ToArray();
                if (walls.Length == 0) continue;
                Assert.AreEqual(1, walls.Length);
                var pair = walls[0];
                pairs++;
                Assert.AreEqual(segment.Budget - segment.Remaining, segment.Placements.Sum(h => h.Rule.Cost));
                Assert.AreEqual(Crossing.Wait, segment.Traversal.Action);
                Assert.AreEqual(pair.Column, segment.Traversal.Column);
                Assert.AreEqual(2, segment.Passage[pair.Column]);
                foreach (var other in segment.Placements.Where(p => !p.IsWallPair))
                    Assert.IsTrue(other.Footprint.xMax <= pair.Column - 7 ||
                        other.Footprint.xMin >= pair.Column + 6);
                var grid = segment.CreateBlueprint();
                try
                {
                    Assert.IsTrue(grid.IsValid(out var reason), reason);
                    Assert.AreSame(pair.Rule.Source, grid.GetNearBoundary(pair.Column).Definition);
                    Assert.AreSame(pair.Rule.Source, grid.GetFarBoundary(pair.Column).Definition);
                    for (int lane = 0; lane < 6; lane++)
                    {
                        Assert.IsTrue(grid.GetFloorCell(pair.Column, lane).Definition.IsSafeSupport);
                        Assert.IsNull(grid.GetContentCell(pair.Column, lane).Definition);
                    }
                }
                finally { Object.DestroyImmediate(grid); }
            }
            Assert.Greater(pairs, 0);
        }

        [Test]
        public void RejectsOrphanMismatchedSupportAndCrossingFootprint()
        {
            var grid = run.GeneratePlayable(18, 1, 137).Ordinary(1).CreateBlueprint();
            try
            {
                var floor = Enumerable.Repeat(new FloorGridCell(run.Layout.Floor), 120).ToArray();
                var cells = new ContentGridCell[120];
                var near = Enumerable.Repeat(new BoundaryGridCell(run.Layout.Wall), 20).ToArray();
                var far = near.ToArray();
                near[9] = new BoundaryGridCell(wall);
                grid.Configure("wall_validation", 20, 6, 2f, 2, 2, 1, floor, cells, near, far);
                Assert.IsFalse(grid.IsValid(out _));
                far[9] = near[9];
                Assert.IsTrue(grid.IsValid(out _));
                var rules = run.LevelProfile.Plan(18, 1, 137).Rules;
                floor[54] = new FloorGridCell((FloorTileDefinition)rules.Single(r => r.Id == "gap").Source);
                Assert.IsFalse(grid.IsValid(out _));
                floor[54] = floor[0];
                var block = (SegmentPlaceableDefinition)rules.Single(r => r.Id == "breakaway_rail").Source;
                cells[8 * 6] = new ContentGridCell(block, 1);
                Assert.IsFalse(grid.IsValid(out _));
            }
            finally { Object.DestroyImmediate(grid); }
        }

        [Test]
        public void FullWarningThenOneImpactAndContinuedClosure()
        {
            var cycle = new ClosingWallCycle(wall.ClosingWall);
            cycle.Step(10f, false);
            Assert.AreEqual(ClosingWallPhase.Ready, cycle.Phase);
            cycle.Step(.02f, true);
            cycle.Step(1f, true);
            Assert.AreEqual(ClosingWallPhase.Warning, cycle.Phase);
            Assert.IsFalse(cycle.TryImpact());
            cycle.Step(.06f, true);
            cycle.Step(.25f, true);
            float extension = cycle.Extension;
            Assert.That(extension, Is.InRange(.4f, .5f));
            Assert.IsTrue(cycle.TryImpact());
            Assert.IsFalse(cycle.TryImpact());
            Assert.AreEqual(extension, cycle.Extension);
            cycle.Step(.02f, true);
            Assert.Greater(cycle.Extension, extension);
            cycle.Step(.3f, true);
            Assert.AreEqual(1f, cycle.Extension);
            Assert.AreEqual(ClosingWallPhase.Holding, cycle.Phase);
            Assert.IsFalse(cycle.TryImpact());
            cycle.Step(1.25f, true);
            cycle.Step(.6f, true);
            Assert.AreEqual(ClosingWallPhase.Spent, cycle.Phase);
        }

        [Test]
        public void PinchRequiresTheShellInsideThePressAndInsufficientClearance()
        {
            var cycle = new ClosingWallCycle(wall.ClosingWall);
            bool Crush(float x, float y, float gap) => cycle.TrapsSphere(x, y, 0, .6f, .9f, 1.4f, gap / 2);
            Assert.IsFalse(Crush(0, .6f, 0));
            cycle.Step(.02f, true);
            cycle.Step(1.1f, true);
            cycle.Step(.5f, true);
            Assert.IsFalse(Crush(0, .6f, 1.21f));
            Assert.IsTrue(Crush(0, .6f, 1.19f));
            Assert.IsFalse(Crush(-1f, .6f, 0));
            Assert.IsFalse(Crush(1f, .6f, 0));
            Assert.IsFalse(Crush(0, 2.2f, 0));
            cycle.Step(.1f, true);
            Assert.AreEqual(ClosingWallPhase.Holding, cycle.Phase);
            Assert.IsTrue(Crush(0, .6f, 0));
            cycle.Release();
            Assert.IsFalse(Crush(0, .6f, 0));
        }

        [Test]
        public void WaitingIsSafeAndRecoveryCannotRestartThePress()
        {
            var cycle = new ClosingWallCycle(wall.ClosingWall);
            cycle.Step(.02f, true);
            cycle.Step(1.1f, true);
            cycle.Step(.6f, true);
            Assert.AreEqual(1f, cycle.Extension);
            Assert.AreEqual(ClosingWallPhase.Holding, cycle.Phase);
            cycle.Step(0f, true);
            Assert.AreEqual(1f, cycle.Extension);
            cycle.Step(1.21f, false);
            cycle.Step(.56f, true);
            Assert.AreEqual(ClosingWallPhase.Spent, cycle.Phase);
            Assert.IsFalse(cycle.TryImpact());
            var warning = new ClosingWallCycle(wall.ClosingWall);
            warning.Step(.02f, true);
            warning.Release();
            warning.Step(20f, true);
            Assert.AreEqual(ClosingWallPhase.Spent, warning.Phase);
            Assert.AreEqual(0f, warning.Extension);
        }
    }
}

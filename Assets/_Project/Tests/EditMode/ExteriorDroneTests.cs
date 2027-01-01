using System;
using System.Linq;
using NUnit.Framework;
using SphereCorridor.Corridor;
using SphereCorridor.Corridor.Generation;
using SphereCorridor.Corridor.Grid;
using SphereCorridor.Enemies;
using SphereCorridor.Progression;
using UnityEditor;
using Object = UnityEngine.Object;
using Stat = SphereCorridor.Corridor.Generation.ElementParameter;

namespace SphereCorridor.Tests.EditMode
{
    public sealed class ExteriorDroneTests
    {
        private CorridorRunDefinition run;

        [SetUp]
        public void SetUp()
        {
            run = AssetDatabase.LoadAssetAtPath<CorridorRunDefinition>(
                "Assets/_Project/Definitions/Generation/StandardRun.asset");
        }

        [Test]
        public void FlybyIsPlannedBeforePlayAndSurvivesBlueprintCreation()
        {
            var flight = Vespa(16).Exterior;
            Assert.IsFalse(flight.SelectFlyby(15, 0));
            Assert.IsTrue(flight.SelectFlyby(16, 44));
            Assert.IsFalse(flight.SelectFlyby(16, 45));
            foreach (var sample in new[] { (28, 5), (85, 0) })
            {
                var one = run.GeneratePlayable(16, 1, sample.Item1).Ordinary(1);
                var two = run.GeneratePlayable(16, 1, sample.Item1).Ordinary(1);
                Assert.IsTrue(one.IsFlyby);
                Assert.AreEqual(one.FlybySpeed, two.FlybySpeed);
                Assert.AreEqual(StationKind.None, one.Station);
                var port = one.Placements.Single(v => v.Rule.Exterior != null);
                Assert.AreEqual(sample.Item2, port.Lane);
                var grid = one.CreateBlueprint();
                try
                {
                    Assert.IsTrue(grid.IsValid(out string issue), issue);
                    var cell = port.Lane == 0 ? grid.GetNearBoundary(port.Column) : grid.GetFarBoundary(port.Column);
                    Assert.AreEqual(one.FlybySpeed, cell.FlybySpeed);
                    Assert.AreEqual(StationKind.None, cell.Station);
                }
                finally { Object.DestroyImmediate(grid); }
            }
        }

        [Test]
        public void FlybyShootsImmediatelyCrossesEveryWindowAndNeverTurnsBack()
        {
            foreach (float dt in new[] { .01f, .02f, 1f / 30 })
            foreach (int level in new[] { 16, 24, 34, 100 })
            for (int col = 9; col <= 15; col++)
            {
                var stats = Vespa(level).Stats;
                float window = col * 2 + 1;
                float spacing = stats[Stat.BurstSpacing];
                float speed = FlybyPass.PlanSpeed(window, 40, run.Traversal.Cruise,
                    stats[Stat.ShotSpeed], stats[Stat.PatrolSpeed], 6);
                var pass = new FlybyPass(window, 40, speed, spacing);
                Assert.IsFalse(pass.Step(dt, false));
                Assert.IsTrue(pass.Step(dt, true));
                Assert.AreEqual(40f - window, pass.Offset);
                int shots = 1, through = 0;
                float last = pass.Offset;
                for (int tick = 1; tick <= 4000 && pass.Phase == StrafePhase.Firing; tick++)
                {
                    bool due = pass.Step(dt, tick % 2 == 0);
                    Assert.Less(pass.Offset, last);
                    last = pass.Offset;
                    if (!due) continue;
                    Assert.LessOrEqual(Math.Abs(tick * dt - shots * spacing), dt + .0001f);
                    if (Math.Abs(pass.Offset) < .70f) through++;
                    shots++;
                }
                Assert.GreaterOrEqual(through, 2);
                Assert.AreEqual(StrafePhase.Departed, pass.Phase);
                Assert.IsFalse(pass.Step(dt, true));
                Assert.Less(pass.Offset, -window);
            }
        }

        [Test]
        public void PortsAreDeterministicAndNeverChargeASecondHazard()
        {
            foreach (var sample in new[] { (14, 8, StationKind.None), (18, 11, StationKind.Fixed),
                (18, 99, StationKind.Fixed), (24, 9, StationKind.Rail), (24, 15, StationKind.Rail) })
            {
                var one = run.GeneratePlayable(sample.Item1, 1, sample.Item2).Ordinary(1);
                var two = run.GeneratePlayable(sample.Item1, 1, sample.Item2).Ordinary(1);
                Assert.AreEqual(sample.Item3, one.Station);
                Assert.AreEqual(one.Station, two.Station);
                Assert.AreEqual(one.Budget, one.Remaining + one.Placements.Sum(h => h.Rule.Cost));
                var port = one.Placements.Single(v => v.Rule.Exterior != null);
                Assert.AreEqual(4, port.Rule.Cost);
                var grid = one.CreateBlueprint();
                try
                {
                    Assert.IsTrue(grid.IsValid(out var reason), reason);
                    var cell = port.Lane == 0 ? grid.GetNearBoundary(port.Column) : grid.GetFarBoundary(port.Column);
                    Assert.AreEqual(one.Station, cell.Station);
                    Assert.IsTrue(cell.Definition.BlocksActors);
                    if (cell.Station == StationKind.None) continue;
                    for (int x = port.Column - 2; x <= port.Column + 1; ++x)
                    for (int i = 0; i < 2; ++i)
                    {
                        int lane = port.Lane == 0 ? i : 5 - i;
                        Assert.IsTrue(grid.GetFloorCell(x, lane).Definition.IsSafeSupport);
                        Assert.IsNull(grid.GetContentCell(x, lane).Definition);
                    }
                }
                finally { Object.DestroyImmediate(grid); }
            }
        }

        [Test]
        public void StationRequiresExplicitGroundedContactAndAllowsEarlyReleaseOnlyOnce()
        {
            Assert.IsFalse(StationCycle.InSocket(0, 1, false));
            Assert.IsFalse(StationCycle.InSocket(-4, 1, true));
            Assert.IsFalse(StationCycle.InSocket(0, 6, true));
            Assert.IsTrue(StationCycle.InSocket(-1, 1, true));
            var cycle = new StationCycle(StationKind.Fixed, Vespa(18).Exterior.Stations);
            cycle.Step(.02f, true, true, false, false, false);
            Assert.AreEqual(StationState.Ready, cycle.State);
            Assert.IsTrue(cycle.Attach());
            cycle.Step(.02f, false, true, false, false, false);
            Assert.IsFalse(cycle.CanShoot);
            cycle.Step(.02f, true, false, false, false, false);
            Assert.AreEqual(StationState.Covered, cycle.State);
            cycle.Step(.5f, true, true, false, false, false);
            Assert.IsTrue(cycle.CanShoot);
            Assert.AreEqual(0, cycle.Offset);
            cycle.Step(.02f, true, false, false, false, false);
            Assert.IsFalse(cycle.CanShoot);
            cycle.Step(.02f, true, true, true, false, false);
            Assert.AreEqual(StationExit.Disengaged, cycle.Result);
            Assert.IsFalse(cycle.CanShoot);
            cycle.Close();
            Assert.IsFalse(cycle.Attach());
        }

        [Test]
        public void RailTravelStopsWithTheClockAndReleasesAtTheEndpoint()
        {
            var cycle = new StationCycle(StationKind.Rail, Vespa(24).Exterior.Stations);
            cycle.Attach();
            cycle.Step(.02f, true, false, false, false, false);
            Assert.AreEqual(-.6f, cycle.Offset, .001f);
            cycle.Step(.5f * cycle.Duration, true, true, false, false, false);
            Assert.AreEqual(0f, cycle.Offset, .001f);
            cycle.Step(0f, true, true, false, false, false);
            Assert.AreEqual(.6f, cycle.MetresLeft, .001f);
            cycle.Step(.5f * cycle.Duration, true, true, false, false, false);
            Assert.AreEqual(.6f, cycle.Offset, .001f);
            Assert.AreEqual(StationExit.EndOfTravel, cycle.Result);
            Assert.IsFalse(cycle.CanShoot);
        }

        [Test]
        public void DeathEscapeAndInterruptedDockingDoNotRefundTheWindow()
        {
            foreach (var result in new[] {StationExit.Neutralised, StationExit.Escaped, StationExit.Interrupted})
            {
                var cycle = new StationCycle(StationKind.Fixed, Vespa(20).Exterior.Stations);
                cycle.Attach();
                cycle.Step(.02f, true, true, false, result == StationExit.Neutralised, result == StationExit.Escaped);
                cycle.Close();
                Assert.AreEqual(result, cycle.Result);
                Assert.IsFalse(cycle.CanShoot);
                Assert.IsFalse(cycle.Attach());
            }
        }

        [Test]
        public void PortWarningLinesUpWithCruiseAndTheLateralModuleTransfersItsActualCharges()
        {
            var rule = Vespa(26);
            var data = rule.Exterior.Stations;
            var flight = new StrafeCycle(rule.Stats, data.ApproachWarning);
            flight.Step(.02f, true);
            for (int i = 0; i < 93; i++) flight.Step(.02f, true);
            Assert.AreEqual(StrafePhase.Firing, flight.Phase);
            Assert.Less(Math.Abs(flight.Offset), .2f);
            Assert.GreaterOrEqual(data.Weapon.Damage, rule.Stats[Stat.Integrity]);
            var catalog = run.LevelProfile.Hazards.Bonuses;
            var charge = catalog.Find(BonusKind.Broadside);
            Assert.AreEqual(26, charge.MinimumLevel);
            var bag = new BonusInventory(catalog);
            Assert.IsTrue(bag.Add(charge));
            bag.Spend(BonusKind.Broadside, 1);
            var next = new BonusInventory(catalog, bag.ForNextLevel());
            Assert.AreEqual(4f, next.Get(BonusKind.Broadside));
        }

        private HazardRule Vespa(int level) =>
            run.LevelProfile.Plan(level, 1, 8).Rules.Single(r => r.Id == "vespa");

        [Test]
        public void ExternalPassReservesOneWindowAndPaysOneEnemyCost()
        {
            foreach (var sample in new[] { (8, 0, 10), (19, 0, 9), (10, 5, 13), (53, 5, 14) })
            {
                var course = run.GeneratePlayable(14, 1, sample.Item1);
                var segment = course.Ordinary(1);
                var hit = segment.Placements.Single(p => p.Rule.Exterior != null);
                Assert.AreEqual(sample.Item2, hit.Lane);
                Assert.AreEqual(sample.Item3, hit.Column);
                Assert.AreEqual(3, hit.Rule.BaseCost);
                Assert.AreEqual(4, hit.Rule.Cost);
                Assert.AreEqual(0, hit.Rule.DropPercent);
                Assert.AreEqual(segment.Budget - segment.Remaining, segment.Placements.Sum(h => h.Rule.Cost));
                var grid = segment.CreateBlueprint();
                try
                {
                    Assert.IsTrue(grid.IsValid(out var reason), reason);
                    var cell = hit.Lane == 0 ? grid.GetNearBoundary(hit.Column) : grid.GetFarBoundary(hit.Column);
                    Assert.AreSame(hit.Rule, cell.Exterior);
                    Assert.AreEqual(BoundaryKind.Window, cell.Definition.Kind);
                    Assert.IsTrue(grid.GetFloorCell(hit.Column, hit.Lane).Definition.IsSafeSupport);
                    Assert.IsNull(grid.GetContentCell(hit.Column, hit.Lane).Definition);
                    Assert.That(hit.Lane, Is.Not.InRange(segment.Passage[hit.Column], segment.Passage[hit.Column] + 1));
                }
                finally { Object.DestroyImmediate(grid); }
            }
        }

        [Test]
        public void TimedPassCannotInvalidateAnEarlierJumpOrShot()
        {
            var campaign = CampaignPlan.AtIndex(run, 14, 2, "balanced", 9);
            Assert.IsTrue(campaign.Stages[0].IsEnemy("vespa"));
            var route = campaign.Open(14);
            Assert.AreEqual(route.Level.LayoutHash, campaign.Open(14).Level.LayoutHash);
            foreach (var segment in route.Level.Segments)
                Assert.LessOrEqual(segment.Placements.Count(p => p.Rule.Exterior != null), 1);
            Assert.AreEqual(14, Vespa(13).MinimumLevel);
            var cursor = run.LevelProfile.Plan(13, 1, 9).BeginSelection();
            cursor.NextSegment();
            Assert.IsFalse(cursor.TryDraw(out _, r => r.Exterior != null));
        }

        [Test]
        public void VolleyFitsAtAllSpeedsAndRejectsAnOversizedProjectile()
        {
            foreach (int level in new[] { 14, 23, 24, 34, 100 })
            {
                var rule = Vespa(level);
                var s = rule.Stats;
                var flight = rule.Exterior;
                Assert.AreEqual(level < 24 ? 3.5f : level < 34 ? 3.7f : 3.9f, s[Stat.PatrolSpeed], .001);
                Assert.AreEqual(3.5f, flight.Speed);
                Assert.IsFalse(flight.Fits(s, .55f, 1.2f, .5f, .02f));
                Assert.Greater(s[Stat.Detection], run.Traversal.StopDistance + 1);
                foreach (float dt in new[] { .01f, .02f, 1f / 30 })
                foreach (float slope in new[] { 0f, flight.Slope })
                {
                    Assert.IsTrue(flight.Fits(s, .15f, 1.2f, .5f, dt));
                    // Sweep the clock phase across a whole firing interval at both inclinations.
                    double half = .88 - .15 * Math.Sqrt(1 + slope * slope) - .25 * slope;
                    for (int phase = 0; phase <= 100; phase++)
                    {
                        int useful = 0;
                        for (int i = 0; i < s.Integer(Stat.BurstSize); i++)
                        {
                            double t = Math.Ceiling((i + phase / 100d) * s[Stat.BurstSpacing] / dt) * dt;
                            double x = s[Stat.PatrolSpeed] * (t - 5 * s[Stat.BurstSpacing]);
                            if (Math.Abs(x) < half) useful++;
                        }
                        Assert.GreaterOrEqual(useful, 2);
                    }
                }
            }
        }

        [Test]
        public void TwoPassesHaveIndependentWarningsAndARealPause()
        {
            foreach (float dt in new[] { .01f, .02f, 1f / 30 })
            {
                var stats = Vespa(14).Stats;
                var state = new StrafeCycle(stats);
                Assert.IsFalse(state.Step(dt, false));
                Assert.AreEqual(StrafePhase.Waiting, state.Phase);
                int[] shots = new int[2];
                float last = -10;
                for (int tick = 0; tick * dt < 7; tick++)
                {
                    if (!state.Step(dt, true)) continue;
                    float t = tick * dt;
                    int pass = state.Pass - 1;
                    if (shots[pass]++ == 0)
                    {
                        Assert.GreaterOrEqual(t + .00001f, stats[Stat.Warning] + pass * stats[Stat.FireInterval]);
                        Assert.Greater(t - last, 1f);
                        Assert.IsTrue(pass == 0 ? state.Offset < 0 : state.Offset > 0);
                    }
                    last = t;
                }
                Assert.AreEqual(11, shots[0]);
                Assert.AreEqual(11, shots[1]);
                Assert.AreEqual(StrafePhase.Departed, state.Phase);
            }
        }
    }
}

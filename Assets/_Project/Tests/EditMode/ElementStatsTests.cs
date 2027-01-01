using System;
using System.Globalization;
using System.Linq;
using NUnit.Framework;
using SphereCorridor.Corridor;
using SphereCorridor.Combat;
using SphereCorridor.Enemies;
using SphereCorridor.Movement;
using SphereCorridor.Corridor.Generation;
using SphereCorridor.Corridor.Grid;
using SphereCorridor.Progression;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using Stat = SphereCorridor.Corridor.Generation.ElementParameter;

namespace SphereCorridor.Tests.EditMode
{
    public sealed class ElementStatsTests
    {
        private CorridorRunDefinition run;
        private LevelGenerationProfile profile;
        private HazardCatalog hazards;

        [SetUp]
        public void SetUp()
        {
            run = AssetDatabase.LoadAssetAtPath<CorridorRunDefinition>("Assets/_Project/Definitions/Generation/StandardRun.asset");
            profile = Object.Instantiate(run.LevelProfile);
            hazards = Object.Instantiate(profile.Hazards);
            var data = new SerializedObject(profile);
            data.FindProperty("hazards").objectReferenceValue = hazards;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(profile);
            Object.DestroyImmediate(hazards);
        }

        private HazardRule Rule(string id) => hazards.Entries.Single(x => x.Id == id);
        private HazardRule At(string id, int level) => profile.Plan(level, 1, 5).Rules.Single(x => x.Id == id);

        private static string Mod(Stat key, float delta, GrowthFormula curve = GrowthFormula.Constant,
            int from = 1, int cap = 11, int step = 5, bool percent = false) =>
            "{\"enabled\":true,\"parameter\":" + (int)key + ",\"formula\":" + (int)curve +
            ",\"startLevel\":" + from + ",\"capLevel\":" + cap + ",\"stepLevels\":" + step +
            ",\"amount\":" + delta.ToString(CultureInfo.InvariantCulture) + ",\"percent\":" +
            (percent ? "true" : "false") + "}";

        private static void Set(object owner, params string[] mods) =>
            JsonUtility.FromJsonOverwrite("{\"modifiers\":[" + string.Join(",", mods) + "]}", owner);

        [Test]
        public void RamHasItsOwnBudgetAndEscapeWindow()
        {
            var h = run.GeneratePlayable(28, 1, 66).Ordinary(1).Placements.Single(v => v.Rule.Id == "ram_tracker");
            var item = (SegmentPlaceableDefinition)h.Rule.Source;
            Assert.IsTrue(item.Sentry.RamAttack);
            Assert.AreEqual(6, h.Rule.Cost);
            Assert.AreEqual(18f, h.Rule.Stats[Stat.RamSpeed]);
            Assert.AreEqual(1.35f, h.Rule.Stats[Stat.RamWarning]);
            Assert.IsTrue(run.Traversal.CanDodge(item.Sentry, h.Rule.Weapon, h.Rule.Stats));
        }

        [Test]
        public void SpecialistsRequireARealTeamAndRecordTheFullCost()
        {
            foreach (var sample in new[] { (30, 33, "scout"), (32, 8, "support_drone"), (35, 362, "coordinator") })
            {
                var course = run.GeneratePlayable(sample.Item1, 1, sample.Item2);
                var segment = course.Ordinary(1);
                var helper = segment.Placements.Single(v => v.Rule.Id == sample.Item3);
                Assert.IsTrue(helper.Rule.Unit.Specialist);
                Assert.IsNull(helper.Rule.Weapon);
                foreach (string id in helper.Rule.RequiredHazards)
                    Assert.AreEqual(1, segment.Placements.Count(v => v.Rule.Id == id));
                Assert.AreEqual(segment.Spent, segment.Placements.Sum(v => v.Rule.Cost));
                Assert.AreEqual(segment.Spent + segment.Remaining, segment.Budget + segment.Overrun);
                var grid = segment.CreateBlueprint();
                try { Assert.IsTrue(grid.IsValid(out string issue), issue); }
                finally { Object.DestroyImmediate(grid); }
                if (sample.Item3 != "coordinator") continue;
                Assert.AreEqual(15, segment.Budget);
                Assert.AreEqual(16, segment.Spent);
                Assert.AreEqual(1, segment.Overrun);
                Assert.AreEqual(0, segment.Remaining);
                Assert.IsTrue(segment.Placements.Any(v => v.Draw.RequiredBy == "coordinator"));
                var replay = run.GeneratePlayable(35, 1, 362);
                Assert.AreEqual(course.Level.RunHash, replay.Level.RunHash);
                Assert.GreaterOrEqual(course.Level.OverrunRisk, 1L);
            }
        }

        [Test]
        public void UnknownDuplicateAndCircularRequirementsFailBeforeGeneration()
        {
            foreach (string ids in new[] { "\"missing\"", "\"gap\",\"gap\"", "\"scout\"" })
            {
                JsonUtility.FromJsonOverwrite("{\"requiredHazards\":[" + ids + "]}", Rule("tracker"));
                Assert.Throws<InvalidOperationException>(() => profile.Plan(35, 1, 5));
            }
        }

        [Test]
        public void DependenciesWorkOutsideEnemiesAndNeverIgnoreUnlocks()
        {
            JsonUtility.FromJsonOverwrite("{\"requiredHazards\":[\"tracker\"]}", Rule("gap"));
            var plan = profile.Plan(10, 1, 5);
            var cursor = plan.BeginSelection();
            cursor.NextSegment();
            int gap = plan.Rules.ToList().FindIndex(v => v.Id == "gap");
            Assert.AreEqual(HazardExclusion.Dependency, cursor.Evaluate(gap, out int weight));
            Assert.AreEqual(0, weight);
            Assert.AreEqual(plan.Budgets[0], cursor.Remaining);
        }

        [Test]
        public void SharedAndTransitiveDependenciesAreChargedOnce()
        {
            JsonUtility.FromJsonOverwrite("{\"requiredHazards\":[\"damage_tile\",\"freight_case\"]}", Rule("gap"));
            JsonUtility.FromJsonOverwrite("{\"requiredHazards\":[\"freight_case\"]}", Rule("damage_tile"));
            var plan = profile.Plan(35, 1, 5);
            var cursor = plan.BeginSelection();
            cursor.NextSegment();
            Assert.IsTrue(cursor.TryDraw(out _, x => x.Id == "freight_case"));
            Assert.IsTrue(cursor.TryDraw(out _, x => x.Id == "gap"));
            int sum = plan.Rules.Where(x => x.Id == "freight_case" || x.Id == "damage_tile" || x.Id == "gap")
                .Sum(x => x.Cost);
            Assert.AreEqual(sum, plan.Budgets[0] - cursor.Remaining + cursor.Overrun);
        }

        [Test]
        public void ImpossiblePairLeavesBothGridAndBudgetIntact()
        {
            JsonUtility.FromJsonOverwrite("{\"requiredHazards\":[\"ram_tracker\"]}", Rule("tracker"));
            var plan = profile.Plan(35, 1, 7);
            var cursor = new SegmentComposer(plan, run.Layout, run.Traversal);
            Assert.IsTrue(cursor.NextSegment());
            int budget = cursor.Remaining;
            int tracker = plan.Rules.ToList().FindIndex(x => x.Id == "tracker");
            Assert.AreEqual(HazardExclusion.Space, cursor.Evaluate(tracker, out _));
            Assert.AreEqual(0, cursor.Snapshot().Placements.Count);
            Assert.AreEqual(budget, cursor.Remaining);
        }

        [Test]
        public void ChargeLimitUsesTheTableAndStopsAtTheCap()
        {
            foreach (int level in new[] { 28, 37, 38, 47, 48, 60 })
            {
                var stats = At("ram_tracker", level).Stats;
                Assert.AreEqual(level < 38 ? 2 : level < 48 ? 3 : 4, stats.Integer(Stat.RamAttempts));
                Assert.AreEqual(.55f, stats[Stat.RamRecovery]);
            }
            Assert.IsFalse(At("tracker", 38).Stats.Has(Stat.RamAttempts));
            Set(Rule("ram_tracker"), Mod(Stat.RamAttempts, 9));
            Assert.Throws<InvalidOperationException>(() => At("ram_tracker", 28));
        }

        [Test]
        public void CancelledWarningIsFreeButNeitherRecoveryNorResetRefundsALaunch()
        {
            var charge = new RamCharge(1.35f, 18f, 2, .55f);
            charge.Begin(Vector3.one);
            charge.Step(default, 1f);
            charge.Cancel();
            Assert.IsTrue(charge.Ready);
            Assert.AreEqual(0, charge.Used);
            for (int attempt = 1; attempt <= 2; ++attempt)
            {
                charge.Begin(Vector3.one);
                charge.Step(default, 1.36f);
                Assert.IsTrue(charge.Moving);
                charge.Cancel();
                charge.Cancel();
                Assert.AreEqual(attempt, charge.Used);
                charge.Recover(.5f);
                charge.Begin(Vector3.one);
                Assert.IsFalse(charge.Active);
                charge.Recover(.06f);
            }
            charge.Begin(Vector3.one);
            Assert.IsFalse(charge.Active || charge.Ready);
        }

        [Test]
        public void ReportsExpireAndStayLocalToTheSegment()
        {
            var channel = new SegmentSightings();
            var observer = new object();
            var listener = new object();
            channel.Confirm(observer, Vector3.one, 4f);
            Assert.IsFalse(channel.Read(observer, 4f, out _));
            Assert.IsFalse(new SegmentSightings().Read(listener, 4f, out _));
            Assert.IsTrue(channel.Read(listener, 5f, out var point));
            Assert.AreEqual(Vector3.one, point);
            Assert.IsFalse(channel.Read(listener, 5.21f, out _));
            channel.Confirm(observer, Vector3.one, 6f);
            channel.Clear();
            Assert.IsFalse(channel.Read(listener, 6f, out _));
        }

        [Test]
        public void AllGuardiansHaveASecondPhaseWithinTheInitialPatrol()
        {
            foreach (var level in new[] { 5, 15, 20, 25, 30 })
            foreach (var final in new[] { false, true })
            {
                var stats = run.Arena.Resolve(final, level);
                Assert.AreEqual(.5f, stats[Stat.PhaseThreshold]);
                Assert.AreEqual(1f, stats[Stat.PhasePause]);
                Assert.AreEqual(.65f, stats[Stat.PhaseRadius]);
            }
        }

        [Test]
        public void LostSightDoesNotRevealTheCurrentPosition()
        {
            var senses = new HunterCycle(.2f, .65f);
            var point = new Vector3(3, 0, 4);
            senses.Observe(.1f, true, point);
            Assert.IsFalse(senses.Confirmed);
            senses.Observe(.12f, true, point);
            Assert.IsTrue(senses.Confirmed);
            senses.Observe(.2f, false, Vector3.one);
            Assert.AreEqual(point, senses.LastSeen);
            Assert.IsFalse(senses.Confirmed);
            Assert.AreEqual(.45f, senses.Recall, .0001f);
            senses.Observe(.5f, false, default);
            Assert.AreEqual(0, senses.Recall);
        }

        [Test]
        public void ContinuousContactIsNotLimitedByTheOldTimer()
        {
            var senses = new HunterCycle(.2f, .65f);
            for (int i = 0; i < 500; ++i) senses.Observe(.02f, true, Vector3.one);
            Assert.IsTrue(senses.Confirmed);
            senses.Reset();
            Assert.IsFalse(senses.Confirmed);
            Assert.AreEqual(default(Vector3), senses.LastSeen);
        }

        [Test]
        public void TrackerReservesSpawnSpaceAndHasAReachableAlarm()
        {
            foreach (int seed in new[] {90, 9, 110})
            {
                var segment = run.GeneratePlayable(22, 1, seed).Ordinary(1);
                var h = segment.Placements.Single(v => v.Rule.Id == "tracker");
                var item = (SegmentPlaceableDefinition)h.Rule.Source;
                Assert.AreEqual(PatrolStyle.Hunt, item.Sentry.Style);
                Assert.AreEqual(5, h.Rule.Cost);
                Assert.IsTrue(run.Traversal.CanDodge(item.Sentry, h.Rule.Weapon, h.Rule.Stats));
                Assert.LessOrEqual(2 * h.Rule.Stats[Stat.HuntReach] + item.LocalScale.x, 2 * h.Footprint.width);
                for (int col = h.Footprint.xMin; col < h.Footprint.xMax; col++)
                    Assert.IsTrue(segment.Passage[col] + 1 < h.Footprint.yMin ||
                        segment.Passage[col] >= h.Footprint.yMax);
                var grid = segment.CreateBlueprint();
                try { Assert.IsTrue(grid.IsValid(out string issue), issue); }
                finally { Object.DestroyImmediate(grid); }
                if (seed == 90) continue;
                var panel = segment.Placements.Single(v => v.Rule.Id == "noisy_panel");
                Assert.GreaterOrEqual(2 * (h.Footprint.xMin - panel.Column),
                    run.Traversal.WarningDistance + run.Traversal.Extent);
                Assert.Less(2 * (h.Column - panel.Column), panel.Rule.Stats[Stat.SoundRadius]);
            }
        }

        [Test]
        public void ATrackerOnTheSecondExitIsAbsentFromTheFirst()
        {
            var route = run.GeneratePlayable(22, 1, 76);
            var split = new SplitJourney(route, 10f, run.Traversal.Extent);
            Assert.AreEqual(2, split.ExitCount);
            int next = split.ForkIndex + 1;
            Assert.IsFalse(split.RouteFor(0).Ordinary(next).Placements.Any(h => h.Rule.Id == "tracker"));
            Assert.IsTrue(split.RouteFor(1).Ordinary(next).Placements.Any(h => h.Rule.Id == "tracker"));
            Assert.IsTrue(split.TryCommit(split.CommitX, 0f));
            Assert.AreEqual(0, split.Choice);
            Assert.IsFalse(split.Selected.Ordinary(next).Placements.Any(h => h.Rule.Id == "tracker"));
        }

        [Test]
        public void HuntModifiersAreScopedAndBounded()
        {
            Assert.IsFalse(At("weaver", 22).Stats.Has(Stat.HuntReach));
            Assert.AreEqual(5, At("tracker", 30).Stats.Integer(Stat.Integrity));
            Set(Rule("tracker"), Mod(Stat.TailSpeed, 1f));
            Assert.AreEqual(10f, At("tracker", 22).Stats[Stat.TailSpeed]);
            Set(Rule("tracker"), Mod(Stat.HuntReach, 1f));
            Assert.Throws<InvalidOperationException>(() => At("tracker", 22));
        }

        [Test]
        public void WebSlowsBeforeLockingAndAlwaysReleases()
        {
            var rule = At("weaver", 15);
            float slow = rule.Stats[Stat.SlowTime], hold = rule.Stats[Stat.LockTime];
            Assert.AreEqual(1f, WebRestraint.Factor(0, slow, hold));
            Assert.AreEqual(.5f, WebRestraint.Factor(.5f * slow, slow, hold), .0001f);
            Assert.AreEqual(0f, WebRestraint.Factor(slow + .5f * hold, slow, hold));
            Assert.AreEqual(1f, WebRestraint.Factor(slow + hold, slow, hold));
            Set(Rule("weaver"), Mod(Stat.LockTime, 2));
            Assert.Throws<InvalidOperationException>(() => At("weaver", 15));
        }

        [Test]
        public void AllPatrolsCanAppearInTheFirstStretchAndLeaveAPassage()
        {
            foreach (var sample in new[] { (15, 20, "weaver", ShotPattern.Web, 4),
                (18, 7, "bulwark", ShotPattern.Seeker, 6), (21, 39, "phase_core", ShotPattern.Radial, 7) })
            {
                var route = run.GeneratePlayable(sample.Item1, 1, sample.Item2);
                var segment = route.Ordinary(1);
                var h = segment.Placements.Single(v => v.Rule.Id == sample.Item3);
                var item = (SegmentPlaceableDefinition)h.Rule.Source;
                Assert.AreEqual(sample.Item4, h.Rule.Weapon.Pattern);
                Assert.AreEqual(sample.Item5, h.Rule.Cost);
                Assert.That(h.Rule.DropPercent, Is.GreaterThan(0));
                Assert.IsTrue(run.Traversal.CanDodge(item.Sentry, h.Rule.Weapon, h.Rule.Stats));
                Assert.LessOrEqual(item.LocalScale.z + 2 * h.Rule.Stats[Stat.PatrolRadius], 2 * h.Footprint.height);
                int free = segment.Passage[h.Column];
                Assert.IsTrue(free + 1 < h.Footprint.yMin || free >= h.Footprint.yMax);
                var grid = segment.CreateBlueprint();
                try
                {
                    Assert.IsTrue(grid.IsValid(out string issue), issue);
                    Assert.AreSame(item, grid.GetContentCell(h.Column, h.Lane).Definition);
                }
                finally { Object.DestroyImmediate(grid); }
            }
        }

        [Test]
        public void BothArenaRolesRotateWithoutChargingOrdinaryRiskTwice()
        {
            string[] names = { "weaver", "bulwark", "phase_core", "sentry_drone" };
            for (int i = 0; i < names.Length; ++i)
            {
                int level = 15 + i * 5;
                Assert.AreEqual(names[i], run.Arena.HullAt(true, level).StableId);
                Assert.AreEqual(names[(i + 1) % names.Length], run.Arena.HullAt(false, level).StableId);
                var gun = run.Arena.PatrolAt(true, level).Weapon;
                var final = run.Arena.Resolve(true, level);
                Assert.AreEqual(final.Integer(Stat.BaseRisk) + gun.RiskBonus,
                    run.Arena.ExtraRisk(run.LevelProfile.Plan(level, 1, 12)));
                Assert.Greater(run.Arena.Resolve(false, level)[Stat.Integrity], 0);
            }
            Assert.AreEqual(12, run.Arena.PatrolAt(true, 25).Weapon.Rays);
            Assert.AreEqual(30f, 360f / At("phase_core", 21).Weapon.Rays);
        }

        [Test]
        public void MovementAndGuidanceModifiersAffectOnlyTheirOwnRows()
        {
            Set(Rule("brake_tile"), Mod(Stat.SpeedFactor, .1f));
            Set(Rule("launcher_tile"), Mod(Stat.LaunchSpeed, 1));
            Set(Rule("bulwark"), Mod(Stat.TurnRate, 3));
            Assert.AreEqual(.5f, At("brake_tile", 18).Stats[Stat.SpeedFactor], .001f);
            Assert.AreEqual(12f, At("launcher_tile", 18).Stats[Stat.LaunchSpeed]);
            Assert.AreEqual(47f, At("bulwark", 18).Stats[Stat.TurnRate]);
            Assert.AreEqual(44f, At("bulwark", 18).Weapon.TurnRate);
            Assert.IsFalse(At("phase_core", 21).Stats.Has(Stat.TrackingTime));
        }

        [Test]
        public void EveryEnemyHasSharedCombatFieldsAndOnlyCompatibleOptions()
        {
            var plan = profile.Plan(20, 1, 2201);
            var soldiers = plan.Rules.Where(x => x.Weapon != null).Select(x => x.Stats)
                .Concat(new[] { run.Arena.Resolve(false, 20), run.Arena.Resolve(true, 20) }).ToArray();
            Assert.GreaterOrEqual(soldiers.Length, 6);
            foreach (var stats in soldiers)
                foreach (var key in new[] { Stat.BaseRisk, Stat.Integrity, Stat.ContactDamage, Stat.Damage,
                    Stat.Warning, Stat.MinimumShotDistance, Stat.Detection, Stat.FireInterval,
                    Stat.ShotLifetime, Stat.DropPercent })
                    Assert.IsTrue(stats.Has(key), stats.Id + " " + key);
            foreach (var r in plan.Rules)
                foreach (var key in new[] { Stat.BaseRisk, Stat.Weight, Stat.Quota, Stat.Cooldown })
                    Assert.IsTrue(r.Stats.Has(key), r.Id);
            Assert.IsFalse(At("sentry_laser", 20).Stats.Has(Stat.ShotSpeed));
            Assert.IsFalse(At("turret_burst", 20).Stats.Has(Stat.PatrolRadius));
            Assert.IsTrue(At("turret_burst", 20).Stats.Has(Stat.BurstSize));
            Assert.IsFalse(At("gap", 20).Stats.Has(Stat.Integrity));
        }

        [Test]
        public void FormulasStartAtTheRightBoundarySaturateAndDoNotMutateOtherVariants()
        {
            Set(Rule("sentry_drone"), Mod(Stat.Integrity, 1, GrowthFormula.Steps),
                Mod(Stat.BaseRisk, 1, GrowthFormula.Steps), Mod(Stat.Damage, 1, GrowthFormula.Linear),
                Mod(Stat.DropPercent, -1, GrowthFormula.Quadratic, 1, 6), Mod(Stat.Quota, 1, from: 6));
            var early = At("sentry_drone", 5);
            Assert.AreEqual(3, early.Stats[Stat.Integrity]);
            Assert.AreEqual(1, early.MaximumPerSegment);
            Assert.AreEqual(4, At("sentry_drone", 6).Stats[Stat.Integrity]);
            var late = At("sentry_drone", 30);
            Assert.AreEqual(5, late.Cost);
            Assert.AreEqual(2, late.MaximumPerSegment);
            Assert.AreEqual(45, late.DropPercent);
            Assert.AreEqual(11, late.Stats[Stat.Damage]);
            Assert.AreEqual(3, At("sentry_laser", 30).Stats[Stat.Integrity]);
            Assert.AreEqual(1, late.Weapon.Damage);
            Assert.AreEqual(3, early.Cost);
        }

        [Test]
        public void PercentagesUseTheOriginalValueAndRoundOnlyOnce()
        {
            Set(Rule("turret_burst"), Mod(Stat.BaseRisk, 10, percent: true), Mod(Stat.BaseRisk, 10, percent: true),
                Mod(Stat.ContactDamage, 50, percent: true), Mod(Stat.ContactDamage, 1),
                Mod(Stat.Weight, -100, percent: true), Mod(Stat.Cooldown, 2));
            var resolved = At("turret_burst", 19);
            Assert.AreEqual(5, resolved.BaseCost);
            Assert.AreEqual(7, resolved.Cost);
            Assert.AreEqual(2.5f, resolved.Stats[Stat.ContactDamage]);
            Assert.AreEqual(0, resolved.WeightAt(19));
            Assert.AreEqual(Rule("turret_burst").CooldownSegments + 2, resolved.CooldownSegments);
        }

        [Test]
        public void ModifiedWallUsesSameWidthInGridAndReservation()
        {
            Set(Rule("closing_wall_trap"), Mod(Stat.HoldTime, 1));
            var level = GeneratedLevel.Generate(profile, run.Layout, run.Traversal, 18, 1, 137);
            var segment = level.Segments[0];
            var pair = segment.Placements.Single(x => x.IsWallPair);
            var grid = segment.CreateBlueprint();
            try
            {
                var walls = grid.GetNearBoundary(pair.Column).Stats.Walls;
                Assert.AreSame(walls, grid.GetFarBoundary(pair.Column).Stats.Walls);
                Assert.AreEqual(63, walls.SweptMask(6));
                Assert.AreEqual(2.2f, walls.HoldSeconds, .001f);
                Assert.IsTrue(grid.IsValid(out var error), error);
            }
            finally { Object.DestroyImmediate(grid); }
        }

        [Test]
        public void IncompatibleTargetsAndUnsafeSettingsAreRejected()
        {
            Set(Rule("gap"), Mod(Stat.Damage, 2));
            Assert.Throws<InvalidOperationException>(() => profile.Plan(20, 1, 5));
            Set(Rule("gap"));
            Set(Rule("closing_wall_trap"), Mod(Stat.TravelTime, -1));
            Assert.Throws<InvalidOperationException>(() => profile.Plan(20, 1, 5));
            Set(Rule("closing_wall_trap"), Mod(Stat.Detection, -1));
            Assert.IsFalse(run.Traversal.CanStopBefore(At("closing_wall_trap", 20).Stats.Walls));
            Set(Rule("turret_burst"), Mod(Stat.BurstSize, 3));
            Assert.Throws<InvalidOperationException>(() => profile.Plan(20, 1, 5));
            Set(Rule("turret_burst"), Mod(Stat.Weight, 2, GrowthFormula.Steps, step: 0));
            Assert.Throws<InvalidOperationException>(() => profile.Plan(20, 1, 5));
        }

        [Test]
        public void FloorsPanelsGatesAndObstaclesUseTheSameEvaluator()
        {
            Set(Rule("damage_tile"), Mod(Stat.Damage, 1));
            Set(Rule("slippery_tile"), Mod(Stat.Grip, -.05f));
            Set(Rule("propulsion_tile"), Mod(Stat.SpeedGain, 1));
            Set(Rule("fragile_deck"), Mod(Stat.Duration, 1));
            Set(Rule("shield_disruptor_tile"), Mod(Stat.Duration, 1));
            Set(Rule("noisy_panel"), Mod(Stat.SoundRadius, 1));
            Set(Rule("flush_panel"), Mod(Stat.Integrity, 1));
            Set(Rule("retracting_gate"), Mod(Stat.TravelTime, 1));
            Set(Rule("freight_case"), Mod(Stat.ContactDamage, 1));
            Set(Rule("breakaway_rail"), Mod(Stat.Integrity, 2));
            Set(Rule("sentry_drone"));
            Set(Rule("turret_burst"));
            Set(Rule("closing_wall_trap"));
            var rows = profile.Plan(20, 1, 5).Rules;
            var changed = rows.Where(r => r.Stats.Parameters.Any(key =>
                r.Stats[key] != r.Preview(20, true)[key])).ToArray();
            Assert.AreEqual(10, changed.Length);
            var rail = rows.Single(x => x.Id == "breakaway_rail");
            Assert.AreEqual(5, run.Traversal.RequiredShots((SegmentPlaceableDefinition)rail.Source, rail.Stats));
        }

        [Test]
        public void GuardianModifiersAffectOnlyRequestedRoleAndItsArenaEconomy()
        {
            var temp = Object.Instantiate(run);
            try
            {
                JsonUtility.FromJsonOverwrite("{\"finalModifiers\":[" + Mod(Stat.Integrity, 2) + "," +
                    Mod(Stat.BaseRisk, 3) + "," + Mod(Stat.DropPercent, 100) + "]}", temp.Arena);
                Assert.AreEqual(17, temp.Arena.Resolve(true, 5)[Stat.Integrity]);
                Assert.AreEqual(9, temp.Arena.Resolve(false, 5)[Stat.Integrity]);
                Assert.AreEqual(13, temp.Arena.ExtraRisk(profile.Plan(5, 1, 5)));
                Assert.AreEqual(100, temp.Arena.Resolve(true, 5)[Stat.DropPercent]);
            }
            finally { Object.DestroyImmediate(temp); }
        }

        [Test]
        public void BonusQuantityChangesOnlyNewPickups()
        {
            var catalog = Object.Instantiate(hazards.Bonuses);
            try
            {
                var laser = catalog.Find(BonusKind.Laser);
                Set(laser, Mod(Stat.Amount, 2, GrowthFormula.Steps));
                var bag = new BonusInventory(catalog, new[] { new BonusBalance(laser.Id, 1) },
                    new LevelBonuses(catalog, 11));
                Assert.AreEqual(1, bag.Get(BonusKind.Laser));
                Assert.IsTrue(bag.Add(laser));
                Assert.AreEqual(17, bag.Get(BonusKind.Laser));
            }
            finally { Object.DestroyImmediate(catalog); }
        }

        [Test]
        public void FutureRuleChangeInvalidatesRecordingBeforeItsFirstActivation()
        {
            Set(Rule("sentry_drone"));
            var before = GeneratedLevel.Generate(profile, run.Layout, run.Traversal, 19, 1, 5);
            Set(Rule("sentry_drone"), Mod(Stat.Damage, 1, from: 30));
            var after = GeneratedLevel.Generate(profile, run.Layout, run.Traversal, 19, 1, 5);
            Assert.AreEqual(before.LayoutHash, after.LayoutHash);
            Assert.AreNotEqual(before.RunHash, after.RunHash);
        }
    }
}

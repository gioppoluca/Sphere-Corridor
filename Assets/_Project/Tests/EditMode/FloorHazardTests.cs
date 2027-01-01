using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SphereCorridor.Corridor;
using SphereCorridor.Corridor.Generation;
using SphereCorridor.Corridor.Grid;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SphereCorridor.Tests.EditMode
{
    public sealed class FloorHazardTests
    {
        private CorridorRunDefinition run;

        [SetUp]
        public void SetUp() => run = AssetDatabase.LoadAssetAtPath<CorridorRunDefinition>(
            "Assets/_Project/Definitions/Generation/StandardRun.asset");

        [Test]
        public void PhaseDeckHasIndependentDurationsAndGatesReportTheActualTransition()
        {
            var cycle = new MechanismCycle(2, 1, 3, 5);
            Assert.IsTrue(cycle.Active);
            Assert.AreEqual(2, cycle.Remaining, .001f);
            cycle = new MechanismCycle(5, 1, 3, 5);
            Assert.AreEqual(4, cycle.Remaining, .001f);
            Assert.IsFalse(cycle.Active || cycle.Warning);
            var gate = new GateCycle(2, .5f, 3, 1);
            Assert.AreEqual(2, gate.Remaining, .001f);
            gate.Step(2.25f, false);
            Assert.IsTrue(gate.Opening);
            Assert.AreEqual(.25f, gate.Remaining, .001f);
            gate.Step(3.5f, false);
            Assert.IsTrue(gate.Warning);
            Assert.AreEqual(.75f, gate.Remaining, .001f);
            gate.Step(.1f, true);
            Assert.AreEqual(1, gate.Remaining, .001f);
            gate.Step(1.25f, false);
            Assert.IsTrue(gate.Closing);
            Assert.AreEqual(.25f, gate.Remaining, .001f);
        }

        [Test]
        public void StrokesStartWithWarningAndReturnToRest()
        {
            var first = new MechanismCycle(0, 1, 2, 1);
            Assert.IsTrue(first.Warning);
            Assert.IsFalse(first.Active);
            Assert.AreEqual(0f, first.Lift);
            var peak = new MechanismCycle(2, 1, 2, 1);
            Assert.IsTrue(peak.Active);
            Assert.AreEqual(1f, peak.Lift);
            Assert.AreEqual(2.04f, peak.TrackPosition, .001f);
            var rest = new MechanismCycle(3, 1, 2, 1);
            Assert.IsFalse(rest.Warning || rest.Active);
            Assert.AreEqual(0f, rest.Lift);
            Assert.AreEqual(first.TrackPosition, rest.TrackPosition);
            Assert.IsTrue(new MechanismCycle(4, 1, 2, 1).Warning);
            Assert.IsFalse(new ReturnSettings { warning = .1f, speed = 11, range = 26 }.Valid);
        }

        [Test]
        public void MechanismExamplesAreReachableAndPayTheirCost()
        {
            var examples = new (int level, int seed, string id)[]
            {
                (20, 160, "return_block"),
                (28, 116, "return_panel"),
                (24, 33, "spike_deck"),
                (30, 115, "folding_deck"),
                (24, 199, "phase_deck"),
                (30, 9, "pulse_fence"),
                (24, 56, "switch_fence"),
                (24, 96, "rising_saw"),
                (24, 81, "sliding_saw"),
                (35, 44, "rolling_crusher"),
                (19, 8, "smoke_vent"),
            };
            foreach (var sample in examples)
            {
                var stage = run.GeneratePlayable(sample.level, 1, sample.seed).Ordinary(1);
                var item = stage.Placements.Single(v => v.Rule.Id == sample.id);
                Assert.Greater(item.Rule.Cost, 0);
                Assert.AreEqual(stage.Budget - stage.Remaining, stage.Placements.Sum(v => v.Rule.Cost));
                var grid = stage.CreateBlueprint();
                try { Assert.IsTrue(grid.IsValid(out string issue), issue); }
                finally { Object.DestroyImmediate(grid); }
                if (!(item.Rule.Source is SegmentPlaceableDefinition device)) continue;
                Assert.IsTrue(device.IsDevice);
                var area = item.Footprint;
                Assert.AreEqual(MechanismCycle.Columns(device.Device), area.width);
                Assert.AreEqual(MechanismCycle.Lanes(device.Device), area.height);
                for (int x = area.xMin; x < area.xMax; ++x)
                {
                    if (device.IsField)
                    {
                        Assert.AreEqual(Crossing.Wait, stage.Traversal.Action);
                        Assert.AreEqual(2, stage.Passage[x]);
                    }
                    else Assert.IsTrue(area.yMax <= stage.Passage[x] || area.yMin > stage.Passage[x] + 1);
                }
            }
        }

        [Test]
        public void EachSurfaceHasADistinctSignAndItsOwnSupport()
        {
            var rules = run.LevelProfile.Plan(9, 1, 1).Rules;
            var tiles = rules.Select(r => r.Source).OfType<FloorTileDefinition>().Where(t => t.IsSpecial).ToArray();
            Assert.AreEqual(9, tiles.Length);
            Assert.AreEqual(9, tiles.Select(t => t.Effect).Distinct().Count());
            Assert.AreEqual(9, tiles.Select(t => t.Symbol).Distinct().Count());
            foreach (var tile in tiles)
            {
                Assert.IsTrue(tile.IsValid(out var reason), reason);
                Assert.IsFalse(tile.MergeAdjacentCells);
                Assert.IsFalse(tile.IsSafeSupport);
                Assert.IsTrue(tile.IsWalkable);
            }
        }

        [Test]
        public void ActiveFloorCannotMasqueradeAsStaticSupport()
        {
            var sample = run.LevelProfile.Plan(4, 1, 42).Rules.Single(r => r.Id == "slippery_tile");
            var tile = Object.Instantiate((FloorTileDefinition)sample.Source);
            try
            {
                JsonUtility.FromJsonOverwrite("{\"grip\":1}", tile);
                Assert.IsFalse(tile.IsValid(out _));
                JsonUtility.FromJsonOverwrite("{\"grip\":0.3,\"mergeAdjacentCells\":true}", tile);
                Assert.IsFalse(tile.IsValid(out _));
            }
            finally { Object.DestroyImmediate(tile); }
        }

        [Test]
        public void EachTilePaysOnceAndLeavesADoubleLaneBypass()
        {
            var seen = new HashSet<FloorEffect>();
            foreach (int seed in new[] { 1, 5, 37, 2201 })
            {
                var layout = run.Generate(16, 1, seed).Level;
                foreach (var segment in layout.Segments)
                {
                    Assert.AreEqual(segment.Budget - segment.Remaining, segment.Placements.Sum(h => h.Rule.Cost));
                    var grid = segment.CreateBlueprint();
                    try
                    {
                        Assert.IsTrue(grid.IsValid(out var reason), reason);
                        foreach (var h in segment.Placements)
                        {
                            if (!(h.Rule.Source is FloorTileDefinition tile) || !tile.IsSpecial) continue;
                            seen.Add(tile.Effect);
                            Assert.AreSame(tile, grid.GetFloorCell(h.Column, h.Lane).Definition);
                            Assert.That(h.Column, Is.InRange(run.Layout.EntryColumns, 19 - run.Layout.ExitColumns));
                            Assert.That(h.Lane, Is.Not.InRange(segment.Passage[h.Column], segment.Passage[h.Column] + 1));
                            if (tile.Effect == FloorEffect.Propulsion || tile.Effect == FloorEffect.Slippery ||
                                tile.Effect == FloorEffect.Launcher || tile.Effect == FloorEffect.Brake)
                            {
                                Assert.GreaterOrEqual((19 - h.Column) * 2f, run.Traversal.StopDistance);
                                Assert.IsFalse(segment.Placements.Any(next => next.Column > h.Column &&
                                    next.Column - h.Column <= 6 && System.Math.Abs(next.Lane - h.Lane) <= 1));
                            }
                        }
                    }
                    finally { Object.DestroyImmediate(grid); }
                }
            }
            Assert.AreEqual(8, seen.Count);
        }

        [Test]
        public void AlarmRequiresAnAudibleForwardPatrol()
        {
            int alarms = 0;
            foreach (int level in new[] { 9, 20 })
            for (int seed = 0; seed < 12; seed++)
            {
                foreach (var segment in run.Generate(level, 1, seed).Level.Segments)
                foreach (var h in segment.Placements.Where(h => h.Rule.Id == "noisy_panel"))
                {
                    alarms++;
                    float range = ((FloorTileDefinition)h.Rule.Source).SoundRadius;
                    Assert.IsTrue(segment.Placements.Any(other =>
                    {
                        if (!(other.Rule.Source is SegmentPlaceableDefinition item) ||
                            item.Sentry == null || item.Sentry.FixedMount || other.Column <= h.Column) return false;
                        float dx = 2 * (other.Column - h.Column);
                        float dz = 2 * (other.Lane - h.Lane) + other.Footprint.height - 1;
                        return dx * dx + dz * dz <= range * range;
                    }));
                }
            }
            Assert.Greater(alarms, 0);
        }

        [Test]
        public void FirstStretchCanExerciseEveryEffectWithoutEditingAssets()
        {
            var a = run.GeneratePlayable(9, 1, 1);
            var b = run.GeneratePlayable(9, 1, 5);
            var entries = new[] { a, b, run.GeneratePlayable(15, 1, 14), run.GeneratePlayable(16, 1, 25),
                run.GeneratePlayable(24, 1, 199) }.SelectMany(route => route.Ordinary(1).Placements)
                .Select(p => p.Rule.Source).OfType<FloorTileDefinition>().Where(t => t.IsSpecial);
            Assert.AreEqual(9, entries.Select(t => t.Effect).Distinct().Count());
        }
    }
}

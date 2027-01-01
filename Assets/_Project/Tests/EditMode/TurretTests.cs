using System.Linq;
using NUnit.Framework;
using SphereCorridor.Corridor;
using SphereCorridor.Corridor.Grid;
using SphereCorridor.Enemies;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SphereCorridor.Tests.EditMode
{
    public sealed class TurretTests
    {
        private CorridorRunDefinition run;

        [SetUp]
        public void SetUp() => run = AssetDatabase.LoadAssetAtPath<CorridorRunDefinition>(
            "Assets/_Project/Definitions/Generation/StandardRun.asset");

        [Test]
        public void BothVariantsFitOneCellAndChargeTheirOwnCost()
        {
            Check("turret_pulse", 12, 18, 1, 4);
            Check("turret_burst", 16, 7, 3, 6);
        }

        [Test]
        public void LevelGatesAndCooldownApplySeparatelyToBothWeapons()
        {
            foreach (var id in new[] { "turret_pulse", "turret_burst" })
            {
                int level = id == "turret_pulse" ? 12 : 16;
                var early = run.LevelProfile.Plan(level - 1, 1, 6).BeginSelection();
                early.NextSegment();
                Assert.IsFalse(early.TryDraw(out _, r => r.Id == id));
                var cursor = run.LevelProfile.Plan(level, 1, 6).BeginSelection();
                cursor.NextSegment();
                Assert.IsTrue(cursor.TryDraw(out _, r => r.Id == id));
                cursor.NextSegment();
                Assert.IsFalse(cursor.TryDraw(out _, r => r.Id == id));
                cursor.NextSegment();
                Assert.IsTrue(cursor.TryDraw(out _, r => r.Id == id));
            }
        }

        private void Check(string id, int level, int seed, int count, int cost)
        {
            var course = run.GeneratePlayable(level, 1, seed);
            var segment = course.Ordinary(1);
            var entry = segment.Placements.Single(p => p.Rule.Id == id);
            var item = (SegmentPlaceableDefinition)entry.Rule.Source;
            Assert.That(entry.Rule.MinimumLevel, Is.EqualTo(level));
            Assert.That(entry.Rule.Cost, Is.EqualTo(cost));
            Assert.That(segment.Budget - segment.Remaining, Is.EqualTo(segment.Placements.Sum(h => h.Rule.Cost)));
            Assert.That(entry.Footprint.width * entry.Footprint.height, Is.EqualTo(1));
            Assert.That(entry.Lane, Is.Not.InRange(segment.Passage[entry.Column], segment.Passage[entry.Column] + 1));
            Assert.IsTrue(item.Sentry.FixedMount);
            Assert.That(item.Sentry.VolleySize, Is.EqualTo(count));
            Assert.IsTrue(run.Traversal.CanDodge(item.Sentry));
            var grid = segment.CreateBlueprint();
            try
            {
                Assert.IsTrue(grid.IsValid(out var reason), reason);
                Assert.AreSame(item, grid.GetContentCell(entry.Column, entry.Lane).Definition);
            }
            finally { Object.DestroyImmediate(grid); }
            Assert.That(run.GeneratePlayable(level, 1, seed).Level.LayoutHash, Is.EqualTo(course.Level.LayoutHash));
        }

        [Test]
        public void RejectsAVolleyThatOutlastsItsApproachEvenIfFirstShotIsSafe()
        {
            var rules = run.LevelProfile.Plan(16, 1, 6).Rules;
            var pulse = Object.Instantiate(((SegmentPlaceableDefinition)rules.Single(x => x.Id == "turret_pulse").Source).Sentry);
            var burst = Object.Instantiate(((SegmentPlaceableDefinition)rules.Single(x => x.Id == "turret_burst").Source).Sentry);
            try
            {
                // At cruise from 13 m the first shot has 6.7 m left, the last has only 5.02 m.
                const string limit = "{\"minimumShotDistance\":5.7}";
                JsonUtility.FromJsonOverwrite(limit, pulse);
                JsonUtility.FromJsonOverwrite(limit, burst);
                Assert.IsTrue(run.Traversal.CanDodge(pulse));
                Assert.IsFalse(run.Traversal.CanDodge(burst));
            }
            finally
            {
                Object.DestroyImmediate(pulse);
                Object.DestroyImmediate(burst);
            }
        }

        [Test]
        public void WarningLocksOneVolleyAndCooldownStartsAfterTheLastShot()
        {
            var cycle = new SentryCycle(.9f, 1.6f, 3, .12f);
            Assert.IsFalse(cycle.Step(.02f, true));
            Assert.IsFalse(cycle.Step(.89f, true));
            Assert.IsTrue(cycle.Step(.02f, true));
            for (int left = 2; left > 0; left--)
            {
                Assert.IsTrue(cycle.Locked);
                Assert.AreEqual(left, cycle.PendingShots);
                for (int i = 0; i < 5; i++) Assert.IsFalse(cycle.Step(.02f, true));
                Assert.IsTrue(cycle.Step(.02f, true));
            }
            Assert.IsFalse(cycle.Locked);
            Assert.IsFalse(cycle.Step(.6f, true));
            Assert.IsTrue(cycle.CoolingDown);
            Assert.IsFalse(cycle.Step(.2f, true));
            Assert.IsTrue(cycle.Charging);
            Assert.IsFalse(cycle.Step(.85f, true));
            Assert.IsTrue(cycle.Step(.06f, true));
        }

        [Test]
        public void CoverCancelsTheTailAndRequiresANewWarning()
        {
            var cycle = new SentryCycle(.9f, 1.6f, 3, .12f);
            cycle.Step(.02f, true);
            Assert.IsTrue(cycle.Step(.91f, true));
            Assert.IsFalse(cycle.Step(.12f, false));
            Assert.AreEqual(0, cycle.PendingShots);
            Assert.IsFalse(cycle.Locked);
            Assert.IsFalse(cycle.Step(2f, true));
            Assert.IsFalse(cycle.Step(.88f, true));
            Assert.IsTrue(cycle.Step(.04f, true));
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SphereCorridor.Corridor.Generation;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SphereCorridor.Tests.EditMode
{
    public sealed class LevelGenerationTests
    {
        private LevelGenerationProfile profile;

        [SetUp]
        public void SetUp()
        {
            var asset = AssetDatabase.LoadAssetAtPath<LevelGenerationProfile>(
                "Assets/_Project/Definitions/Generation/StandardLevel.asset");
            Assert.That(asset, Is.Not.Null);
            profile = Object.Instantiate(asset);
        }

        [TearDown]
        public void TearDown()
        {
            if (profile != null) Object.DestroyImmediate(profile);
        }

        [Test]
        public void OrdinaryBudgetsExcludeBaysAndArenas()
        {
            foreach (int level in new[] { 1, 4, 5, 9, 10, 11, 50, 100 })
            {
                var plan = profile.Plan(level, 1, 2201);
                int growth = level / 10;
                Assert.That(plan.Budgets.Count, Is.InRange(11 + growth, 13 + growth));
                Assert.That(plan.Budgets.Sum(), Is.EqualTo(60 + 5 * (level - 1)));
                Assert.That(plan.Budgets.Max() - plan.Budgets.Min(), Is.LessThanOrEqualTo(1));
                Assert.That(plan.SegmentCount, Is.EqualTo(plan.Budgets.Count + 2 + (level % 5 == 0 ? 1 : 0)));
                Assert.That(plan.FinalBoss, Is.EqualTo(level % 5 == 0));
                Assert.That(plan.MidBossAfter, Is.Zero);
            }
        }

        [Test]
        public void LastTraversalAndLocalCapAreExplicitAndAuditable()
        {
            JsonUtility.FromJsonOverwrite(
                "{\"minimumSegments\":13,\"maximumSegments\":13,\"remainderPolicy\":1}", profile);
            var unbounded = profile.Plan(1, 0, 0);
            Assert.That(unbounded.Budgets[12], Is.EqualTo(12));
            Assert.That(unbounded.Budgets.Sum(), Is.EqualTo(60));
            JsonUtility.FromJsonOverwrite("{\"segmentRiskCap\":6,\"includeMidBoss\":true}", profile);
            var capped = profile.Plan(1, 0, 0);
            Assert.That(capped.Budgets[12], Is.EqualTo(6));
            Assert.That(capped.CappedRisk, Is.EqualTo(6));
            Assert.That(capped.Budgets.Sum() + capped.CappedRisk, Is.EqualTo(60));
            Assert.That(capped.MidBossAfter, Is.EqualTo(6));
            Assert.That(profile.Plan(5, 0, 0).SegmentCount, Is.EqualTo(17));
        }

        [Test]
        public void VersionThreeFirstDrawIsStableAndUsesEligibleWeightsOnly()
        {
            var plan = profile.Plan(5, 1, 2201);
            Assert.That(plan.Budgets.Count, Is.EqualTo(13));
            var cursor = plan.BeginSelection();
            Assert.That(cursor.NextSegment(), Is.True);
            Assert.That(cursor.TryDraw(out var draw), Is.True);
            Assert.That(draw.TotalWeight, Is.EqualTo(61));
            Assert.That(draw.Ticket, Is.EqualTo(16));
            Assert.That(draw.Rule.Id, Is.EqualTo("freight_case"));
            Assert.That(draw.Weight, Is.EqualTo(8));
            Assert.That(cursor.Remaining, Is.EqualTo(5));
        }

        [Test]
        public void LevelAndTierBothGateTheDrone()
        {
            foreach (var plan in new[] { profile.Plan(2, 1, 4), profile.Plan(5, 0, 4) })
            {
                var cursor = plan.BeginSelection();
                cursor.NextSegment();
                int remaining = cursor.Remaining;
                Assert.That(cursor.TryDraw(out _, r => r.Id == "sentry_drone"), Is.False);
                Assert.That(cursor.Remaining, Is.EqualTo(remaining));
            }
        }

        [Test]
        public void DronePaysOnceRespectsQuotaAndSkipsTheFollowingTraversal()
        {
            var cursor = profile.Plan(5, 1, 6).BeginSelection();
            cursor.NextSegment();
            int original = cursor.Remaining;
            bool Drone(HazardRule rule) => rule.Id == "sentry_drone";
            Assert.That(cursor.TryDraw(out var draw, Drone), Is.True);
            Assert.That(draw.Rule.Width, Is.EqualTo(2));
            Assert.That(draw.Rule.Pressure.Combat, Is.Positive);
            Assert.That(cursor.Remaining, Is.EqualTo(original - 3));
            Assert.That(cursor.TryDraw(out _, Drone), Is.False);
            cursor.NextSegment();
            Assert.That(cursor.TryDraw(out _, Drone), Is.False);
            cursor.NextSegment();
            Assert.That(cursor.TryDraw(out _, Drone), Is.True);
        }

        [Test]
        public void NoLegalCandidateLeavesAnUnspentRemainder()
        {
            var plan = profile.Plan(11, 1, -8);
            var block = plan.Rules.Single(r => r.Id == "plasma_immune_block");
            Assert.That(block.WeightAt(1), Is.EqualTo(10));
            Assert.That(block.WeightAt(10), Is.EqualTo(1));
            Assert.That(block.WeightAt(11), Is.Zero);
            Assert.That(block.WeightAt(int.MaxValue), Is.Zero);
            Assert.That(plan.Rules.Single(r => r.Id == "sentry_drone").WeightAt(100), Is.EqualTo(15));
            var cursor = plan.BeginSelection();
            cursor.NextSegment();
            Assert.That(cursor.TryDraw(out _, r => r.Id == block.Id), Is.False);
            Assert.That(cursor.TryDraw(out _, _ => false), Is.False);
            Assert.That(cursor.TotalWeight, Is.Zero);
            Assert.That(cursor.Remaining, Is.EqualTo(plan.Budgets[0]));
        }

        [Test]
        public void EmptyAndSmallBudgetsNeverOverspend()
        {
            JsonUtility.FromJsonOverwrite("{\"initialRisk\":1}", profile);
            var plan = profile.Plan(1, 0, int.MinValue);
            var cursor = plan.BeginSelection();
            int left = 0;
            while (cursor.NextSegment())
            {
                Assert.That(cursor.TryDraw(out _, r => r.Cost >= 2), Is.False);
                left += cursor.Remaining;
            }
            Assert.That(left, Is.EqualTo(1));
        }

        [Test]
        public void InterleavedCursorsAreIndependentAndReplayExactly()
        {
            for (int tier = 0; tier < 4; tier++)
            {
                var first = profile.Plan(10, tier, 2201);
                var second = profile.Plan(10, tier, 2201);
                CollectionAssert.AreEqual(first.Budgets, second.Budgets);
                var a = first.BeginSelection();
                var b = second.BeginSelection();
                while (a.NextSegment())
                {
                    Assert.That(b.NextSegment(), Is.True);
                    var counts = new Dictionary<string, int>();
                    int sum = 0;
                    while (a.TryDraw(out var x))
                    {
                        Assert.That(b.TryDraw(out var y), Is.True);
                        Assert.That(x.Ticket, Is.InRange(0, x.TotalWeight - 1));
                        Assert.That(x.Rule.Id, Is.EqualTo(y.Rule.Id));
                        Assert.That(x.Ticket, Is.EqualTo(y.Ticket));
                        counts.TryGetValue(x.Rule.Id, out int used);
                        counts[x.Rule.Id] = used + 1;
                        Assert.That(used + 1, Is.LessThanOrEqualTo(x.Rule.MaximumPerSegment));
                        sum += x.Rule.Cost;
                    }
                    Assert.That(b.TryDraw(out _), Is.False);
                    Assert.That(a.Remaining, Is.GreaterThanOrEqualTo(0));
                    Assert.That(sum + a.Remaining, Is.EqualTo(first.Budgets[a.Index]));
                }
                Assert.That(b.NextSegment(), Is.False);
            }
        }

        [Test]
        public void InvalidRequestsFailBeforeDrawing()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => profile.Plan(0, 0, 2201));
            Assert.Throws<ArgumentOutOfRangeException>(() => profile.Plan(1, 4, 2201));
            Assert.Throws<InvalidOperationException>(() => profile.Plan(int.MaxValue, 0, 1));
            JsonUtility.FromJsonOverwrite("{\"minimumSegments\":14,\"maximumSegments\":13}", profile);
            Assert.Throws<InvalidOperationException>(() => profile.Plan(1, 0, 2201));
        }
    }
}

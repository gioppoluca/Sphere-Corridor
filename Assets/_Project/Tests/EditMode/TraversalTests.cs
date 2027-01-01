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
    public sealed class TraversalTests
    {
        private const string Root = "Assets/_Project/Definitions/Generation/";
        private LevelGenerationProfile profile;
        private SegmentLayoutProfile layout;
        private TraversalProfile traversal;

        [SetUp]
        public void SetUp()
        {
            profile = AssetDatabase.LoadAssetAtPath<LevelGenerationProfile>(Root + "StandardLevel.asset");
            layout = AssetDatabase.LoadAssetAtPath<SegmentLayoutProfile>(Root + "StandardLayout.asset");
            traversal = Object.Instantiate(AssetDatabase.LoadAssetAtPath<TraversalProfile>(Root + "StandardTraversal.asset"));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(traversal);
        }

        private ComposedSegment Compose(int level, int seed, int number)
        {
            var composer = new SegmentComposer(profile.Plan(level, 1, seed), layout, traversal);
            for (int i = 0; i < number; i++)
            {
                Assert.That(composer.NextSegment(), Is.True);
                while (composer.TryPlace(out _)) { }
            }
            return composer.Snapshot();
        }

        [Test]
        public void StandardEnvelopeMatchesHeldJumpAndBraking()
        {
            Assert.That(traversal.Extent, Is.EqualTo(.83f).Within(.001f));
            Assert.That(traversal.ShiftColumns, Is.EqualTo(3));
            Assert.That(traversal.FlightSeconds, Is.EqualTo(.74f).Within(.001f));
            Assert.That(traversal.JumpWindow, Is.EqualTo(.217f).Within(.001f));
            Assert.That(traversal.StopDistance, Is.EqualTo(11.821f).Within(.002f));
        }

        [Test]
        public void ImpossibleSightDistanceAndRingFailBeforeDrawing()
        {
            JsonUtility.FromJsonOverwrite("{\"visibleDistance\":9}", traversal);
            Assert.Throws<InvalidOperationException>(() => Compose(1, 1, 1));
            JsonUtility.FromJsonOverwrite("{\"visibleDistance\":13,\"ringExtent\":1}", traversal);
            Assert.Throws<InvalidOperationException>(() => Compose(1, 1, 1));
        }

        [Test]
        public void StarterWeaponCannotOpenAnImmuneBlockOrShootTooLate()
        {
            var rules = profile.Plan(10, 1, 1).Rules;
            SegmentPlaceableDefinition Item(string id) =>
                (SegmentPlaceableDefinition)rules.Single(r => r.Id == id).Source;
            Assert.That(traversal.RequiredShots(Item("plasma_immune_block")), Is.Zero);
            Assert.That(traversal.RequiredShots(Item("breakaway_rail")), Is.EqualTo(3));
            Assert.That(traversal.RequiredShots(Item("sentry_drone")), Is.Zero);
            Assert.That(traversal.CanShoot(3, 11.67f), Is.True);
            Assert.That(traversal.CanShoot(3, 8f), Is.False);
            Assert.That(traversal.CanShoot(3, 14f), Is.False);
        }

        [Test]
        public void FireRouteHasAnAlignedRunUp()
        {
            var segment = Compose(1, 50, 7);
            Assert.That(segment.Traversal.Action, Is.EqualTo(Crossing.Fire));
            Assert.That(segment.Traversal.Shots, Is.EqualTo(3));
            int x = segment.Traversal.Column;
            Assert.That(x, Is.EqualTo(13));
            Assert.That(segment.Placements.Any(h => h.Rule.Id == "breakaway_rail" &&
                h.Column == x && h.Lane == segment.Passage[x] && h.QuarterTurns == 0), Is.True);
            for (int j = x - 6; j <= x + 1; j++)
                Assert.That(segment.Passage[j], Is.EqualTo(segment.Passage[x]));
        }

        [Test]
        public void JumpNeedsEnoughLaunchTolerance()
        {
            var segment = Compose(10, 11, 5);
            Assert.That(segment.Traversal.Action, Is.EqualTo(Crossing.Jump));
            Assert.That(segment.Traversal.Column, Is.EqualTo(8));
            for (int j = 3; j <= 11; j++) Assert.That(segment.Passage[j], Is.EqualTo(segment.Passage[8]));
            JsonUtility.FromJsonOverwrite("{\"minimumJumpWindow\":0.3}", traversal);
            Assert.That(traversal.CanJump, Is.False);
            Assert.That(Compose(10, 11, 5).Traversal.Action, Is.Not.EqualTo(Crossing.Jump));
        }

        [Test]
        public void SentryNeedsRoomForBaseDodgeAndClearApproach()
        {
            var segment = Compose(11, 2201, 1);
            var drone = segment.Placements.Single(h => h.Rule.Id == "sentry_drone");
            var item = (SegmentPlaceableDefinition)drone.Rule.Source;
            Assert.That(traversal.CanDodge(item.Sentry), Is.True);
            Assert.That(drone.Column, Is.InRange(9, 14));
            foreach (var other in segment.Placements.Where(h => h.Rule != drone.Rule))
                Assert.That(other.Footprint.xMax <= drone.Column - 7 ||
                    other.Footprint.xMin >= drone.Column + 6, Is.True);
            JsonUtility.FromJsonOverwrite("{\"boltRadius\":0.4}", traversal);
            Assert.That(traversal.CanDodge(item.Sentry), Is.False);
        }

        [Test]
        public void NoShortcutAcrossSeamsOrRapidSuccessiveTurns()
        {
            var plan = profile.Plan(20, 0, 2201);
            var composer = new SegmentComposer(plan, layout, traversal);
            int end = 0;
            int rejected = 0;
            while (composer.NextSegment())
            {
                while (composer.TryPlace(out _)) { }
                var segment = composer.Snapshot();
                Assert.That(segment.Traversal.Action, Is.EqualTo(
                    segment.Placements.Any(h => h.IsWallPair || h.Rule.Source is SegmentPlaceableDefinition field && field.IsField) ? Crossing.Wait : Crossing.Drive));
                Assert.That(segment.Passage.First(), Is.EqualTo(2));
                Assert.That(segment.Passage.Last(), Is.EqualTo(2));
                int lastChange = 0;
                for (int x = 1; x < segment.Passage.Count; x++)
                {
                    if (segment.Passage[x] == segment.Passage[x - 1]) continue;
                    Assert.That(x - lastChange, Is.GreaterThanOrEqualTo(traversal.ShiftColumns));
                    lastChange = x;
                }
                int next = 0;
                foreach (var h in segment.Placements)
                {
                    var r = h.Footprint;
                    Assert.That((20 - end + r.xMin) * 2f, Is.GreaterThanOrEqualTo(
                        traversal.WarningDistance + 2 * traversal.Extent));
                    if (h.Rule.Cost > 0) next = Math.Max(next, r.xMax);
                }
                end = next;
                rejected += composer.Rejections(TraversalRejection.Connector);
            }
            Assert.That(rejected, Is.GreaterThan(0));
        }

        [Test]
        public void InspectionLeavesDiagnosticsAndFutureDrawsUntouched()
        {
            var plan = profile.Plan(5, 1, 2201);
            var a = new SegmentComposer(plan, layout, traversal);
            var b = new SegmentComposer(plan, layout, traversal);
            a.NextSegment();
            b.NextSegment();
            for (int i = 0; i < plan.Rules.Count; i++) a.Evaluate(i, out _);
            Assert.That(a.Rejections(TraversalRejection.Warning), Is.Zero);
            Assert.That(a.TryPlace(out var first), Is.True);
            Assert.That(b.TryPlace(out var repeat), Is.True);
            Assert.That(first.PositionCount, Is.EqualTo(54));
            Assert.That(first.PositionTicket, Is.EqualTo(repeat.PositionTicket));
            Assert.That(first.Column, Is.EqualTo(12));
            Assert.That(first.Lane, Is.EqualTo(4));
            Assert.That(a.Rejections(TraversalRejection.Route), Is.EqualTo(b.Rejections(TraversalRejection.Route)));
        }
    }
}

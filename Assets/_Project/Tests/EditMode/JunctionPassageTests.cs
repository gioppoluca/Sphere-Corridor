using System;
using NUnit.Framework;
using SphereCorridor.Corridor;
using SphereCorridor.Corridor.Generation;
using UnityEditor;

namespace SphereCorridor.Tests.EditMode
{
    public sealed class JunctionPassageTests
    {
        private CorridorRunDefinition settings;

        [SetUp]
        public void SetUp()
        {
            settings = AssetDatabase.LoadAssetAtPath<CorridorRunDefinition>(
                "Assets/_Project/Definitions/Generation/StandardRun.asset");
        }

        private SplitJourney Attempt(int seed) =>
            new SplitJourney(settings.GeneratePlayable(10, 1, seed), 10f, settings.Traversal.Extent);

        [Test]
        public void DropRequiresClearingTheGapAndRaisedDeckChecksTheLip()
        {
            var drop = Attempt(2201);
            Assert.That(drop.CommitX - drop.ForkStart, Is.EqualTo(22f));
            Assert.That(drop.TryCommit(drop.CommitX - .01f, 4f, 1.1f), Is.False);
            Assert.That(drop.TryCommit(drop.CommitX, -4f, 0f), Is.True);
            Assert.That(drop.Choice, Is.EqualTo(1));
            Assert.That(drop.TryCommit(drop.CommitX, 0, 1.2f), Is.False);
            Assert.That(drop.FloorY(drop.ForkStart + 40), Is.EqualTo(-4f).Within(.0001f));
            var held = Attempt(2201);
            held.TryCommit(held.CommitX, 0f, .4f);
            Assert.That(held.Choice, Is.Zero);
            Assert.That(held.FloorY(held.ForkStart + 40f), Is.Zero);
            var high = Attempt(2207);
            Assert.That(high.PreviewChoice(4f, .699f), Is.Zero);
            Assert.That(high.PreviewChoice(0f, .701f), Is.EqualTo(1));
            high.TryCommit(high.CommitX, 0f, 1f);
            Assert.That(high.FloorY(high.CommitX), Is.EqualTo(.7f).Within(.0001f));
            Assert.That(high.Elevation(1), Is.EqualTo(4f).Within(.0001f));
            Assert.That(high.RecoveryStart, Is.GreaterThan(high.CommitX + settings.Traversal.Extent));
        }

        [Test]
        public void EveryBranchMatchesItsIncomingAndOutgoingSurface()
        {
            foreach (int seed in new[] { 2201, 2207, 2202, 2212, 2203 })
            for (int path = 0; path < 2; path++)
            {
                var s = Attempt(seed);
                float lift = s.Kind == ForkKind.Drop ? 1 - path : path;
                s.TryCommit(s.CommitX, path * s.Side * 4f, lift);
                Assert.That(s.Choice, Is.EqualTo(path));
                int first = s.ForkIndex + 1;
                float y = s.SegmentY(first, path);
                float z = s.SegmentZ(first, path);
                Assert.That(s.FloorY(s.ForkStart + 40f), Is.EqualTo(y).Within(.0001f));
                Assert.That(s.FloorY(s.JoinStart), Is.EqualTo(y).Within(.0001f));
                Assert.That(s.CorridorAt(s.JoinStart).Centre, Is.EqualTo(z).Within(.0001f));
                Assert.That(s.CorridorAt(s.ForkStart + 40f).Centre, Is.EqualTo(z).Within(.0001f));
                Assert.That(s.FloorY(s.JoinStart + 26f), Is.Zero.Within(.0001f));
                Assert.That(s.CorridorAt(s.JoinStart + 26f).Centre, Is.Zero.Within(.0001f));
                for (int i = 0; i < 400; i++)
                {
                    float x = s.JoinStart + i * .1f;
                    Assert.That(Math.Abs(s.FloorY(x + .1f) - s.FloorY(x)), Is.LessThan(.03f));
                }
                Assert.That(s.Selected.ArrivalAt(s.JoinIndex(path)), Is.SameAs(s.Selected.Path.Variant.Arrival));
                Assert.That(s.Selected.NodeAt(s.Selected.Count - 1), Is.SameAs(s.Selected.Graph.Finish));
            }
        }

        [Test]
        public void MarkedTakeoffReachesBothUpperPathsWithTheStarterMotor()
        {
            var motor = AssetDatabase.LoadAssetAtPath<SphereCorridor.Movement.PlayerMovementDefinition>(
                "Assets/_Project/Definitions/PlayerMovementDefinition.asset");
            float step = settings.Traversal.PhysicsStep;
            foreach (int seed in new[] { 2201, 2207 })
            foreach (float speed in new[] { motor.CruiseSpeed, motor.MaximumSpeed })
            foreach (float error in new[] { -.5f, 0f, .5f })
            {
                var s = Attempt(seed);
                float y = 0f;
                float vertical = motor.JumpLaunchSpeed;
                float x = s.JumpMark + error;
                for (int tick = 0; tick < 100 && x < s.CommitX; ++tick)
                {
                    vertical += motor.Gravity * step;
                    y += vertical * step;
                    x += speed * step;
                }
                Assert.That(s.TryCommit(x, 0f, y), Is.True);
                Assert.That(s.Choice, Is.EqualTo(seed == 2201 ? 0 : 1));
                Assert.That(y, Is.GreaterThan(s.FloorY(x)));
            }
        }

        [Test]
        public void DoorsRequireTheMarkedSideAndOnlyTransfersRelocate()
        {
            foreach (int seed in new[] { 2202, 2212 })
            {
                var s = Attempt(seed);
                Assert.That(s.PreviewChoice(-4f * s.Side), Is.Zero);
                Assert.That(s.PreviewChoice(2.99f * s.Side), Is.Zero);
                Assert.That(s.PreviewChoice(3.01f * s.Side), Is.EqualTo(1));
                s.TryCommit(s.CommitX, 4f * s.Side);
                Assert.That(s.Transferred, Is.EqualTo(seed == 2212));
                float z = s.Transferred ? s.TransferZ(s.Side * 4f) : 4f * s.Side;
                for (int i = 0; i < 100; ++i)
                {
                    float x = s.CommitX + i * .2f;
                    z = s.Guide(x, x + .2f, z, .1f * s.Side, out _);
                    var section = s.CorridorAt(x + .2f);
                    Assert.That(Math.Abs(z - section.Centre), Is.LessThan(section.Half - settings.Traversal.Extent));
                }
                Assert.That(s.CorridorAt(s.CommitX).Centre, Is.EqualTo(s.Transferred ? s.Offset(1) : 0f));
                Assert.That(s.TryCommit(s.CommitX + .1f, 0f), Is.False);
            }
        }
    }
}

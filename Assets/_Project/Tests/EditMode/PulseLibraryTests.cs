using NUnit.Framework;
using SphereCorridor.Combat;
using UnityEditor;

namespace SphereCorridor.Tests.EditMode
{
    public sealed class PulseLibraryTests
    {
        private PulseLibrary library;

        [SetUp]
        public void SetUp() => library = AssetDatabase.LoadAssetAtPath<PulseLibrary>(
            "Assets/_Project/Definitions/VFX/Weapons/PulseLibrary.asset");

        [Test]
        public void SonicAddsOneRingPerTierAndBoltWidensWithoutChangingSpeed()
        {
            float width = 0;
            for (int power = 1; power <= 3; power++)
            {
                Assert.IsTrue(library.TryResolve(PulseKind.Sonic, power, 0, out var sonic));
                Assert.IsTrue(library.TryResolve(PulseKind.Bolt, power, 0, out var bolt));
                Assert.AreEqual(power, sonic.Rings);
                Assert.AreEqual(0, bolt.Rings);
                Assert.AreEqual(32f, sonic.Speed);
                Assert.AreEqual(48f, bolt.Speed);
                Assert.Greater(bolt.Tier.width, width);
                width = bolt.Tier.width;
            }
        }

        [Test]
        public void SpeedChangesTravelTimeButPreservesRange()
        {
            foreach (float speed in new[] { 8f, 24f, 32f, 47f, 80f })
            {
                Assert.IsTrue(library.TryResolve(PulseKind.Bolt, 2, speed, out var pulse));
                Assert.AreEqual(48f, pulse.Speed * pulse.FlightTime(24f, 2f), .0001f);
                Assert.AreEqual(2.6f, pulse.Tier.length);
            }
        }

        [Test]
        public void InvalidCommandsNeverEnableAShot()
        {
            Assert.IsFalse(library.TryResolve(PulseKind.None, 1, 0, out _));
            Assert.IsFalse(library.TryResolve(PulseKind.Bolt, 0, 0, out _));
            Assert.IsFalse(library.TryResolve(PulseKind.Sonic, 4, 0, out _));
            foreach (float value in new[] { -1f, 7f, 81f, float.NaN, float.PositiveInfinity })
            {
                Assert.IsFalse(library.TryResolve(PulseKind.Bolt, 2, value, out var pulse));
                Assert.IsFalse(pulse.Active);
            }
        }
    }
}

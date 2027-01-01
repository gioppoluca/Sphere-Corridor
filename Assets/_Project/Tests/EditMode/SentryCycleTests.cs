using NUnit.Framework;
using SphereCorridor.Enemies;

namespace SphereCorridor.Tests.EditMode
{
    public sealed class SentryCycleTests
    {
        [Test]
        public void LostSightCancelsTheWholeWarning()
        {
            var cycle = new SentryCycle(0.75f, 1.2f);
            for (int i = 0; i < 50; i++)
            {
                Assert.That(cycle.Step(0.02f, false), Is.False);
            }
            Assert.That(cycle.Charging, Is.False);
            Assert.That(cycle.Step(0.02f, true), Is.False);
            Assert.That(cycle.Step(0.7f, true), Is.False);
            Assert.That(cycle.Step(0.1f, false), Is.False);
            Assert.That(cycle.Progress, Is.Zero);
            Assert.That(cycle.Step(0.02f, true), Is.False);
            Assert.That(cycle.Step(0.74f, true), Is.False);
            Assert.That(cycle.Step(0.02f, true), Is.True);
        }

        [TestCase(0.01f)]
        [TestCase(0.02f)]
        [TestCase(0.03333333f)]
        public void EveryBoltRespectsWarningAndInterval(float step)
        {
            var cycle = new SentryCycle(0.75f, 1.2f);
            int lastShot = -10000;
            int firstSignal = -1;
            int shots = 0;
            for (int i = 0; i * step < 60f; i++)
            {
                bool wasCharging = cycle.Charging;
                bool fired = cycle.Step(step, true);
                if (!wasCharging && cycle.Charging)
                {
                    firstSignal = i;
                }
                if (fired)
                {
                    Assert.That(firstSignal, Is.GreaterThanOrEqualTo(0));
                    Assert.That((i - firstSignal) * step, Is.GreaterThanOrEqualTo(0.74999f));
                    Assert.That((i - lastShot) * step, Is.GreaterThanOrEqualTo(1.19999f));
                    firstSignal = -1;
                    lastShot = i;
                    shots++;
                }
            }
            Assert.That(shots, Is.InRange(45, 50));
        }
    }
}

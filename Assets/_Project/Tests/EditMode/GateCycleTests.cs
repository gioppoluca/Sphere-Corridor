using NUnit.Framework;
using SphereCorridor.Corridor.Grid;

namespace SphereCorridor.Tests.EditMode
{
    public sealed class GateCycleTests
    {
        [Test]
        public void SignalsCountUpBeforeTheGateRises()
        {
            var cycle = new GateCycle(2f, 1f, 2f, 1.5f);
            Assert.That(cycle.OpenFraction, Is.Zero);
            cycle.Step(2.5f, false);
            Assert.That(cycle.OpenFraction, Is.EqualTo(0.5f));
            cycle.Step(0.5f, false);
            Assert.That(cycle.SignalCount, Is.Zero);
            cycle.Step(2f, false);
            for (int count = 1; count <= 3; count++)
            {
                Assert.That(cycle.SignalCount, Is.EqualTo(count));
                Assert.That(cycle.OpenFraction, Is.EqualTo(1f));
                cycle.Step(0.5f, false);
            }
            cycle.Step(0.5f, false);
            Assert.That(cycle.OpenFraction, Is.EqualTo(0.5f));
            cycle.Step(0.5f, false);
            Assert.That(cycle.OpenFraction, Is.Zero);
        }

        [Test]
        public void OccupancyRestartsTheWholeWarning()
        {
            var cycle = new GateCycle(2f, 1f, 2f, 1f);
            cycle.Step(5.75f, false);
            for (int i = 0; i < 500; i++)
            {
                cycle.Step(0.02f, true);
                Assert.That(cycle.OpenFraction, Is.EqualTo(1f));
            }
            cycle.Step(1f, false);
            Assert.That(cycle.OpenFraction, Is.EqualTo(1f));
            cycle.Step(0.25f, false);
            Assert.That(cycle.OpenFraction, Is.EqualTo(0.75f));
        }

        [Test]
        public void NewContactReversesTheRiseWithoutTeleporting()
        {
            var cycle = new GateCycle(2f, 1f, 2f, 1f);
            cycle.Step(6.5f, false);
            Assert.That(cycle.OpenFraction, Is.EqualTo(0.5f));
            cycle.Step(0.125f, true);
            Assert.That(cycle.OpenFraction, Is.EqualTo(0.625f));
            cycle.Step(0.375f, true);
            Assert.That(cycle.OpenFraction, Is.EqualTo(1f));
            Assert.That(cycle.SignalCount, Is.Zero);
        }
    }
}

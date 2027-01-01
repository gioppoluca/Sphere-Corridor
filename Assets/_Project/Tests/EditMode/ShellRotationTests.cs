using NUnit.Framework;
using SphereCorridor.Movement;
using SphereCorridor.Presentation;
using UnityEngine;

namespace SphereCorridor.Tests.EditMode
{
    public sealed class ShellRotationTests
    {
        private const float StepTime = 0.02f;
        private PlayerMovementDefinition settings;

        [SetUp]
        public void SetUp()
        {
            settings = ScriptableObject.CreateInstance<PlayerMovementDefinition>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(settings);
        }

        [TestCase(0f)]
        [TestCase(180f)]
        public void RepeatedLaneChangesLeaveNoAxleDriftOrExtraSpin(float importAngle)
        {
            Quaternion rest = Quaternion.AngleAxis(importAngle, Vector3.up);
            var weaving = new ShellRotation(rest);
            var straight = new ShellRotation(rest);
            Vector3 localAxle = Quaternion.Inverse(rest) * Vector3.forward;
            float lateral = 0f;
            for (int step = 0; step < 6000; step++)
            {
                int phase = step % 60;
                float target = phase < 15 ? settings.MaximumLateralSpeed :
                    phase >= 30 && phase < 45 ? -settings.MaximumLateralSpeed : 0f;
                lateral = Mathf.MoveTowards(lateral, target, settings.LateralAcceleration * StepTime);
                var velocity = new Vector3(settings.CruiseSpeed, 0f, lateral);
                Quaternion pose = weaving.Step(velocity, true, StepTime, settings);
                Quaternion reference = straight.Step(Vector3.right * velocity.x, true, StepTime, settings);
                Vector3 axle = pose * localAxle;
                Assert.That(Mathf.Abs(axle.x), Is.LessThan(0.0001f));
                Assert.That(Vector3.Angle(axle, Vector3.forward), Is.LessThanOrEqualTo(settings.MaximumShellLean + 0.01f));
                if (phase == 29 || phase == 59)
                {
                    Assert.That(weaving.LeanDegrees, Is.Zero);
                    Assert.That(Vector3.Distance(pose * Vector3.up, reference * Vector3.up), Is.LessThan(0.0001f));
                    Assert.That(Vector3.Distance(axle, Vector3.forward), Is.LessThan(0.0001f));
                }
            }
        }

        [Test]
        public void SidewaysOnlyLeansBothWaysAndStopsAtRest()
        {
            var motion = new ShellRotation(Quaternion.identity);
            Vector3 side = Vector3.forward * settings.MaximumLateralSpeed;
            Quaternion positive = motion.Step(side * 2f, true, StepTime, settings);
            Assert.That(motion.LeanDegrees, Is.EqualTo(settings.MaximumShellLean));
            Assert.That((positive * Vector3.up).z, Is.GreaterThan(0f));
            Quaternion negative = motion.Step(-side, true, StepTime, settings);
            Assert.That(motion.LeanDegrees, Is.EqualTo(-settings.MaximumShellLean));
            Assert.That((negative * Vector3.up).z, Is.LessThan(0f));
            Quaternion level = motion.Step(Vector3.zero, true, StepTime, settings);
            Assert.That(Vector3.Distance(level * Vector3.up, Vector3.up), Is.LessThan(0.0001f));
        }

        [Test]
        public void ForwardRollUsesRadiusFreezesInAirAndReverses()
        {
            var motion = new ShellRotation(Quaternion.identity);
            float quarterTurn = settings.SphereRadius * Mathf.PI * 0.5f;
            Vector3 forward = Vector3.right * quarterTurn;
            Quaternion first = motion.Step(forward, true, 1f, settings);
            Assert.That(Vector3.Distance(first * Vector3.up, Vector3.right), Is.LessThan(0.0001f));
            Quaternion airborne = motion.Step(forward + Vector3.up * 9f, false, 1f, settings);
            Assert.That(Vector3.Distance(airborne * Vector3.up, Vector3.right), Is.LessThan(0.0001f));
            Quaternion reversed = motion.Step(-forward, true, 1f, settings);
            Assert.That(Vector3.Distance(reversed * Vector3.up, Vector3.up), Is.LessThan(0.0001f));
        }
    }
}

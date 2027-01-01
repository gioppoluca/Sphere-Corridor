using NUnit.Framework;
using SphereCorridor.Combat;
using SphereCorridor.Corridor;
using UnityEditor;

namespace SphereCorridor.Tests.EditMode
{
    public sealed class ArenaTests
    {
        private static ArenaState Create() => new ArenaState(20f, 60f, 8f);

        [Test]
        public void WaitsForTheWholeVehicleAndNeverClearsOnEntry()
        {
            var state = Create();
            Assert.That(state.Advance(21.99f, true), Is.EqualTo(ArenaPhase.Approach));
            Assert.That(state.Advance(22f, true), Is.EqualTo(ArenaPhase.Locked));
            Assert.That(state.Advance(65f, false), Is.EqualTo(ArenaPhase.Locked));
            Assert.That(state.ClampX(65f), Is.EqualTo(51f));
            Assert.That(state.GuardianX - state.LimitX, Is.EqualTo(5f));
        }

        [Test]
        public void NoCruiseAndSymmetricManualControl()
        {
            var state = Create();
            Assert.That(state.Target(0f, .1f), Is.Zero);
            Assert.That(state.Target(-.09f, .1f), Is.Zero);
            Assert.That(state.Target(1f, .1f), Is.EqualTo(8f));
            Assert.That(state.Target(-1f, .1f), Is.EqualTo(-8f));
            Assert.That(state.Target(.55f, .1f), Is.EqualTo(4f).Within(.0001f));
        }

        [Test]
        public void StopsAtBothBoundsWithoutPreventingEscapeInward()
        {
            var state = Create();
            state.Advance(22f, false);
            Assert.That(state.LimitSpeed(22f, -8f, .02f), Is.Zero);
            Assert.That(state.LimitSpeed(51f, 8f, .02f), Is.Zero);
            Assert.That(state.LimitSpeed(22f, 8f, .02f), Is.EqualTo(8f));
            Assert.That(state.LimitSpeed(51f, -8f, .02f), Is.EqualTo(-8f));
            Assert.That(state.LimitSpeed(50.96f, 8f, .02f), Is.EqualTo(2f).Within(.001f));
        }

        [Test]
        public void OnlyTheFrontOpensAndDepartureIsPermanent()
        {
            var state = Create();
            state.Advance(30f, false);
            Assert.That(state.Advance(30f, true), Is.EqualTo(ArenaPhase.Cleared));
            Assert.That(state.ClampX(18f), Is.EqualTo(22f));
            Assert.That(state.ClampX(61f), Is.EqualTo(61f));
            Assert.That(state.Advance(59.99f, true), Is.EqualTo(ArenaPhase.Cleared));
            Assert.That(state.Advance(60f, true), Is.EqualTo(ArenaPhase.Departed));
            Assert.That(state.Advance(25f, false), Is.EqualTo(ArenaPhase.Departed));
            Assert.That(state.InArena, Is.False);
            Assert.That(Create().Phase, Is.EqualTo(ArenaPhase.Approach));
        }

        [Test]
        public void ExtraRiskIsReportedOutsideTheOrdinaryBudget()
        {
            var run = AssetDatabase.LoadAssetAtPath<CorridorRunDefinition>("Assets/_Project/Definitions/Generation/StandardRun.asset");
            var first = run.LevelProfile.Plan(1, 1, 2201);
            var fifth = run.LevelProfile.Plan(5, 1, 2201);
            Assert.That(run.Arena.ExtraRisk(first), Is.Zero);
            Assert.That(run.Arena.ExtraRisk(fifth), Is.EqualTo(10));
            Assert.That(fifth.TotalRisk, Is.EqualTo(80));
        }

        [Test]
        public void BothGuardiansCanBeHitByTheBaseWeaponFromTheRear()
        {
            var run = AssetDatabase.LoadAssetAtPath<CorridorRunDefinition>("Assets/_Project/Definitions/Generation/StandardRun.asset");
            var weapon = AssetDatabase.LoadAssetAtPath<WeaponDefinition>("Assets/_Project/Definitions/Combat/PlayerPlasmaWeapon.asset");
            var arena = run.Arena;
            Assert.That(arena.IsValid(false, weapon), Is.True);
            Assert.That(arena.IsValid(true, weapon), Is.True);
            Assert.That(arena.Guardian(false).MaximumHealth, Is.EqualTo(9f));
            Assert.That(arena.Guardian(true).MaximumHealth, Is.EqualTo(15f));
            Assert.That(weapon.ProjectileLifetime * weapon.ProjectileSpeed, Is.GreaterThan(34f));
            Assert.That(.88f - arena.Hull.LocalScale.y * arena.ModelScale / 2f, Is.LessThan(.6f));
            Assert.That(arena.Patrol.TelegraphSeconds, Is.GreaterThanOrEqualTo(.75f));
            Assert.That(arena.Patrol.Weapon.ProjectileSpeed * arena.Patrol.Weapon.ProjectileLifetime, Is.GreaterThan(35f));
        }
    }
}

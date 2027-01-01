using NUnit.Framework;
using SphereCorridor.Combat;
using SphereCorridor.Movement;
using UnityEngine;

namespace SphereCorridor.Tests.EditMode
{
    public sealed class LivesAndDamageTests
    {
        [Test]
        public void ThirdDeathEndsTheRunAndNoDeathCanBeCountedTwice()
        {
            var lives = new PlayerLives(3);
            for (int i = 2; i >= 0; i--)
            {
                Assert.That(lives.TryLose(), Is.True);
                Assert.That(lives.TryLose(), Is.False);
                Assert.That(lives.Remaining, Is.EqualTo(i));
                Assert.That(lives.Pending, Is.EqualTo(i > 0));
                Assert.That(lives.Defeated, Is.EqualTo(i == 0));
                lives.CompleteRespawn();
            }
            Assert.That(lives.TryLose(), Is.False);
            Assert.That(new PlayerLives(3).Remaining, Is.EqualTo(3));
        }

        [Test]
        public void OneLifeMeansNoRecovery()
        {
            var lives = new PlayerLives(1);
            Assert.That(lives.TryLose(), Is.True);
            Assert.That(lives.Defeated, Is.True);
            Assert.That(lives.Pending, Is.False);
        }

        [Test]
        public void BonusRefreshAndExpiryUseSuppliedGameClock()
        {
            var stats = new DamageModifiers();
            stats.Set("module", 1f, 0f, 0f, 0f);
            stats.Set("boost", 2f, 10f, 4f, 0f);
            stats.Set("boost", 3f, 25f, 4f, 2f);
            stats.Totals(4f, out float flat, out float percent);
            Assert.That(DamageModifiers.Calculate(4f, flat, percent), Is.EqualTo(10f));
            stats.Totals(6f, out flat, out percent);
            Assert.That(flat, Is.EqualTo(1f));
            Assert.That(percent, Is.Zero);
            Assert.That(stats.Set("module", float.NaN, 0f, 3f, 6f), Is.False);
            Assert.That(stats.Set("module", 1f, 0f, -1f, 6f), Is.False);
            Assert.That(stats.Remove("module"), Is.True);
            Assert.That(DamageModifiers.Calculate(1f, -3f, -200f), Is.Zero);
        }

        [Test]
        public void ShotAndSideShotsKeepOwnersBonusAfterRemoval()
        {
            var source = new GameObject("Emitter");
            var weapon = ScriptableObject.CreateInstance<WeaponDefinition>();
            var table = ScriptableObject.CreateInstance<WeaponTable>();
            table.Initialize(new WeaponRow());
            weapon.Bind(table, "player_plasma_pulse");
            try
            {
                var attacker = source.AddComponent<Health>();
                attacker.Outgoing.Set("boost", 2f, 50f, 0f, 0f);
                var shot = new ProjectileSpawnRequest(Vector3.zero, Vector3.right, source, CombatFaction.Enemy, weapon);
                attacker.Outgoing.Clear();
                Assert.That(shot.Payload.Amount, Is.EqualTo(4.5f));
                Assert.That(shot.WithDirection(Vector3.forward).Payload.Amount, Is.EqualTo(4.5f));
                Assert.That(new DamagePayload(weapon.Damage, source).Amount, Is.EqualTo(1f));
                Assert.That(new DamagePayload(1f, null, new DamageExtras(3f, 25f)).Amount, Is.EqualTo(5f));
            }
            finally
            {
                Object.DestroyImmediate(weapon);
                Object.DestroyImmediate(table);
                Object.DestroyImmediate(source);
            }
        }

        [Test]
        public void ShieldAndPermanentModifiersSurviveRecoveryTemporaryOnesDoNot()
        {
            var actor = new GameObject("Receiver");
            var hull = ScriptableObject.CreateInstance<HealthDefinition>();
            var shield = ScriptableObject.CreateInstance<ShieldDefinition>();
            var plasma = ScriptableObject.CreateInstance<DamageTypeDefinition>();
            try
            {
                hull.Configure(5f, CombatFaction.Player, false, null, null);
                shield.Configure(2f, null);
                var layer = actor.AddComponent<DamageShield>();
                layer.Configure(shield);
                var health = actor.AddComponent<Health>();
                health.Configure(hull, layer);
                health.Incoming.Set("fragile", 1f, 100f, 10f, Time.time);
                health.Outgoing.Set("module", 1f, 0f, 0f, Time.time);
                health.Outgoing.Set("buff", 2f, 0f, 10f, Time.time);
                var hit = new DamagePacket(2f, null, CombatFaction.Enemy, Vector3.zero, Vector3.right, plasma);
                Assert.That(health.ApplyDamage(hit).HealthDamage, Is.Zero);
                Assert.That(health.ApplyDamage(hit).Killed, Is.True);
                Assert.That(health.ForceDeath(null, CombatFaction.Environment, null), Is.False);
                health.Revive(2f);
                Assert.That(layer.CurrentCapacity, Is.EqualTo(2f));
                Assert.That(health.CurrentHealth, Is.EqualTo(5f));
                Assert.That(health.ApplyDamage(hit).Accepted, Is.False);
                health.Incoming.Totals(Time.time, out float flat, out float percent);
                Assert.That(flat, Is.Zero);
                Assert.That(percent, Is.Zero);
                Assert.That(new DamagePayload(1f, actor).Amount, Is.EqualTo(2f));
            }
            finally
            {
                Object.DestroyImmediate(actor);
                Object.DestroyImmediate(hull);
                Object.DestroyImmediate(shield);
                Object.DestroyImmediate(plasma);
            }
        }
    }
}

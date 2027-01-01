using NUnit.Framework;
using SphereCorridor.Combat;
using UnityEditor;
using UnityEngine;

namespace SphereCorridor.Tests.EditMode
{
    public sealed class DamageEffectAssetTests
    {
        private const string Root = "Assets/_Project/Definitions/Combat/";

        [Test]
        public void BothEffectsWaitForHullDamageAndOnlyAffectTheRecipient()
        {
            var weaken = AssetDatabase.LoadAssetAtPath<DamageEffectDefinition>(Root + "Weaken.asset");
            var vulnerability = AssetDatabase.LoadAssetAtPath<DamageEffectDefinition>(Root + "Vulnerability.asset");
            Assert.That(weaken, Is.Not.Null);
            Assert.That(vulnerability, Is.Not.Null);
            var plasma = AssetDatabase.LoadAssetAtPath<DamageTypeDefinition>(Root + "PlasmaDamage.asset");
            var target = new GameObject("Sentry");
            var source = new GameObject("Attacker");
            var layer = ScriptableObject.CreateInstance<ShieldDefinition>();
            try
            {
                var policy = AssetDatabase.LoadAssetAtPath<HealthDefinition>(Root + "SentryHealth.asset");
                layer.Configure(1f, null);
                var shield = target.AddComponent<DamageShield>();
                shield.Configure(layer);
                var hp = target.AddComponent<Health>();
                hp.Configure(policy, shield);
                source.AddComponent<Health>().Configure(AssetDatabase.LoadAssetAtPath<HealthDefinition>(Root + "PlayerHealth.asset"));
                var extras = new DamageExtras(0f, 0f, new[] { weaken, null, vulnerability });
                var hit = new DamagePacket(1f, source, CombatFaction.Player, Vector3.zero, Vector3.right, plasma, extras);
                Assert.That(hp.ApplyDamage(hit).HealthDamage, Is.Zero);
                Assert.That(new DamagePayload(4f, target).Amount, Is.EqualTo(4f));
                Assert.That(hp.ApplyDamage(hit).HealthDamage, Is.EqualTo(1f));
                Assert.That(new DamagePayload(4f, target).Amount, Is.EqualTo(3f));
                Assert.That(new DamagePayload(4f, source).Amount, Is.EqualTo(4f));
                Assert.That(hp.ApplyDamage(hit).HealthDamage, Is.EqualTo(1.25f));
                Assert.That(new DamagePayload(4f, target).Amount, Is.EqualTo(3f));
            }
            finally
            {
                Object.DestroyImmediate(layer);
                Object.DestroyImmediate(source);
                Object.DestroyImmediate(target);
            }
        }
    }
}

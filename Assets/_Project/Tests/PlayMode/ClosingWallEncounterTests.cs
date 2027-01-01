#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using SphereCorridor.Corridor.Generation;
using NUnit.Framework;
using SphereCorridor.Combat;
using SphereCorridor.Corridor;
using SphereCorridor.Corridor.Grid;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace SphereCorridor.Tests.PlayMode
{
    public sealed class ClosingWallEncounterTests
    {
        private GameObject stage;
        private SegmentBlueprintDefinition grid;
        private Health player;
        private Rigidbody body;
        private ClosingWallTrap trap;
        private float original;

        [SetUp]
        public void SetUp()
        {
            original = Time.timeScale;
            Time.timeScale = 1f;
            const string root = "Assets/_Project/Definitions/";
            var run = AssetDatabase.LoadAssetAtPath<CorridorRunDefinition>(root + "Generation/StandardRun.asset");
            grid = run.GeneratePlayable(18, 1, 137).Ordinary(1).CreateBlueprint();
            stage = new GameObject("Closing wall test");
            stage.transform.position = Vector3.up * 850f;
            var actor = new GameObject("Test vehicle");
            actor.transform.SetParent(stage.transform, false);
            actor.AddComponent<SphereCollider>().radius = .6f;
            var ring = new GameObject("Forward contact");
            ring.transform.SetParent(actor.transform, false);
            ring.transform.localPosition = Vector3.right * .65f;
            ring.AddComponent<BoxCollider>().size = new Vector3(.16f, .12f, .5f);
            player = actor.AddComponent<Health>();
            player.Configure(AssetDatabase.LoadAssetAtPath<HealthDefinition>(root + "Combat/PlayerHealth.asset"));
            body = actor.AddComponent<Rigidbody>();
            body.useGravity = false;
            body.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionY;
            var assembler = stage.AddComponent<GridSegmentAssembler>();
            Assert.IsTrue(assembler.ConfigureAndBuild(grid));
            assembler.BindEncounter(player, null);
            var pairs = stage.GetComponentsInChildren<ClosingWallTrap>();
            Assert.AreEqual(1, pairs.Length);
            trap = pairs[0];
            Assert.AreEqual(2, trap.GetComponentsInChildren<ClosingWallLeaf>().Length);
            Place(-14f, 0f);
        }

        private void Place(float x, float lane)
        {
            body.position = trap.transform.position + new Vector3(x, .65f, lane);
            body.linearVelocity = Vector3.zero;
            Physics.SyncTransforms();
        }

        [UnityTearDown]
        public IEnumerator Remove()
        {
            Time.timeScale = original;
            Object.Destroy(stage);
            Object.Destroy(grid);
            yield return null;
        }

        [UnityTest]
        public IEnumerator AnimatedChevronsKeepTimeWithHudOffAndCanBeDisabledMidWarning()
        {
            var hints = new HazardIndicators(false, false);
            stage.GetComponent<GridSegmentAssembler>().BindEncounter(player, null, hints);
            int Lit() => trap.GetComponentsInChildren<Transform>().Count(t => t.name.Contains(" Direction "));
            Place(-12f, 1f);
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(6, Lit());
            hints.SetMode("off");
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(2, Lit());
            hints.SetMode("auto");
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(6, Lit());
            yield return new WaitForSeconds(.45f);
            Assert.AreEqual(ClosingWallPhase.Warning, trap.Phase);
            Assert.AreEqual(4, Lit());
            Assert.AreEqual(0f, trap.Extension);
        }

        [UnityTest]
        public IEnumerator ClosedFacesMeetAndWaitingOutsideIsSafe()
        {
            yield return new WaitForSeconds(.25f);
            Assert.AreEqual(ClosingWallPhase.Ready, trap.Phase);
            Place(-12f, 1f);
            yield return new WaitForSeconds(.55f);
            Assert.AreEqual(ClosingWallPhase.Warning, trap.Phase);
            Assert.AreEqual(0f, trap.Extension);
            yield return new WaitForSeconds(1.25f);
            Assert.AreEqual(ClosingWallPhase.Holding, trap.Phase);
            var leaves = trap.GetComponentsInChildren<ClosingWallLeaf>();
            foreach (var leaf in leaves)
            {
                var bounds = leaf.GetComponent<BoxCollider>().bounds;
                Assert.That(Mathf.Abs(bounds.center.z) - bounds.extents.z, Is.EqualTo(0f).Within(.02f));
            }
            Place(-2f, 0f);
            body.linearVelocity = Vector3.right * 7f;
            yield return new WaitForSeconds(.4f);
            Assert.Less(body.position.x, trap.transform.position.x - .9f);
            Assert.IsFalse(trap.Hit);
            Assert.IsFalse(trap.Crushed);
            Assert.AreEqual(5f, player.CurrentHealth);
            yield return new WaitForSeconds(1.6f);
            Assert.AreEqual(ClosingWallPhase.Spent, trap.Phase);
            body.linearVelocity = Vector3.right * 7f;
            yield return new WaitForSeconds(.7f);
            Assert.Greater(body.position.x, trap.transform.position.x + 1f);
        }

        [UnityTest]
        public IEnumerator FrontContactWhileClosingDamagesOnlyOnceAndDoesNotReverse()
        {
            Place(-12f, -5f);
            yield return new WaitForSeconds(1.24f);
            Assert.AreEqual(ClosingWallPhase.Closing, trap.Phase);
            Place(-2f, -5f);
            body.linearVelocity = Vector3.right * 7f;
            yield return new WaitForSeconds(.62f);
            Assert.IsTrue(trap.Hit);
            Assert.AreEqual(4f, player.CurrentHealth);
            Assert.IsFalse(trap.Crushed);
            Assert.AreEqual(ClosingWallPhase.Holding, trap.Phase);
            Assert.AreEqual(1f, trap.Extension);
            yield return new WaitForSeconds(1.8f);
            Assert.AreEqual(ClosingWallPhase.Spent, trap.Phase);
            Assert.AreEqual(4f, player.CurrentHealth);
        }

        [UnityTest]
        public IEnumerator EscapingASideImpactLeavesOnlyTheImpactDamage()
        {
            Place(-12f, 4f);
            yield return new WaitForSeconds(.6f);
            Place(0f, 4f);
            for (int i = 0; i < 75 && !trap.Hit; i++) yield return new WaitForFixedUpdate();
            Assert.IsTrue(trap.Hit);
            Assert.AreEqual(4f, player.CurrentHealth);
            Place(3f, 2f);
            yield return new WaitForSeconds(.7f);
            Assert.AreEqual(ClosingWallPhase.Holding, trap.Phase);
            Assert.AreEqual(4f, player.CurrentHealth);
        }

        [UnityTest]
        public IEnumerator TrappedSphereDiesOnceWithAnActiveShield()
        {
            var definition = ScriptableObject.CreateInstance<ShieldDefinition>();
            try
            {
                var shield = player.gameObject.AddComponent<DamageShield>();
                shield.Configure(definition);
                player.EquipShield(shield);
                int deaths = 0;
                player.Died += _ => deaths++;
                Place(-12f, 0f);
                yield return new WaitForSeconds(.45f);
                Place(0f, 0f);
                yield return new WaitForSeconds(1.4f);
                Assert.IsTrue(trap.Crushed);
                Assert.IsTrue(player.IsDead);
                Assert.AreEqual(1, deaths);
                Assert.Greater(shield.CurrentCapacity, 0f);
                Place(-4f, 0f);
                player.Revive(1f);
                yield return new WaitForSeconds(.8f);
                Assert.AreEqual(ClosingWallPhase.Spent, trap.Phase);
                Assert.AreEqual(1, deaths);
            }
            finally { Object.Destroy(definition); }
        }

        [UnityTest]
        public IEnumerator DeathDuringWarningClearsTheEncounter()
        {
            Place(-12f, -3f);
            yield return new WaitForSeconds(.4f);
            Assert.AreEqual(ClosingWallPhase.Warning, trap.Phase);
            player.ForceDeath(null, CombatFaction.Environment, null);
            yield return new WaitForFixedUpdate();
            player.Revive(1f);
            yield return new WaitForSeconds(1.2f);
            Assert.AreEqual(ClosingWallPhase.Spent, trap.Phase);
            Assert.IsFalse(trap.Hit);
            Assert.AreEqual(0f, trap.Extension);
        }
    }
}
#endif

using System.Collections;
using System.Linq;
#if UNITY_EDITOR
using System.IO;
using System.Reflection;
using SphereCorridor.Progression;
using UnityEditor;
#endif
using NUnit.Framework;
using SphereCorridor.Combat;
using SphereCorridor.Corridor;
using SphereCorridor.Corridor.Grid;
using SphereCorridor.Foundation;
using SphereCorridor.Movement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SphereCorridor.Tests.PlayMode
{
    public sealed class PlayerRecoveryTests
    {
        private Scene scene;
        private float originalScale;

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator FallingThroughASideBreachConsumesOneLifeAndReturnsOnDeck()
        {
            originalScale = Time.timeScale;
            Time.timeScale = 1f;
            var definition = AssetDatabase.LoadAssetAtPath<CorridorRunDefinition>(
                "Assets/_Project/Definitions/Generation/StandardRun.asset");
            var pending = typeof(GameBootstrap).GetField("pendingCourse", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNull(pending.GetValue(null));
            try
            {
                pending.SetValue(null, definition.GeneratePlayable(12, 1, 2));
                yield return SceneManager.LoadSceneAsync(SceneIds.GameplayPath, LoadSceneMode.Additive);
                scene = SceneManager.GetSceneByPath(SceneIds.GameplayPath);
                yield return null;
                var root = scene.GetRootGameObjects().Single(o => o.name == "Level");
                var run = root.GetComponentInChildren<MovementLabRespawner>();
                var body = run.GetComponent<Rigidbody>();
                var opening = root.GetComponentsInChildren<BoundaryOpening>().First(o => o.IsBreach &&
                    o.GetComponentInParent<CorridorSegmentInstance>().SequenceNumber == 1);
                int initial = run.RemainingLives;
                body.position = opening.transform.TransformPoint(new Vector3(0f, .6f, .35f));
                yield return new WaitForFixedUpdate();
                body.position = opening.transform.TransformPoint(new Vector3(0f, .6f, -.3f));
                for (int i = 0; i < 4; i++) yield return new WaitForFixedUpdate();
                Assert.AreEqual(initial - 1, run.RemainingLives);
                Assert.AreEqual("Breccia laterale", run.LastCause);
                Assert.IsFalse(run.RecoveryPending);
                Assert.IsFalse(run.ShowingResult);
                Assert.Less(body.position.x, opening.transform.position.x);
                Assert.Less(Mathf.Abs(body.position.z), 6f);
                Assert.Greater(body.position.y, .35f);
            }
            finally { pending.SetValue(null, null); }
        }

        [UnityTest]
        public IEnumerator HardVictorySavesFourLivesAndLoadsThemIntoGameplay()
        {
            originalScale = Time.timeScale;
            Time.timeScale = 1f;
            string directory = Path.Combine(Path.GetTempPath(), "sc-p2-" + System.Guid.NewGuid().ToString("N"));
            var slot = new CampaignSave(directory, false);
            var definition = AssetDatabase.LoadAssetAtPath<CorridorRunDefinition>(
                "Assets/_Project/Definitions/Generation/StandardRun.asset");
            const BindingFlags transfer = BindingFlags.Static | BindingFlags.NonPublic;
            var course = typeof(GameBootstrap).GetField("pendingCourse", transfer);
            var owner = typeof(GameBootstrap).GetField("pendingSession", transfer);
            Assert.That(course.GetValue(null), Is.Null);
            Assert.That(owner.GetValue(null), Is.Null);
            try
            {
                var game = CampaignSession.Start(definition, slot, 2, 2, "balanced", 2201);
                for (int i = 1; i <= 2; i++)
                {
                    course.SetValue(null, game.Open());
                    owner.SetValue(null, game);
                    yield return SceneManager.LoadSceneAsync(SceneIds.GameplayPath, LoadSceneMode.Additive);
                    scene = SceneManager.GetSceneByPath(SceneIds.GameplayPath);
                    yield return null;
                    var root = scene.GetRootGameObjects().Single(o => o.name == "Level");
                    var stream = root.GetComponentInChildren<CorridorSegmentStreamer>();
                    var player = root.GetComponentInChildren<MovementLabRespawner>();
                    Assert.That(stream.Session, Is.SameAs(game));
                    Assert.That(player.RemainingLives, Is.EqualTo(i == 1 ? 3 : 4));
                    Assert.That(owner.GetValue(null), Is.Null);
                    Assert.That(course.GetValue(null), Is.Null);
                    if (i == 2) break;

                    Assert.IsTrue(player.TryAddLives(2));
                    Assert.IsTrue(player.GetComponent<Health>().ForceDeath(null, CombatFaction.Environment, null));
                    yield return new WaitForFixedUpdate();
                    Assert.That(player.RemainingLives, Is.EqualTo(4));
                    Assert.IsFalse(player.RecoveryPending);
                    // Stream the first linear stage up to its real finish sensor, without driving it.
                    Assert.That(stream.Split, Is.Null);
                    var advance = typeof(CorridorSegmentStreamer).GetMethod("RetireRearAndCreateNext",
                        BindingFlags.Instance | BindingFlags.NonPublic);
                    for (int j = stream.CreatedSegmentCount; j < stream.PlannedSegmentCount; j++)
                        Assert.IsTrue((bool)advance.Invoke(stream, null));
                    player.GetComponent<Rigidbody>().position = new Vector3(stream.FinishX + .1f, .65f, 0);
                    for (int frame = 0; frame < 120 && !player.ShowingResult; frame++) yield return null;
                    Assert.IsTrue(player.Won && player.VictorySaved, player.SaveError);
                    Assert.IsFalse(player.TryAddLives(1));
                    yield return SceneManager.UnloadSceneAsync(scene);
                    Assert.That(Time.timeScale, Is.EqualTo(1f));
                    game = CampaignSession.Read(definition, slot);
                    Assert.That(game.Index, Is.EqualTo(2));
                }
            }
            finally
            {
                owner.SetValue(null, null);
                course.SetValue(null, null);
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }
#endif

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (scene.IsValid() && scene.isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(scene);
            }
            Time.timeScale = originalScale;
        }

        [UnityTest]
        public IEnumerator DeathAndFallKeepTheSameSegmentsAndLastLifeFreezesPlay()
        {
            originalScale = Time.timeScale;
            Time.timeScale = 1f;
            yield return SceneManager.LoadSceneAsync(SceneIds.GameplayPath, LoadSceneMode.Additive);
            scene = SceneManager.GetSceneByPath(SceneIds.GameplayPath);
            yield return null;
            var level = scene.GetRootGameObjects().Single(root => root.name == "Level");
            var stream = level.GetComponentInChildren<CorridorSegmentStreamer>();
            var run = level.GetComponentInChildren<MovementLabRespawner>();
            var hp = run.GetComponent<Health>();
            var body = run.GetComponent<Rigidbody>();
            var weapon = run.GetComponent<PlayerWeaponController>();
            var originals = stream.GetComponentsInChildren<CorridorSegmentInstance>();
            var route = stream.Route;
            Assert.That(route, Is.Not.Null);
            Assert.That(originals.Length, Is.EqualTo(3));
            Assert.That(run.RemainingLives, Is.EqualTo(3));
            var hit = new DamagePacket(99f, null, CombatFaction.Enemy, body.position, Vector3.left, weapon.Definition.DamageType);
            var pool = weapon.Factory as ProjectilePoolFactory;
            Assert.That(pool, Is.Not.Null);
            var shot = new ProjectileSpawnRequest(body.position + Vector3.up * 6f, Vector3.right,
                run.gameObject, CombatFaction.Player, weapon.Definition);
            Assert.That(pool.TrySpawn(shot), Is.True);
            Assert.That(pool.CountActive, Is.GreaterThan(0));
            float x = body.position.x;
            Assert.That(hp.ApplyDamage(hit).Killed, Is.True);
            Assert.That(hp.ApplyDamage(hit).Accepted, Is.False);
            Assert.That(run.RemainingLives, Is.EqualTo(2));
            yield return new WaitForFixedUpdate();
            Assert.That(run.RecoveryPending, Is.False);
            Assert.That(pool.CountActive, Is.Zero);
            Assert.That(body.position.x, Is.EqualTo(x).Within(0.5f));
            Assert.That(hp.HasSpawnProtection, Is.True);
            Assert.That(hp.ApplyDamage(hit).Accepted, Is.False);
            Assert.That(hp.CurrentHealth, Is.EqualTo(hp.MaximumHealth));
            body.position = new Vector3(body.position.x + 2f, -10f, 0f);
            yield return new WaitForFixedUpdate();
            Assert.That(run.RemainingLives, Is.EqualTo(1));
            Assert.That(body.position.y, Is.GreaterThan(0.4f));
            Assert.That(body.position.x, Is.LessThan(x - 2f));
            Assert.That(stream.Route, Is.SameAs(route));
            CollectionAssert.AreEquivalent(originals, stream.GetComponentsInChildren<CorridorSegmentInstance>());
            Assert.That(hp.ForceDeath(null, CombatFaction.Environment, null), Is.True);
            for (int frame = 0; frame < 60 && !run.ShowingResult; frame++)
            {
                yield return null;
            }
            Assert.That(run.ShowingResult && run.IsGameOver, Is.True);
            Assert.That(hp.IsDead, Is.True);
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(run.GetComponent<PlayerInputReader>().IsSuspended, Is.True);
            Assert.That(weapon.enabled, Is.False);
            yield return SceneManager.UnloadSceneAsync(scene);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }
    }
}

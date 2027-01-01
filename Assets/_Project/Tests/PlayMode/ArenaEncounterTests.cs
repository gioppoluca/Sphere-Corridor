#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SphereCorridor.Combat;
using SphereCorridor.Corridor;
using SphereCorridor.Foundation;
using SphereCorridor.Movement;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SphereCorridor.Tests.PlayMode
{
    public sealed class ArenaEncounterTests
    {
        private Scene scene;
        private float originalScale;
        private FieldInfo pending;

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            pending?.SetValue(null, null);
            if (scene.IsValid() && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
            Time.timeScale = originalScale;
        }

        [UnityTest]
        public IEnumerator StraightRouteKeepsTheCommonExit() => ExerciseSplit(0);

        [UnityTest]
        public IEnumerator DiagonalReturnSurvivesLocalRecovery() => ExerciseSplit(1);

        [UnityTest]
        public IEnumerator DropReturnsFromBelow() => ExerciseSplit(1, 2201);

        [UnityTest]
        public IEnumerator UpperCrossingKeepsTheOriginalHeight() => ExerciseSplit(0, 2201);

        [UnityTest]
        public IEnumerator OneWayLandingAcceptsAnAirborneVehicle() => ExerciseSplit(1, 2207);

        [UnityTest]
        public IEnumerator LowerLaneHasNoOverheadCollider() => ExerciseSplit(0, 2207);

        [UnityTest]
        public IEnumerator OpenDoorCarriesTheRingAcrossTheSideWall() => ExerciseSplit(1, 2202);

        [UnityTest]
        public IEnumerator TransferMovesOnceAndRestoresTheSharedExit() => ExerciseSplit(1, 2212);

        [UnityTest]
        public IEnumerator CentralApproachPassesThePortal() => ExerciseSplit(0, 2212);

        [UnityTest]
        public IEnumerator CentralApproachPassesTheClosedDoor() => ExerciseSplit(0, 2202);

        [UnityTest]
        public IEnumerator SixthExitThenNextForkPreservesHistoryAndLifeCount()
        {
            originalScale = Time.timeScale;
            Time.timeScale = 1f;
            var settings = AssetDatabase.LoadAssetAtPath<CorridorRunDefinition>(
                "Assets/_Project/Definitions/Generation/StandardRun.asset");
            pending = typeof(GameBootstrap).GetField("pendingCourse", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(pending.GetValue(null), Is.Null);
            pending.SetValue(null, settings.GeneratePlayable(20, 1, 12));
            yield return SceneManager.LoadSceneAsync(SceneIds.GameplayPath, LoadSceneMode.Additive);
            scene = SceneManager.GetSceneByPath(SceneIds.GameplayPath);
            yield return null;
            var level = scene.GetRootGameObjects().Single(root => root.name == "Level");
            var stream = level.GetComponentInChildren<CorridorSegmentStreamer>();
            var run = level.GetComponentInChildren<MovementLabRespawner>();
            var body = run.GetComponent<Rigidbody>();
            var first = stream.Split;
            Assert.That(first.ExitCount, Is.EqualTo(6));
            Assert.That(run.DebugLives(2), Is.True);
            StringAssert.Contains("Split ahead", stream.ApproachFork());
            body.position = new Vector3(first.CommitX - .18f, .6f, 4.8f * first.Side);
            body.linearVelocity = Vector3.right * 7f;
            for (int i = 0; i < 300 && body.position.x < first.ForkStart + 39f; ++i)
                yield return new WaitForFixedUpdate();
            Assert.That(first.Choice, Is.EqualTo(5));
            Assert.That(body.position.x, Is.GreaterThanOrEqualTo(first.ForkStart + 39f));
            StringAssert.Contains("Approaching", stream.ApproachReturn(false));
            for (int i = 0; i < 400 && stream.Split == first; ++i) yield return new WaitForFixedUpdate();
            Assert.That(stream.Route.RegionIndex, Is.EqualTo(1));
            Assert.That(stream.Split.Pending, Is.True);
            Assert.That(stream.Route.History(true), Is.EqualTo("F"));
            Assert.That(run.RemainingLives, Is.EqualTo(2));
            StringAssert.Contains("Split ahead", stream.ApproachFork());
        }

        private IEnumerator ExerciseSplit(int choice, int seed = 2203)
        {
            originalScale = Time.timeScale;
            Time.timeScale = 1f;
            var settings = AssetDatabase.LoadAssetAtPath<CorridorRunDefinition>(
                "Assets/_Project/Definitions/Generation/StandardRun.asset");
            pending = typeof(GameBootstrap).GetField("pendingCourse", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(pending.GetValue(null), Is.Null);
            pending.SetValue(null, settings.GeneratePlayable(10, 1, seed));
            yield return SceneManager.LoadSceneAsync(SceneIds.GameplayPath, LoadSceneMode.Additive);
            scene = SceneManager.GetSceneByPath(SceneIds.GameplayPath);
            yield return null;
            var level = scene.GetRootGameObjects().Single(root => root.name == "Level");
            var stream = level.GetComponentInChildren<CorridorSegmentStreamer>();
            var run = level.GetComponentInChildren<MovementLabRespawner>();
            var body = run.GetComponent<Rigidbody>();
            var split = stream.Split;
            Assert.That(stream.enabled, Is.True, stream.FailureReason);
            Assert.That(split, Is.Not.Null);
            var variants = stream.GetComponentsInChildren<CorridorSegmentInstance>(true)
                .Where(s => s.Definition.SegmentId.Contains("_return_")).ToArray();
            Assert.That(variants.Length, Is.EqualTo(2));
            Assert.That(variants.All(s => !s.gameObject.activeSelf), Is.True);
            var expected = variants.Single(s => s.Definition.SegmentId == split.RouteFor(choice).Path.Variant.Id);
            StringAssert.Contains("Choose", stream.ApproachNextArena());
            StringAssert.Contains("Split ahead", stream.ApproachFork());
            Assert.That(stream.CreatedSegmentCount, Is.EqualTo(split.ForkIndex + 1));
            // Supply a known crossing state. The motor, floor contacts and streaming run normally thereafter.
            bool airborne = seed == 2201 && choice == 0 || seed == 2207 && choice == 1;
            float lateral = split.Side * choice * (seed == 2203 ? 2f : 4f);
            body.position = new Vector3(split.CommitX - .18f, airborne ? 1.85f : .6f, lateral);
            body.linearVelocity = Vector3.right * 7f;
            for (int i = 0; i < 350 && body.position.x < split.ForkStart + 40.2f; i++)
                yield return new WaitForFixedUpdate();
            Assert.That(split.Choice, Is.EqualTo(choice));
            Assert.That(body.position.x, Is.GreaterThan(split.ForkStart + 40f));
            Assert.That(Mathf.Abs(body.position.z - split.Offset(choice)), Is.LessThan(5.5f));
            Assert.That(run.RemainingLives, Is.EqualTo(3));
            float y = .6f + split.Elevation(choice);
            Assert.That(body.position.y, Is.EqualTo(y).Within(.15f));
            Assert.That(stream.FinishX - stream.StartX, Is.EqualTo(split.RouteFor(choice).TravelDistance));
            Assert.That(split.Transferred, Is.EqualTo(seed == 2212 && choice == 1));
            // Skip the ordinary hazards, letting the streaming window and camera catch up.
            for (int i = split.ForkIndex + 1; i < split.JoinIndex(choice); ++i)
            {
                body.position = new Vector3(stream.StartX + i * 40f + 16.8f, y, split.Offset(choice));
                for (int frame = 0; frame < 100 && stream.CreatedSegmentCount < i + 2; ++frame) yield return null;
                Assert.That(stream.CreatedSegmentCount, Is.GreaterThanOrEqualTo(i + 2));
            }
            Assert.That(expected.gameObject.activeInHierarchy, Is.True);
            Assert.That(stream.GetComponentsInChildren<CorridorSegmentInstance>()
                .Count(s => s.Definition.SegmentId.Contains("_return_")), Is.EqualTo(1));
            body.position = new Vector3(split.JoinStart + 2f, y, split.Offset(choice));
            yield return new WaitForFixedUpdate();
            var weapon = run.GetComponent<PlayerWeaponController>();
            run.GetComponent<Health>().ForceDeath(null, CombatFaction.Enemy, weapon.Definition.DamageType);
            yield return new WaitForFixedUpdate();
            Assert.That(run.RemainingLives, Is.EqualTo(2));
            Assert.That(split.Choice, Is.EqualTo(choice));
            Assert.That(body.position.x, Is.GreaterThanOrEqualTo(split.JoinStart));
            Assert.That(run.ShowingResult, Is.False);
            Assert.That(body.position.y, Is.EqualTo(y).Within(.15f));
            for (int i = 0; i < 350 && body.position.x < split.JoinStart + 30f; ++i)
                yield return new WaitForFixedUpdate();
            Assert.That(body.position.x, Is.GreaterThanOrEqualTo(split.JoinStart + 30f));
            Assert.That(Mathf.Abs(body.position.z), Is.LessThan(1f));
            Assert.That(body.position.y, Is.EqualTo(.6f).Within(.15f));
            StringAssert.Contains("final_arena", stream.ApproachNextArena());
        }

        [UnityTest]
        public IEnumerator FinalArenaKeepsDamageAndRequiresExitBeforeCruise()
        {
            originalScale = Time.timeScale;
            Time.timeScale = 1f;
            var settings = AssetDatabase.LoadAssetAtPath<CorridorRunDefinition>(
                "Assets/_Project/Definitions/Generation/StandardRun.asset");
            var transfer = typeof(GameBootstrap).GetField("pendingCourse", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(transfer.GetValue(null), Is.Null);
            pending = transfer;
            pending.SetValue(null, settings.Generate(5, 1, 2201));
            yield return SceneManager.LoadSceneAsync(SceneIds.GameplayPath, LoadSceneMode.Additive);
            scene = SceneManager.GetSceneByPath(SceneIds.GameplayPath);
            yield return null;
            var level = scene.GetRootGameObjects().Single(root => root.name == "Level");
            var stream = level.GetComponentInChildren<CorridorSegmentStreamer>();
            var run = level.GetComponentInChildren<MovementLabRespawner>();
            var body = run.GetComponent<Rigidbody>();
            var motor = run.GetComponent<PlayerMovementMotor>();
            var weapon = run.GetComponent<PlayerWeaponController>();
            var plasma = weapon.Definition.DamageType;
            StringAssert.Contains("final_arena", stream.ApproachNextArena());
            for (int i = 0; i < 80 && stream.ActiveArena == null; i++) yield return new WaitForFixedUpdate();
            var arena = stream.ActiveArena;
            Assert.That(arena, Is.Not.Null);
            Assert.That(arena.Final, Is.True);
            Assert.That(arena.State.Phase, Is.EqualTo(ArenaPhase.Locked));
            Assert.That(motor.TargetSpeed, Is.Zero);
            Assert.That(stream.ReachedExit(new Vector3(stream.FinishX, .6f, 0f)), Is.False);
            var boss = arena.GetComponentInChildren<Health>();
            // Fire straight through the visible perimeter from the nearest legal firing position.
            body.position = new Vector3(arena.State.LimitX, .6f, 0f);
            yield return new WaitForFixedUpdate();
            var shot = new ProjectileSpawnRequest(body.position + Vector3.right * .691f, Vector3.right,
                run.gameObject, CombatFaction.Player, weapon.Definition);
            Assert.That(weapon.Factory.TrySpawn(shot), Is.True);
            for (int i = 0; i < 20 && arena.Integrity == 15f; i++) yield return new WaitForFixedUpdate();
            Assert.That(arena.Integrity, Is.EqualTo(14f));
            run.GetComponent<Health>().ForceDeath(null, CombatFaction.Enemy, plasma);
            yield return new WaitForFixedUpdate();
            Assert.That(run.RemainingLives, Is.EqualTo(2));
            Assert.That(arena.Integrity, Is.EqualTo(14f));
            Assert.That(body.position.x, Is.InRange(arena.State.EnterX, arena.State.LimitX));
            Assert.That(stream.ActiveArena, Is.SameAs(arena));
            boss.ApplyDamage(new DamagePacket(7f, run.gameObject, CombatFaction.Player, body.position, Vector3.right, plasma));
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(arena.SecondPhase);
            Assert.IsFalse(arena.Charging);
            Assert.AreEqual(7f, arena.Integrity);
            Assert.AreEqual(ArenaPhase.Locked, arena.State.Phase);
            boss.ApplyDamage(new DamagePacket(20f, run.gameObject, CombatFaction.Player, body.position, Vector3.right, plasma));
            yield return new WaitForFixedUpdate();
            Assert.That(arena.State.Phase, Is.EqualTo(ArenaPhase.Cleared));
            Assert.That(run.Won, Is.False);
            Assert.That(arena.transform.Find("Exit Lock").gameObject.activeSelf, Is.False);
            body.position = new Vector3(arena.State.EndX + .1f, .6f, 0f);
            yield return new WaitForFixedUpdate();
            Assert.That(stream.ActiveArena, Is.Null);
            Assert.That(motor.TargetSpeed, Is.GreaterThan(0f));
            Assert.That(run.Won, Is.False);
        }
    }
}
#endif

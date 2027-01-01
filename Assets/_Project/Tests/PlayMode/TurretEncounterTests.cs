#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using SphereCorridor.Combat;
using SphereCorridor.Corridor;
using SphereCorridor.Corridor.Grid;
using SphereCorridor.Enemies;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace SphereCorridor.Tests.PlayMode
{
    public sealed class TurretEncounterTests
    {
        private GameObject stage;
        private SegmentBlueprintDefinition grid;
        private Health player;
        private Camera view;
        private CorridorTurret turret;
        private float original;

        private void Create(int level, int seed)
        {
            turret = (CorridorTurret)CreateEncounter(level, seed);
        }

        private SentryController CreateEncounter(int level, int seed)
        {
            original = Time.timeScale;
            Time.timeScale = 1f;
            const string root = "Assets/_Project/Definitions/";
            var run = AssetDatabase.LoadAssetAtPath<CorridorRunDefinition>(root + "Generation/StandardRun.asset");
            grid = run.GeneratePlayable(level, 1, seed).Ordinary(1).CreateBlueprint();
            stage = new GameObject("Turret range");
            stage.transform.position = Vector3.up * 850f;
            var actor = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            actor.transform.SetParent(stage.transform, false);
            player = actor.AddComponent<Health>();
            player.Configure(AssetDatabase.LoadAssetAtPath<HealthDefinition>(root + "Combat/PlayerHealth.asset"));
            view = new GameObject("Range view").AddComponent<Camera>();
            view.transform.SetParent(stage.transform, false);
            view.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            view.cullingMask = 0;
            var assembler = stage.AddComponent<GridSegmentAssembler>();
            assembler.BindEncounter(player, view);
            Assert.IsTrue(assembler.ConfigureAndBuild(grid));
            var unit = stage.GetComponentInChildren<SentryController>();
            Assert.IsNotNull(unit);
            Assert.IsNotNull(unit.GetComponentInChildren<MeshRenderer>());
            view.transform.position = unit.transform.position + 15f * Vector3.up;
            actor.transform.position = unit.transform.position + Vector3.left * 10f;
            Physics.SyncTransforms();
            return unit;
        }

        [UnityTest]
        public IEnumerator ScoutSpotsTheSphereBeforeTheTrackerCanSeeIt()
        {
            CreateEncounter(30, 33);
            var units = stage.GetComponentsInChildren<SentryController>();
            var scout = units.Single(x => x.Role == SquadRole.Scout);
            var tracker = units.Single(x => x.Style == PatrolStyle.Hunt);
            view.transform.position = stage.transform.position + 22f * Vector3.up;
            player.transform.position = stage.transform.position + new Vector3(-15f, .7f, -4.5f);
            Physics.SyncTransforms();
            yield return new WaitForSeconds(.45f);
            Assert.IsTrue(scout.Linked);
            Assert.AreEqual(HuntPhase.InspectReport, tracker.Hunting);
            Assert.AreEqual(0, tracker.ShotsFired + scout.ShotsFired);
            Assert.IsFalse(tracker.Locked);
        }

        [UnityTest]
        public IEnumerator SupportRepairsOnlyTheWoundedAllyAndConsumesOneCharge()
        {
            CreateEncounter(32, 8);
            var units = stage.GetComponentsInChildren<SentryController>();
            var support = units.Single(x => x.Role == SquadRole.Support);
            var guard = units.Single(x => x.Role == SquadRole.Armed);
            player.transform.position = stage.transform.position + new Vector3(-15f, .7f, 0f);
            var hull = guard.GetComponent<Health>();
            yield return new WaitForSeconds(.2f);
            Assert.AreEqual(2, support.RepairsLeft);
            var packet = new DamagePacket(1f, player.gameObject, CombatFaction.Player, guard.transform.position,
                Vector3.right, guard.Gun.DamageType);
            hull.ApplyDamage(packet);
            Assert.Less(hull.CurrentHealth, hull.MaximumHealth);
            yield return new WaitForSeconds(1.35f);
            Assert.AreEqual(hull.MaximumHealth, hull.CurrentHealth);
            Assert.AreEqual(1, support.RepairsLeft);
            Assert.AreEqual(0, support.ShotsFired);
        }

        [UnityTest]
        public IEnumerator CoordinatorKeepsTheTwoWeaponWarningsSeparate()
        {
            CreateEncounter(35, 46);
            var units = stage.GetComponentsInChildren<SentryController>();
            var leader = units.Single(x => x.Role == SquadRole.Coordinator);
            var armed = units.Where(x => x.Role == SquadRole.Armed).ToArray();
            Assert.AreEqual(2, armed.Length);
            view.transform.position = stage.transform.position + 23f * Vector3.up;
            player.transform.position = stage.transform.position + new Vector3(-5f, .7f, 0);
            Physics.SyncTransforms();
            for (int tick = 0; tick < 180; ++tick)
            {
                yield return new WaitForFixedUpdate();
                Assert.IsFalse(armed[0].Locked && armed[1].Locked);
            }
            Assert.IsTrue(leader.Linked);
            Assert.AreEqual(0, leader.ShotsFired);
            Assert.Greater(armed[0].ShotsFired + armed[1].ShotsFired, 0);
        }

        [UnityTest]
        public IEnumerator ReportMovesTheTrackerWithoutAuthorisingAWeapon()
        {
            var unit = CreateEncounter(22, 90);
            var point = unit.transform.position + Vector3.left * 18f;
            player.transform.position = point;
            Physics.SyncTransforms();
            stage.GetComponent<GridSegmentAssembler>().SimulateSighting(point);
            yield return new WaitForSeconds(.3f);
            Assert.AreEqual(HuntPhase.InspectReport, unit.Hunting);
            Assert.Less(unit.PursuitOffset, -.4f);
            Assert.IsFalse(unit.Charging || unit.Ramming);
            Assert.AreEqual(0, unit.ShotsFired);
        }

        [UnityTest]
        public IEnumerator TrackerPursuesBeyondItsOldLimitsWithoutRearShots()
        {
            var unit = CreateEncounter(22, 90);
            var home = unit.transform.position;
            yield return new WaitForSeconds(.4f);
            player.transform.position = home + Vector3.right * 10f + Vector3.forward * 3f;
            Physics.SyncTransforms();
            yield return new WaitForSeconds(1.05f);
            Assert.IsTrue(unit.Active && unit.Trailing);
            Assert.Greater(unit.PursuitOffset, 5.5f);
            Assert.Greater(unit.transform.position.z - home.z, 1f);
            Assert.AreEqual(0, unit.ShotsFired);
            player.transform.position = home + Vector3.right * 17.1f;
            Physics.SyncTransforms();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(unit != null && !unit.Active);
            yield return new WaitForSeconds(.35f);
            Assert.IsTrue(unit != null && unit.GetComponentInChildren<MeshRenderer>().enabled);
            view.transform.position += Vector3.right * 50f;
            yield return new WaitForSeconds(.25f);
            Assert.IsTrue(unit == null);
        }

        [UnityTest]
        public IEnumerator RamImpactConsumesOneUnitAndDamagesOnlyOnce()
        {
            var unit = CreateEncounter(28, 66);
            var ball = player.gameObject.AddComponent<Rigidbody>();
            ball.useGravity = false;
            yield return new WaitForSeconds(.45f);
            Assert.IsTrue(unit.Ramming && !unit.Launched);
            Assert.AreEqual(5f, player.CurrentHealth);
            yield return new WaitForSeconds(2.2f);
            Assert.IsTrue(unit == null || !unit.Active);
            Assert.AreEqual(3f, player.CurrentHealth);
        }

        [UnityTest]
        public IEnumerator TwoDodgesConsumeOnlyTheChargesAndTheTrackerStaysActive()
        {
            var unit = CreateEncounter(28, 66);
            yield return new WaitForSeconds(.4f);
            Assert.IsTrue(unit.Ramming);
            var end = unit.RamEnd;
            player.transform.position += Vector3.back * 3f;
            Physics.SyncTransforms();
            yield return new WaitForSeconds(.45f);
            Assert.AreEqual(end, unit.RamEnd);
            Assert.IsFalse(unit.Launched);
            yield return new WaitForSeconds(.85f);
            Assert.IsTrue(unit.Launched);
            Assert.AreEqual(0, unit.ShotsFired);
            view.transform.position = player.transform.position + 22f * Vector3.up;
            for (int i = 0; i < 80 && unit != null && unit.Ramming; ++i) yield return new WaitForFixedUpdate();
            Assert.IsTrue(unit != null && unit.Active && unit.Trailing);
            Assert.AreEqual(1, unit.ChargesUsed);
            Assert.Greater(unit.RecoveryLeft, 0f);
            for (int i = 0; i < 110 && !unit.Ramming; ++i) yield return new WaitForFixedUpdate();
            Assert.IsTrue(unit.Ramming && !unit.Launched);
            Assert.AreEqual(1, unit.ChargesUsed);
            Assert.Greater(unit.RamEnd.x, unit.transform.position.x);
            player.transform.position += Vector3.forward * 3f;
            Physics.SyncTransforms();
            for (int i = 0; i < 170 && unit != null && unit.Ramming; ++i) yield return new WaitForFixedUpdate();
            Assert.IsTrue(unit != null && unit.Active);
            Assert.AreEqual(2, unit.ChargesUsed);
            Assert.AreEqual(unit.ChargeLimit, unit.ChargesUsed);
            Assert.AreEqual(5f, player.CurrentHealth);
            player.transform.position = unit.transform.position + Vector3.right * 7f;
            Physics.SyncTransforms();
            float start = unit.transform.position.x;
            yield return new WaitForSeconds(1.1f);
            Assert.Greater(unit.transform.position.x, start);
            Assert.IsTrue(unit.Active && !unit.Ramming);
        }

        [UnityTest]
        public IEnumerator LostVisibilityDuringWarningDoesNotSpendAnAttempt()
        {
            var unit = CreateEncounter(28, 66);
            yield return new WaitForSeconds(.4f);
            Assert.IsTrue(unit.Ramming && !unit.Launched);
            view.enabled = false;
            yield return new WaitForSeconds(.1f);
            Assert.IsFalse(unit.Ramming);
            Assert.AreEqual(0, unit.ChargesUsed);
            Assert.IsTrue(unit.Active);
        }

        [UnityTest]
        public IEnumerator TrackerLosesSightCancelsWarningAndReturns()
        {
            var unit = CreateEncounter(22, 90);
            var home = unit.transform.position;
            yield return new WaitForSeconds(.4f);
            Assert.IsTrue(unit.Charging);
            Assert.Less(unit.PursuitOffset, -.1f);
            view.enabled = false;
            yield return new WaitForSeconds(.25f);
            Assert.AreEqual(HuntPhase.Search, unit.Hunting);
            Assert.IsFalse(unit.Charging);
            Assert.AreEqual(0, unit.ShotsFired);
            yield return new WaitForSeconds(1.7f);
            Assert.AreEqual(HuntPhase.Patrol, unit.Hunting);
            Assert.AreEqual(home.x, unit.transform.position.x, .03f);
            view.enabled = true;
            yield return new WaitForSeconds(.75f);
            Assert.AreEqual(0, unit.ShotsFired);
            yield return new WaitForSeconds(.68f);
            Assert.AreEqual(1, unit.ShotsFired);
        }

        [UnityTest]
        public IEnumerator TrackerCannotKeepALockAcrossRetirementOrSpawnOnRecovery()
        {
            var unit = CreateEncounter(22, 90);
            var home = unit.transform.position;
            yield return new WaitForSeconds(.4f);
            Assert.IsTrue(unit.Charging);
            stage.SetActive(false);
            Assert.IsFalse(unit.Charging);
            Assert.AreEqual(HuntPhase.Patrol, unit.Hunting);
            stage.SetActive(true);
            player.Revive(1f);
            player.transform.position = home + Vector3.left * 4f;
            Physics.SyncTransforms();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.IsFalse(unit.Active);
            Assert.IsFalse(unit.GetComponent<Collider>().enabled);
            Assert.AreEqual(0, unit.ShotsFired);
        }

        [UnityTest]
        public IEnumerator WeaverMovesBeforeWarningAndFiresOneWeb()
        {
            var unit = CreateEncounter(15, 20);
            var start = unit.transform.position;
            yield return new WaitForSeconds(.5f);
            Assert.Greater(Mathf.Abs(unit.transform.position.z - start.z), .6f);
            Assert.IsTrue(unit.Charging);
            Assert.AreEqual(0, unit.ShotsFired);
            yield return new WaitForSeconds(.9f);
            Assert.AreEqual(1, unit.ShotsFired);
        }

        [UnityTest]
        public IEnumerator BulwarkWarnsBeforeLaunchingAnInterceptableMissile()
        {
            var unit = CreateEncounter(18, 7);
            yield return new WaitForSeconds(.5f);
            Assert.IsTrue(unit.Charging);
            Assert.AreEqual(0, unit.ShotsFired);
            yield return new WaitForSeconds(.75f);
            Assert.AreEqual(1, unit.ShotsFired);
            var missile = stage.GetComponentInChildren<ProjectileInstance>();
            Assert.IsNotNull(missile);
            Assert.IsTrue(missile.Destructible);
        }

        [UnityTest]
        public IEnumerator CoreAnnouncesDestinationThenWarnsBeforeAllTwelveBeams()
        {
            var unit = CreateEncounter(21, 39);
            var start = unit.transform.position;
            yield return new WaitForSeconds(.14f);
            Assert.IsTrue(unit.Repositioning);
            Assert.AreEqual(start, unit.transform.position);
            yield return new WaitForSeconds(.5f);
            Assert.Greater(Mathf.Abs(unit.transform.position.z - start.z), .9f);
            Assert.IsTrue(unit.Charging);
            Assert.AreEqual(0, unit.ShotsFired);
            yield return new WaitForSeconds(1.15f);
            Assert.AreEqual(12, unit.ShotsFired);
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
        public IEnumerator NoPulseWithoutVisibilityAndFullWarning()
        {
            Create(12, 18);
            view.enabled = false;
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(0, turret.ShotsFired);
            view.enabled = true;
            yield return new WaitForSeconds(.45f);
            Assert.IsTrue(turret.Charging);
            Assert.AreEqual(0, turret.ShotsFired);
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(1, turret.ShotsFired);
            Assert.AreEqual(4f, player.CurrentHealth);
        }

        [UnityTest]
        public IEnumerator SideStepDuringWarningAvoidsAllThreeBolts()
        {
            Create(16, 7);
            var home = turret.transform.position;
            yield return new WaitForSeconds(.4f);
            Assert.IsTrue(turret.Charging);
            var sight = turret.GetComponentInChildren<LineRenderer>();
            var aim = sight.GetPosition(1);
            player.transform.position += Vector3.forward * 2f;
            Physics.SyncTransforms();
            yield return new WaitForSeconds(.25f);
            Assert.AreEqual(aim, sight.GetPosition(1));
            yield return new WaitForSeconds(1.55f);
            Assert.AreEqual(3, turret.ShotsFired);
            Assert.AreEqual(5f, player.CurrentHealth);
            Assert.AreEqual(home, turret.transform.position);
            Assert.IsFalse(turret.Investigating);
        }

        [UnityTest]
        public IEnumerator LossOfVisibilityDuringBurstCancelsRemainingShots()
        {
            Create(16, 7);
            for (int tick = 0; tick < 100 && turret.ShotsFired == 0; tick++)
                yield return new WaitForFixedUpdate();
            Assert.AreEqual(2, turret.PendingShots);
            view.enabled = false;
            yield return new WaitForSeconds(.4f);
            Assert.IsFalse(turret.Locked);
            Assert.AreEqual(1, turret.ShotsFired);
        }
    }
}
#endif

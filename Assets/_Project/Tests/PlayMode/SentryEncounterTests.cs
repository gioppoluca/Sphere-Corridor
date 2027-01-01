#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using SphereCorridor.Combat;
using SphereCorridor.Corridor.Grid;
using SphereCorridor.Enemies;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace SphereCorridor.Tests.PlayMode
{
    public sealed class SentryEncounterTests
    {
        private const string Root = "Assets/_Project/Definitions/";
        private GameObject stage;
        private Health player;
        private SentryDrone drone;
        private Camera view;
        private float oldScale;

        [SetUp]
        public void CreateEncounter()
        {
            oldScale = Time.timeScale;
            Time.timeScale = 1f;
            stage = new GameObject("Sentry test");
            stage.transform.position = Vector3.up * 800f;
            var actor = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            actor.transform.SetParent(stage.transform, false);
            actor.transform.localPosition = new Vector3(-19f, 0.6f, 0f);
            player = actor.AddComponent<Health>();
            player.Configure(AssetDatabase.LoadAssetAtPath<HealthDefinition>(Root + "Combat/PlayerHealth.asset"));
            view = new GameObject("Range view").AddComponent<Camera>();
            view.transform.SetParent(stage.transform, false);
            view.transform.localPosition = new Vector3(3f, 15f, 0f);
            view.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            view.cullingMask = 0;
            var assembler = stage.AddComponent<GridSegmentAssembler>();
            assembler.BindEncounter(player, view);
            Assert.That(assembler.ConfigureAndBuild(AssetDatabase.LoadAssetAtPath<SegmentBlueprintDefinition>(
                Root + "Segments/SentryRangeGrid.asset")), Is.True);
            drone = stage.GetComponentInChildren<SentryDrone>();
            Physics.SyncTransforms();
        }

        [UnityTearDown]
        public IEnumerator Remove()
        {
            Time.timeScale = oldScale;
            Object.Destroy(stage);
            yield return null;
        }

        private void Enter()
        {
            player.transform.localPosition = new Vector3(-5f, 0.6f, 0f);
            Physics.SyncTransforms();
        }

        [UnityTest]
        public IEnumerator NoDamageBeforeEntryOrWithoutCameraThenOneHit()
        {
            yield return new WaitForSeconds(0.9f);
            Assert.That(drone.Active, Is.False);
            view.enabled = false;
            Enter();
            yield return new WaitForSeconds(1f);
            Assert.That(drone.ShotsFired, Is.Zero);
            view.enabled = true;
            yield return new WaitForSeconds(0.4f);
            Assert.That(drone.Charging, Is.True);
            Assert.That(drone.ShotsFired, Is.Zero);
            yield return new WaitForSeconds(1.25f);
            Assert.That(drone.ShotsFired, Is.EqualTo(1));
            Assert.That(player.CurrentHealth, Is.EqualTo(4f));
            Assert.That(player.IsProtected, Is.True);
            var impact = AssetDatabase.LoadAssetAtPath<DamageTypeDefinition>(Root + "Combat/ImpactDamage.asset");
            var hit = new DamagePacket(1f, drone.gameObject, CombatFaction.Enemy,
                player.transform.position, Vector3.left, impact);
            Assert.That(player.ApplyDamage(hit).Accepted, Is.False);
            yield return new WaitForSeconds(0.65f);
            Assert.That(player.ApplyDamage(hit).Accepted, Is.True);
        }

        [UnityTest]
        public IEnumerator SideStepDodgesTheLockedShotAndCleanupRemovesBolts()
        {
            Enter();
            yield return new WaitForSeconds(0.25f);
            Assert.That(drone.Charging, Is.True);
            player.transform.localPosition += Vector3.forward * 3f;
            Physics.SyncTransforms();
            yield return new WaitForSeconds(1.35f);
            Assert.That(player.CurrentHealth, Is.EqualTo(player.MaximumHealth));
            Assert.That(drone.ShotsFired, Is.EqualTo(1));
            Assert.That(stage.GetComponentInChildren<ProjectileInstance>(), Is.Not.Null);
            player.transform.localPosition = new Vector3(6f, 0.6f, 3f);
            yield return new WaitForSeconds(0.35f);
            Assert.IsTrue(drone != null && drone.Active);
            Assert.IsTrue(drone.GetComponentInChildren<MeshRenderer>().enabled);
            // The centre is outside but part of the shell still crosses the edge.
            view.orthographic = true;
            view.aspect = 1f;
            view.orthographicSize = 4f;
            view.transform.position = drone.transform.position + Vector3.up * 12f + Vector3.right * 4.1f;
            yield return new WaitForSeconds(.3f);
            Assert.IsTrue(drone != null);
            view.enabled = false;
            view.transform.position += Vector3.right * 10f;
            yield return new WaitForSeconds(.3f);
            Assert.IsTrue(drone != null);
            view.enabled = true;
            yield return new WaitForSeconds(.3f);
            Assert.That(drone == null, Is.True);
            Assert.That(stage.GetComponentsInChildren<ProjectileInstance>(true), Is.Empty);
        }

        [UnityTest]
        public IEnumerator SolidCoverDelaysAcquisition()
        {
            var cover = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cover.transform.SetParent(stage.transform, false);
            cover.transform.localPosition = new Vector3(0f, 1f, 0f);
            cover.transform.localScale = new Vector3(1f, 2f, 4f);
            Enter();
            yield return new WaitForSeconds(1.4f);
            Assert.That(drone.ShotsFired, Is.Zero);
            Assert.That(drone.Charging, Is.False);
            cover.SetActive(false);
            yield return new WaitForSeconds(0.35f);
            Assert.That(drone.Charging, Is.True);
            Assert.That(drone.ShotsFired, Is.Zero);
        }

        [UnityTest]
        public IEnumerator CompoundPlayerContactConsumesDroneOnce()
        {
            var ring = new GameObject("Ring probe");
            ring.transform.SetParent(player.transform, false);
            ring.transform.localPosition = Vector3.right * 0.42f;
            ring.AddComponent<BoxCollider>().size = new Vector3(0.42f, 0.3f, 0.9f);
            player.transform.localPosition = new Vector3(1.2f, 0.6f, 0f);
            var body = player.gameObject.AddComponent<Rigidbody>();
            body.useGravity = false;
            Physics.SyncTransforms();
            body.linearVelocity = Vector3.right * 3f;
            yield return new WaitForSeconds(0.65f);
            Assert.That(drone == null, Is.True);
            Assert.That(player.CurrentHealth, Is.EqualTo(4f));
            Assert.That(stage.GetComponentsInChildren<ProjectileInstance>(true), Is.Empty);
        }

        [UnityTest]
        public IEnumerator LosingALifePreservesThePatrolAndItsRemainingIntegrity()
        {
            Enter();
            yield return new WaitForFixedUpdate();
            var hp = drone.GetComponent<Health>();
            var type = AssetDatabase.LoadAssetAtPath<DamageTypeDefinition>(Root + "Combat/PlasmaDamage.asset");
            var hit = new DamagePacket(1f, player.gameObject, CombatFaction.Player, drone.transform.position, Vector3.right, type);
            Assert.That(hp.ApplyDamage(hit).HealthDamage, Is.EqualTo(1f));
            player.ForceDeath(null, CombatFaction.Environment, null);
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.That(drone != null && drone.Active, Is.True);
            player.Revive(2f);
            yield return new WaitForSeconds(1f);
            Assert.That(drone.Charging, Is.False);
            Assert.That(drone.ShotsFired, Is.Zero);
            Assert.That(hp.CurrentHealth, Is.EqualTo(2f));
        }

        [UnityTest]
        public IEnumerator PlayerBoltsDestroyTheDroneDuringCharge()
        {
            Enter();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            var weapon = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(Root + "Combat/PlayerPlasmaWeapon.asset");
            var health = drone.GetComponent<Health>();
            for (int i = 0; i < 3; i++)
            {
                var shot = new GameObject("Player probe");
                shot.transform.SetParent(stage.transform);
                shot.AddComponent<ProjectileInstance>().Launch(new ProjectileSpawnRequest(
                    drone.transform.position - Vector3.right * 2f, Vector3.right,
                    player.gameObject, CombatFaction.Player, weapon));
                yield return new WaitForSeconds(0.12f);
                Assert.That(health.CurrentHealth, Is.EqualTo(2f - i));
            }
            yield return new WaitForSeconds(0.3f);
            Assert.That(drone == null, Is.True);
            Assert.That(stage.GetComponentsInChildren<ProjectileInstance>(true), Is.Empty);
            Assert.That(player.CurrentHealth, Is.EqualTo(5f));
        }
    }
}
#endif

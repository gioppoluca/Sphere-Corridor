#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using SphereCorridor.Combat;
using SphereCorridor.Corridor;
using SphereCorridor.Corridor.Grid;
using SphereCorridor.Enemies;
using SphereCorridor.Progression;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace SphereCorridor.Tests.PlayMode
{
    public sealed class BonusEncounterTests
    {
        private const string Root = "Assets/_Project/Definitions/";
        private GameObject stage;
        private SegmentBlueprintDefinition grid;
        private Health player;
        private RunBonuses bonuses;
        private SentryDrone drone;
        private float original;

        [SetUp]
        public void SetUp()
        {
            original = Time.timeScale;
            Time.timeScale = 1f;
            stage = new GameObject("Reward test");
            stage.transform.position = Vector3.up * 930f;
            var run = AssetDatabase.LoadAssetAtPath<CorridorRunDefinition>(Root + "Generation/StandardRun.asset");
            var actor = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            actor.transform.SetParent(stage.transform, false);
            actor.transform.localPosition = new Vector3(-19f, .6f, 0f);
            actor.AddComponent<Rigidbody>().isKinematic = true;
            actor.AddComponent<SphereCollider>();
            player = actor.AddComponent<Health>();
            player.Configure(AssetDatabase.LoadAssetAtPath<HealthDefinition>(Root + "Combat/PlayerHealth.asset"));
            bonuses = actor.AddComponent<RunBonuses>();
            var route = run.GeneratePlayable(19, 1, 26);
            bonuses.Initialize(player, null, new BonusInventory(run.LevelProfile.Hazards.Bonuses, null, route.Level.Plan.Rewards));
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.transform.SetParent(stage.transform, false);
            camera.enabled = false;
            grid = route.Ordinary(1).CreateBlueprint();
            var assembler = stage.AddComponent<GridSegmentAssembler>();
            assembler.BindEncounter(player, camera);
            Assert.IsTrue(assembler.ConfigureAndBuild(grid));
            drone = stage.GetComponentInChildren<SentryDrone>();
            Assert.IsNotNull(drone);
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
        public IEnumerator EnvironmentKillDropsExactlyOneRewardAndCompoundContactCollectsItOnce()
        {
            var hp = drone.GetComponent<Health>();
            Assert.IsTrue(hp.ForceDeath(null, CombatFaction.Environment, null));
            Assert.IsFalse(hp.ForceDeath(null, CombatFaction.Environment, null));
            var drops = stage.GetComponentsInChildren<BonusPickup>();
            Assert.AreEqual(1, drops.Length);
            Assert.AreEqual("laser", drops[0].Id);
            player.GetComponent<Rigidbody>().position = drops[0].transform.position;
            Physics.SyncTransforms();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.IsEmpty(stage.GetComponentsInChildren<BonusPickup>());
            var bag = bonuses.Inventory;
            Assert.AreEqual(18, bag.Get(BonusKind.Laser));
        }

        [UnityTest]
        public IEnumerator PassingTheCarrierDoesNotReleaseItsReward()
        {
            player.GetComponent<Rigidbody>().position = drone.transform.position + 3f * Vector3.right;
            yield return new WaitForSeconds(.4f);
            Assert.IsTrue(drone == null);
            Assert.IsEmpty(stage.GetComponentsInChildren<BonusPickup>());
        }

        [UnityTest]
        public IEnumerator InstantBeamStopsAtCoverThenHitsOnlyOnce()
        {
            var weapon = bonuses.Inventory.Catalog.LaserWeapon;
            var target = GameObject.CreatePrimitive(PrimitiveType.Cube);
            target.transform.SetParent(stage.transform, false);
            target.transform.localPosition = new Vector3(6f, 20f, 0f);
            var health = target.AddComponent<Health>();
            health.Configure(AssetDatabase.LoadAssetAtPath<HealthDefinition>(Root + "Combat/SentryHealth.asset"));
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.SetParent(stage.transform, false);
            wall.transform.position = target.transform.position + 3f * Vector3.left;
            float initial = health.CurrentHealth;
            var request = new ProjectileSpawnRequest(target.transform.position + 6f * Vector3.left, Vector3.right,
                player.gameObject, CombatFaction.Player, weapon);
            Physics.SyncTransforms();
            Fire(request);
            Assert.AreEqual(initial, health.CurrentHealth);
            wall.SetActive(false);
            Physics.SyncTransforms();
            Fire(request);
            Assert.AreEqual(initial - weapon.Damage, health.CurrentHealth);
            yield return new WaitForSeconds(.3f);
            Assert.AreEqual(initial - weapon.Damage, health.CurrentHealth);
        }

        private void Fire(ProjectileSpawnRequest request)
        {
            var shot = new GameObject("Tracer");
            shot.transform.SetParent(stage.transform, false);
            shot.AddComponent<ProjectileInstance>().Launch(request);
        }
    }
}
#endif

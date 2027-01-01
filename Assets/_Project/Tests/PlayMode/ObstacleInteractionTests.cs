#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using SphereCorridor.Combat;
using SphereCorridor.Corridor.Grid;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace SphereCorridor.Tests.PlayMode
{
    public sealed class ObstacleInteractionTests
    {
        private const string Root = "Assets/_Project/Definitions/";
        private GameObject range;
        private GameObject actor;
        private float timeScale;

        [SetUp]
        public void BuildRange()
        {
            timeScale = Time.timeScale;
            Time.timeScale = 1f;
            range = new GameObject("Isolated obstacle range");
            range.transform.position = Vector3.up * 800f;
            var grid = AssetDatabase.LoadAssetAtPath<SegmentBlueprintDefinition>(Root + "Segments/ObstacleRangeGrid.asset");
            Assert.That(range.AddComponent<GridSegmentAssembler>().ConfigureAndBuild(grid), Is.True);
            Physics.SyncTransforms();
        }

        [UnityTearDown]
        public IEnumerator RemoveRange()
        {
            Time.timeScale = timeScale;
            Object.Destroy(actor);
            Object.Destroy(range);
            yield return null;
        }

        [UnityTest]
        public IEnumerator CompoundImpactCostsOnePointOnly()
        {
            var crate = range.GetComponentInChildren<BreakOnImpact>();
            actor = new GameObject("Player probe");
            actor.transform.position = crate.transform.position - Vector3.right * 1.5f;
            var health = actor.AddComponent<Health>();
            health.Configure(AssetDatabase.LoadAssetAtPath<HealthDefinition>(Root + "Combat/PlayerHealth.asset"));
            var body = actor.AddComponent<Rigidbody>();
            body.useGravity = false;
            foreach (int side in new[] { -1, 1 })
            {
                var child = new GameObject("Contact");
                child.transform.SetParent(actor.transform, false);
                child.transform.localPosition = Vector3.forward * (side * 0.25f);
                child.AddComponent<SphereCollider>().radius = 0.25f;
            }
            Physics.SyncTransforms();
            body.linearVelocity = Vector3.right * 4f;
            yield return new WaitForSeconds(0.45f);
            Assert.That(crate == null, Is.True);
            Assert.That(health.CurrentHealth, Is.EqualTo(health.MaximumHealth - 1f));
        }

        [UnityTest]
        public IEnumerator PlasmaBreaksCaseAndRailButLeavesBlockIntact()
        {
            var weapon = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(Root + "Combat/PlayerPlasmaWeapon.asset");
            foreach (string id in new[] { "plasma_immune_block", "freight_case", "breakaway_rail" })
            {
                var target = range.GetComponentsInChildren<Health>().Single(h => h.name.EndsWith(id));
                float initial = target.CurrentHealth;
                int count = id == "freight_case" ? 2 : 3;
                for (int i = 0; i < count; i++)
                {
                    Assert.That(target != null, Is.True);
                    var shot = new GameObject("Plasma probe");
                    shot.transform.SetParent(range.transform);
                    var start = target.transform.position - Vector3.right * 2f;
                    start.y = range.transform.position.y + 0.6f;
                    shot.AddComponent<ProjectileInstance>().Launch(new ProjectileSpawnRequest(
                        start, Vector3.right, null, CombatFaction.Player, weapon));
                    yield return new WaitForSeconds(0.2f);
                    Assert.That(shot == null, Is.True);
                }
                if (id == "plasma_immune_block")
                {
                    Assert.That(target.CurrentHealth, Is.EqualTo(initial));
                }
                else
                {
                    Assert.That(target == null, Is.True);
                }
            }
        }

        [UnityTest]
        public IEnumerator OccupiedGateWaitsUntilThePassageIsFree()
        {
            var gate = range.GetComponentInChildren<RetractingGate>().GetComponent<Rigidbody>();
            Vector3 start = gate.position;
            yield return new WaitForSeconds(3f);
            Assert.That(gate.position.y, Is.LessThan(start.y - 2.45f));
            actor = new GameObject("Waiting player");
            actor.transform.position = start;
            actor.AddComponent<SphereCollider>().radius = 0.6f;
            actor.AddComponent<Rigidbody>().isKinematic = true;
            Physics.SyncTransforms();
            yield return new WaitForSeconds(4.5f);
            Assert.That(gate.position.y, Is.LessThan(start.y - 2.45f));
            actor.SetActive(false);
            yield return new WaitForSeconds(0.8f);
            Assert.That(gate.position.y, Is.LessThan(start.y - 2.45f));
            yield return new WaitForSeconds(1.3f);
            Assert.That(gate.position.y, Is.EqualTo(start.y).Within(0.01f));
        }
    }
}
#endif

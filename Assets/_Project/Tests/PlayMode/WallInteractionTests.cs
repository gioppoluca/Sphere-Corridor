#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using SphereCorridor.Combat;
using SphereCorridor.Corridor;
using SphereCorridor.Corridor.Grid;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace SphereCorridor.Tests.PlayMode
{
    public sealed class WallInteractionTests
    {
        private const string Root = "Assets/_Project/Definitions/";
        private static readonly Vector3 Offset = Vector3.up * 800f;
        private GameObject range;
        private WeaponDefinition weapon;
        private GridSegmentAssembler assembler;
        private float oldScale;

        [SetUp]
        public void BuildRange()
        {
            oldScale = Time.timeScale;
            Time.timeScale = 1f;
            range = new GameObject("Isolated wall range");
            range.transform.position = Offset;
            assembler = range.AddComponent<GridSegmentAssembler>();
            Assert.That(assembler.ConfigureAndBuild(AssetDatabase.LoadAssetAtPath<SegmentBlueprintDefinition>(
                Root + "Segments/WallRangeGrid.asset")), Is.True);
            weapon = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(Root + "Combat/PlayerPlasmaWeapon.asset");
            Physics.SyncTransforms();
        }

        [UnityTearDown]
        public IEnumerator RemoveRange()
        {
            Time.timeScale = oldScale;
            Object.Destroy(range);
            yield return null;
        }

        private IEnumerator Shoot(Vector3 origin, Vector3 direction)
        {
            var shot = new GameObject("Probe");
            shot.transform.SetParent(range.transform);
            shot.AddComponent<ProjectileInstance>().Launch(new ProjectileSpawnRequest(
                Offset + origin, direction, null, CombatFaction.Player, weapon));
            float deadline = Time.realtimeSinceStartup + 4f;
            while (shot != null && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.That(shot == null, Is.True, "Probe did not complete");
        }

        private Health Target(Vector3 point)
        {
            var target = GameObject.CreatePrimitive(PrimitiveType.Cube);
            target.transform.SetParent(range.transform, false);
            target.transform.localPosition = point;
            var health = target.AddComponent<Health>();
            health.Configure(AssetDatabase.LoadAssetAtPath<HealthDefinition>(Root + "Combat/WallPanelHealth.asset"));
            Physics.SyncTransforms();
            return health;
        }

        [UnityTest]
        public IEnumerator OutsideShotsCrossBothWindowsButStopOnPostAndSolidWall()
        {
            foreach (int side in new[] { -1, 1 })
            {
                float x = side < 0 ? -9f : -1f;
                foreach (float at in new[] { x, x + 1f, -15f })
                {
                    Health receiver = Target(new Vector3(at, 0.6f, side * 4f));
                    yield return Shoot(new Vector3(at, 0.6f, side * 8f), Vector3.back * side);
                    Assert.That(receiver.CurrentHealth, Is.EqualTo(receiver.MaximumHealth -
                        (at == x ? weapon.Damage : 0f)).Within(0.001f));
                    receiver.gameObject.SetActive(false);
                }
                Health outside = Target(new Vector3(x, 0.6f, side * 8f));
                yield return Shoot(new Vector3(x, 0.6f, side * 6f), Vector3.forward * side);
                Assert.That(outside.CurrentHealth, Is.EqualTo(outside.MaximumHealth));
            }
        }

        [UnityTest]
        public IEnumerator PlasmaAndLaserRespectDirectionOnBothSidesAndAtObliqueAngles()
        {
            foreach (var gun in new[] { weapon, AssetDatabase.LoadAssetAtPath<WeaponDefinition>(Root + "Combat/PlayerLaser.asset") })
            foreach (int side in new[] { -1, 1 })
            {
                weapon = gun;
                float x = side < 0 ? -9f : -1f;
                var outside = Target(new Vector3(x + .4f, .6f, side * 8f));
                yield return Shoot(new Vector3(x - .4f, .6f, side * 4f), new Vector3(.2f, 0, side));
                Assert.AreEqual(outside.MaximumHealth, outside.CurrentHealth);
                outside.gameObject.SetActive(false);
                var inside = Target(new Vector3(x + .4f, .6f, side * 4f));
                yield return Shoot(new Vector3(x - .4f, .6f, side * 8f), new Vector3(.2f, 0, -side));
                Assert.Less(inside.CurrentHealth, inside.MaximumHealth);
                inside.gameObject.SetActive(false);
            }
        }

        [UnityTest]
        public IEnumerator BreachAllowsBothShotDirectionsAndOnlyBodyExitKills()
        {
            var run = AssetDatabase.LoadAssetAtPath<CorridorRunDefinition>(Root + "Generation/StandardRun.asset");
            foreach (int side in new[] { -1, 1 })
            {
                var grid = run.GeneratePlayable(12, 1, side < 0 ? 2 : 26).Ordinary(1).CreateBlueprint();
                Assert.IsTrue(assembler.ConfigureAndBuild(grid));
                var opening = assembler.Openings.Single(o => o.IsBreach);
                Assert.AreEqual(side, opening.Side);
                Assert.AreEqual(2f, opening.HalfWidth);
                float x = opening.transform.position.x;
                foreach (var gun in new[] { AssetDatabase.LoadAssetAtPath<WeaponDefinition>(Root + "Combat/PlayerPlasmaWeapon.asset"),
                    AssetDatabase.LoadAssetAtPath<WeaponDefinition>(Root + "Combat/PlayerLaser.asset") })
                foreach (int sign in new[] { -1, 1 })
                {
                    weapon = gun;
                    var target = Target(new Vector3(x, .6f, side * (6f + sign * 2f)));
                    yield return Shoot(new Vector3(x, .6f, side * (6f - sign * 2f)), Vector3.forward * (side * sign));
                    Assert.Less(target.CurrentHealth, target.MaximumHealth);
                    target.gameObject.SetActive(false);
                }
                var car = new GameObject("Test sphere");
                car.transform.SetParent(range.transform, false);
                car.transform.localPosition = new Vector3(x, .6f, side * 5.7f);
                car.AddComponent<SphereCollider>().radius = .6f;
                var ring = new GameObject("Ring");
                ring.transform.SetParent(car.transform, false);
                ring.transform.localPosition = Vector3.forward * side * .7f;
                ring.AddComponent<BoxCollider>().size = Vector3.one * .12f;
                var body = car.AddComponent<Rigidbody>();
                body.isKinematic = true;
                var health = car.AddComponent<Health>();
                health.Configure(AssetDatabase.LoadAssetAtPath<HealthDefinition>(Root + "Combat/PlayerHealth.asset"));
                int deaths = 0;
                health.Died += _ => deaths++;
                assembler.BindEncounter(health, null);
                yield return new WaitForFixedUpdate();
                Assert.IsFalse(health.IsDead);
                body.position += Vector3.forward * side * 2f;
                yield return new WaitForFixedUpdate();
                yield return new WaitForFixedUpdate();
                Assert.AreEqual(1, deaths);
                car.SetActive(false);
                Object.Destroy(grid);
            }
        }

        [UnityTest]
        public IEnumerator FrontFireOpensOnlyOnePanelAndRebuildResetsIt()
        {
            Transform walls = range.transform.Find("Geometry/Boundary Strips");
            var panels = walls.GetComponentsInChildren<Health>()
                .Where(h => h.transform.Find("Forward Latch") != null).OrderBy(h => h.transform.position.x).ToArray();
            Health receiver = Target(new Vector3(5f, 0.6f, -4f));
            yield return Shoot(new Vector3(5f, 0.6f, -8f), Vector3.forward);
            Assert.That(receiver.CurrentHealth, Is.EqualTo(receiver.MaximumHealth));
            Assert.That(panels[0].CurrentHealth, Is.EqualTo(panels[0].MaximumHealth - weapon.Damage));
            int remaining = Mathf.CeilToInt(panels[0].CurrentHealth / weapon.Damage);
            for (int i = 0; i < remaining; i++)
            {
                yield return Shoot(new Vector3(3f, 0.6f, -5.2f), Vector3.right);
            }
            Assert.That(panels[0].gameObject.activeSelf, Is.False);
            Assert.That(panels[1].CurrentHealth, Is.EqualTo(panels[1].MaximumHealth));
            Physics.SyncTransforms();
            yield return Shoot(new Vector3(5f, 0.6f, -8f), Vector3.forward);
            Assert.That(receiver.CurrentHealth, Is.LessThan(receiver.MaximumHealth));
            Assert.That(assembler.Build(), Is.True);
            Assert.That(range.transform.Find("Geometry/Boundary Strips").GetComponentsInChildren<Health>()
                .Count(h => h.CurrentHealth == h.MaximumHealth), Is.EqualTo(4));
        }

        [UnityTest]
        public IEnumerator DiagonalShotHitsFlushInsertWithoutBlockingParallelTravel()
        {
            var panels = range.transform.Find("Geometry/Boundary Strips").GetComponentsInChildren<Health>();
            var flush = panels.Single(h => Mathf.Abs(h.transform.position.x + 3f) < 0.01f);
            Assert.That(flush.transform.Find("Forward Latch"), Is.Null);
            Health receiver = Target(new Vector3(-1f, 0.6f, -5.2f));
            yield return Shoot(new Vector3(-5f, 0.6f, -5.2f), Vector3.right);
            Assert.That(receiver.CurrentHealth, Is.LessThan(receiver.MaximumHealth));
            Assert.That(flush.CurrentHealth, Is.EqualTo(flush.MaximumHealth));
            // Aim diagonally at the panel, without adding a player input or changing the gun.
            yield return Shoot(new Vector3(-5f, 0.6f, -4.1f), new Vector3(1f, 0f, -1f).normalized);
            Assert.That(flush.CurrentHealth, Is.EqualTo(flush.MaximumHealth - weapon.Damage));
            Assert.That(panels.Count(h => h.CurrentHealth < h.MaximumHealth), Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator WindowRetainsCompoundBodyAboveTheRail()
        {
            var actor = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            actor.transform.SetParent(range.transform, false);
            actor.transform.localPosition = new Vector3(-9f, 2.4f, -4f);
            var ring = new GameObject("Outer arc");
            ring.transform.SetParent(actor.transform, false);
            ring.transform.localPosition = Vector3.back * 0.7f;
            ring.AddComponent<BoxCollider>().size = Vector3.one * 0.2f;
            var body = actor.AddComponent<Rigidbody>();
            body.constraints = RigidbodyConstraints.FreezeRotation;
            body.useGravity = false;
            for (int i = 0; i < 30; i++)
            {
                body.linearVelocity = Vector3.back * 6f;
                yield return new WaitForFixedUpdate();
            }
            Assert.That(body.position.z, Is.InRange(-5.26f, -5.1f));
        }
    }
}
#endif

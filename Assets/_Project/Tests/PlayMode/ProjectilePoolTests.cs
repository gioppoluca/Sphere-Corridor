using System.Collections;
using System.Linq;
using NUnit.Framework;
using SphereCorridor.Combat;
using SphereCorridor.Corridor.Grid;
using UnityEngine;
using UnityEngine.TestTools;

namespace SphereCorridor.Tests.PlayMode
{
    /// <summary>Exercise the factory contract without input, a camera or a running level.</summary>
    public sealed class ProjectilePoolTests
    {
        private static readonly Vector3 Origin = new Vector3(0f, 900f, 0f);
        private GameObject fixture;
        private ProjectileInstance template;
        private WeaponDefinition weapon;
        private WeaponTable table;
        private DamageTypeDefinition damage;
        private StraightProjectileTrajectoryDefinition trajectory;
        private float originalScale;

        [SetUp]
        public void SetUp()
        {
            originalScale = Time.timeScale;
            Time.timeScale = 1f;
            fixture = new GameObject("Projectile pool test");
            var source = new GameObject("Projectile template");
            source.transform.SetParent(fixture.transform);
            source.SetActive(false);
            template = source.AddComponent<ProjectileInstance>();
            damage = ScriptableObject.CreateInstance<DamageTypeDefinition>();
            trajectory = ScriptableObject.CreateInstance<StraightProjectileTrajectoryDefinition>();
            weapon = ScriptableObject.CreateInstance<WeaponDefinition>();
            table = ScriptableObject.CreateInstance<WeaponTable>();
            table.Initialize(new WeaponRow(damage, template, trajectory));
            weapon.Bind(table, "player_plasma_pulse");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = originalScale;
            Object.Destroy(fixture);
            Object.Destroy(weapon);
            Object.Destroy(table);
            Object.Destroy(damage);
            Object.Destroy(trajectory);
            yield return null;
        }

        private ProjectilePoolFactory CreatePool(int initial = 12, int retained = 32)
        {
            var owner = new GameObject("Projectile Pool");
            owner.SetActive(false);
            owner.transform.SetParent(fixture.transform);
            var factory = owner.AddComponent<ProjectilePoolFactory>();
            factory.Configure(template, owner.transform, initial, retained);
            owner.SetActive(true);
            return factory;
        }

        private void Fire(IProjectileFactory factory, Vector3 position, Vector3 direction)
        {
            var request = new ProjectileSpawnRequest(position, direction, fixture, CombatFaction.Player, weapon);
            Assert.That(factory.TrySpawn(request), Is.True);
        }

        [Test]
        public void ContactAtMuzzleDamagesOnceIgnoresOwnRingAndReusesShot()
        {
            var pool = CreatePool(1, 1);
            var own = new GameObject("Front Arc");
            own.transform.SetParent(fixture.transform);
            own.transform.position = Origin;
            own.AddComponent<BoxCollider>().size = Vector3.one * 0.1f;
            var target = new GameObject("Thin target");
            var policy = ScriptableObject.CreateInstance<HealthDefinition>();
            try
            {
                policy.Configure(1000f, CombatFaction.Enemy, false, null, null);
                var receiver = target.AddComponent<Health>();
                receiver.Configure(policy);
                target.transform.position = Origin + Vector3.right * 0.025f;
                target.AddComponent<BoxCollider>().size = new Vector3(0.04f, 1f, 1f);
                Physics.SyncTransforms();
                Fire(pool, Origin, Vector3.right);
                Assert.That(receiver.CurrentHealth, Is.EqualTo(1000f - weapon.Damage).Within(0.001f));
                Assert.That(pool.CountActive, Is.Zero);
                Assert.That(pool.CountInactive, Is.EqualTo(1));

                target.SetActive(false);
                Physics.SyncTransforms();
                Fire(pool, Origin, Vector3.right);
                Assert.That(pool.CountActive, Is.EqualTo(1));
                Assert.That(pool.CreatedAfterPrewarm, Is.Zero);
                Assert.That(pool.GetComponentInChildren<ProjectileInstance>().transform.position, Is.EqualTo(Origin));
            }
            finally
            {
                Object.Destroy(target);
                Object.Destroy(policy);
            }
        }

        [Test]
        public void FirstTwelveShotsUseTwelveDistinctPrewarmedObjects()
        {
            var pool = CreatePool();
            Assert.That(pool.Prewarmed, Is.EqualTo(12));
            Assert.That(pool.CountActive, Is.Zero);
            Assert.That(pool.PeakActive, Is.Zero);
            var reserve = pool.GetComponentsInChildren<ProjectileInstance>(true);
            Assert.That(reserve.Length, Is.EqualTo(12));
            Assert.That(reserve.All(shot => !shot.gameObject.activeSelf), Is.True);
            for (int i = 0; i < reserve.Length; i++)
            {
                Fire(pool, Origin, Vector3.forward);
            }

            Assert.That(pool.GetComponentsInChildren<ProjectileInstance>(), Is.EquivalentTo(reserve));
            Assert.That(pool.CountInactive, Is.Zero);
            Assert.That(pool.CreatedAfterPrewarm, Is.Zero);
        }

        [UnityTest]
        public IEnumerator BurstCanExceedTheRetentionLimit()
        {
            var pool = CreatePool();
            for (int i = 0; i < 40; i++)
            {
                Fire(pool, Origin, Vector3.right);
            }

            var active = pool.GetComponentsInChildren<ProjectileInstance>();
            Assert.That(active.Length, Is.EqualTo(40));
            Assert.That(pool.CountActive, Is.EqualTo(40));
            Assert.That(pool.PeakActive, Is.EqualTo(40));
            Assert.That(pool.CreatedAfterPrewarm, Is.EqualTo(28));
            foreach (var shot in active)
            {
                pool.Release(shot);
            }

            yield return null; // Unity completes destruction at the end of the frame.
            Assert.That(pool.GetComponentsInChildren<ProjectileInstance>(true).Length, Is.EqualTo(32));
            Assert.That(pool.GetComponentsInChildren<ProjectileInstance>(), Is.Empty);
            Assert.That(pool.CountAll, Is.EqualTo(32));
            Assert.That(pool.CountActive, Is.Zero);
            Assert.That(pool.CountInactive, Is.EqualTo(32));
            Assert.That(pool.PeakActive, Is.EqualTo(40));
            Assert.That(pool.CreatedAfterPrewarm, Is.EqualTo(28));
        }

        [Test]
        public void ColdPoolGrowsOnlyOnceAcrossRepeatedShots()
        {
            var pool = CreatePool(0, 1);
            Assert.That(pool.CountAll, Is.Zero);
            for (int i = 0; i < 100; i++)
            {
                Fire(pool, Origin, Vector3.right);
                pool.Release(pool.GetComponentInChildren<ProjectileInstance>());
            }

            Assert.That(pool.CreatedAfterPrewarm, Is.EqualTo(1));
            Assert.That(pool.CountInactive, Is.EqualTo(1));
            Assert.That(pool.PeakActive, Is.EqualTo(1));
        }

        [Test]
        public void ForeignAndDuplicateReturnsCannotChangeCounts()
        {
            var owner = CreatePool(1, 1);
            var other = CreatePool(0, 1);
            Fire(owner, Origin, Vector3.forward);
            var shot = owner.GetComponentInChildren<ProjectileInstance>();
            var warning = new System.Text.RegularExpressions.Regex("duplicate or foreign projectile return");
            LogAssert.Expect(LogType.Warning, warning);
            other.Release(shot);
            Assert.That(other.CountAll, Is.Zero);
            Assert.That(owner.CountActive, Is.EqualTo(1));
            Assert.That(shot.gameObject.activeSelf, Is.True);
            owner.Release(shot);
            LogAssert.Expect(LogType.Warning, warning);
            owner.Release(shot);
            Assert.That(owner.CountAll, Is.EqualTo(1));
            Assert.That(owner.CountInactive, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator ImpactAndExpiryReturnTheSameShotForANewDirection()
        {
            var pool = CreatePool(1, 1);
            var wall = new GameObject("Impact target");
            wall.transform.position = Origin + Vector3.forward * 2f;
            wall.AddComponent<BoxCollider>();
            Physics.SyncTransforms();
            var shot = pool.GetComponentInChildren<ProjectileInstance>(true);
            try
            {
                Fire(pool, Origin, Vector3.forward);
                float start = Time.fixedTime;
                yield return WaitForReturn(shot);
                Assert.That(Time.fixedTime - start, Is.LessThan(weapon.ProjectileLifetime));

                Assert.That(pool.CountInactive, Is.EqualTo(1));
                Assert.That(shot.transform.localPosition, Is.EqualTo(Vector3.zero));
                Vector3 nextOrigin = Origin + Vector3.right * 5f;
                Fire(pool, nextOrigin, Vector3.right);
                Assert.That(shot.gameObject.activeSelf, Is.True);
                Assert.That(shot.transform.position, Is.EqualTo(nextOrigin));
                Assert.That(Vector3.Dot(shot.transform.forward, Vector3.right), Is.GreaterThan(0.999f));
                start = Time.fixedTime;
                yield return WaitForReturn(shot);
                Assert.That(Time.fixedTime - start, Is.GreaterThanOrEqualTo(weapon.ProjectileLifetime - Time.fixedDeltaTime));
                Assert.That(pool.GetComponentsInChildren<ProjectileInstance>(true).Single(), Is.SameAs(shot));
            }
            finally
            {
                Object.Destroy(wall);
            }
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator PowerControlsTheTraceAndRecyclingRestoresOrdinaryFire()
        {
            var arsenal = UnityEditor.AssetDatabase.LoadAssetAtPath<RingArsenal>(
                "Assets/_Project/Definitions/Combat/RingArsenal.asset");
            var gun = arsenal.Gun(RingWeapon.Plasma);
            Assert.IsTrue(arsenal.Pulses.TryResolve(PulseKind.Sonic, 3, 0, out var sonic));
            Assert.IsTrue(arsenal.Pulses.TryResolve(PulseKind.Bolt, 2, 0, out var bolt));
            var holder = new GameObject("Pulse rack");
            holder.SetActive(false);
            holder.transform.SetParent(fixture.transform);
            var rack = holder.AddComponent<ProjectilePoolFactory>();
            rack.Configure(gun.ProjectilePrefab, holder.transform, 1, 1);
            holder.SetActive(true);
            var request = new ProjectileSpawnRequest(Origin, Vector3.right, holder, CombatFaction.Player,
                gun, pulse: sonic);
            Assert.AreEqual(48f, request.Speed * request.Lifetime, .001f);
            Assert.AreEqual(gun.Damage, request.Payload.Amount);
            Assert.IsFalse(new ProjectileSpawnRequest(Origin, Vector3.right, holder, CombatFaction.Player,
                arsenal.Gun(RingWeapon.Laser), pulse: sonic).Pulse.Active);
            Assert.IsTrue(rack.TrySpawn(request));
            var first = rack.GetComponentInChildren<ProjectileInstance>();
            for (int i = 0; i < 5; i++) yield return new WaitForFixedUpdate();
            Assert.AreEqual(3, first.GetComponentsInChildren<LineRenderer>().Count(l => l.loop && l.enabled));
            rack.Release(first);
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.SetParent(fixture.transform);
            wall.transform.position = Origin + Vector3.right * 5f;
            wall.transform.localScale = new Vector3(.04f, 2f, 2f);
            Physics.SyncTransforms();
            Assert.IsTrue(rack.TrySpawn(new ProjectileSpawnRequest(Origin, Vector3.right, holder,
                CombatFaction.Player, gun, pulse: bolt)));
            Assert.AreSame(first, rack.GetComponentInChildren<ProjectileInstance>());
            Assert.IsFalse(first.GetComponentsInChildren<LineRenderer>().Any(l => l.loop && l.enabled));
            for (int i = 0; i < 15 && rack.CountActive > 0; ++i) yield return new WaitForFixedUpdate();
            Assert.AreEqual(0, rack.CountActive);
            Assert.IsNotNull(rack.GetComponentInChildren<ParticleSystem>());
            Assert.IsTrue(rack.TrySpawn(new ProjectileSpawnRequest(Origin, Vector3.forward, holder,
                CombatFaction.Player, gun)));
            Assert.IsFalse(first.transform.Find("Pulse trace").gameObject.activeSelf);
            Assert.IsTrue(first.GetComponentInChildren<MeshRenderer>().enabled);
        }

        [UnityTest]
        public IEnumerator ReflectedLaserWarnsAndCannotBounceTwiceOrContaminateTheNextShot()
        {
            var gun = UnityEditor.AssetDatabase.LoadAssetAtPath<WeaponDefinition>(
                "Assets/_Project/Definitions/Combat/PlayerLaser.asset");
            var holder = new GameObject("Laser rack");
            holder.SetActive(false);
            holder.transform.SetParent(fixture.transform);
            var rack = holder.AddComponent<ProjectilePoolFactory>();
            rack.Configure(gun.ProjectilePrefab, holder.transform, 1, 2);
            holder.SetActive(true);
            foreach (int side in new[] { -1, 1 })
            {
                var mirror = GameObject.CreatePrimitive(PrimitiveType.Cube);
                mirror.transform.SetParent(fixture.transform);
                mirror.transform.position = Origin + Vector3.right * (3 * side);
                mirror.AddComponent<ReturnSurface>().Configure(gun.BeamMaterial,
                    new ReturnSettings { warning = .85f, speed = 11, range = 26 });
            }
            Physics.SyncTransforms();
            Assert.IsTrue(rack.TrySpawn(new ProjectileSpawnRequest(Origin, Vector3.right,
                holder, CombatFaction.Player, gun)));
            var bolt = rack.GetComponentInChildren<ProjectileInstance>();
            Assert.IsTrue(bolt.Returning);
            Assert.Less(bolt.Heading.x, 0f);
            var initial = bolt.transform.position;
            for (int i = 0; i < 12; ++i) yield return new WaitForFixedUpdate();
            Assert.AreEqual(initial, bolt.transform.position);
            for (int i = 0; i < 100 && rack.CountActive > 0; ++i) yield return new WaitForFixedUpdate();
            Assert.AreEqual(0, rack.CountActive);
            Assert.IsTrue(rack.TrySpawn(new ProjectileSpawnRequest(Origin, Vector3.forward,
                holder, CombatFaction.Player, gun)));
            Assert.AreSame(bolt, rack.GetComponentInChildren<ProjectileInstance>());
            Assert.IsFalse(bolt.Returning);
        }

        [UnityTest]
        public IEnumerator ForwardFireInterceptsASeekerAndRecycledBoltsHaveNoTrigger()
        {
            const string root = "Assets/_Project/Definitions/Combat/";
            var seeker = UnityEditor.AssetDatabase.LoadAssetAtPath<WeaponDefinition>(root + "BulwarkWeapon.asset");
            var pulse = UnityEditor.AssetDatabase.LoadAssetAtPath<WeaponDefinition>(root + "SentryWeapon.asset");
            var holder = new GameObject("Missile rack");
            holder.SetActive(false);
            holder.transform.SetParent(fixture.transform);
            var rack = holder.AddComponent<ProjectilePoolFactory>();
            rack.Configure(seeker.ProjectilePrefab, holder.transform, 1, 2);
            holder.SetActive(true);
            var target = new GameObject("Aim target");
            target.transform.SetParent(fixture.transform);
            target.transform.position = Origin + Vector3.forward;
            Assert.IsTrue(rack.TrySpawn(new ProjectileSpawnRequest(Origin + Vector3.right * 6f, Vector3.left,
                holder, CombatFaction.Enemy, seeker, target: target.transform)));
            var missile = rack.GetComponentInChildren<ProjectileInstance>();
            Assert.IsTrue(missile.Destructible);
            yield return new WaitForFixedUpdate();
            Assert.Greater(missile.Heading.z, 0f);
            target.transform.position = Origin;
            var plasma = CreatePool(1, 2);
            Fire(plasma, Origin, Vector3.right);
            for (int i = 0; i < 20 && rack.CountActive > 0; i++) yield return new WaitForFixedUpdate();
            Assert.AreEqual(0, rack.CountActive);
            Assert.AreEqual(0, plasma.CountActive);
            Assert.IsTrue(rack.TrySpawn(new ProjectileSpawnRequest(Origin, Vector3.right, holder, CombatFaction.Enemy, pulse)));
            Assert.AreSame(missile, rack.GetComponentInChildren<ProjectileInstance>());
            Assert.IsFalse(missile.Destructible);
        }

        [Test]
        public void RadialShotUsesTwelveDistinctHorizontalDirections()
        {
            for (int i = 0; i < 12; ++i)
            {
                Vector3 a = SphereCorridor.Enemies.SentryController.RayDirection(i, 12);
                Vector3 b = SphereCorridor.Enemies.SentryController.RayDirection((i + 1) % 12, 12);
                Assert.AreEqual(0f, a.y, .0001f);
                Assert.AreEqual(30f, Vector3.Angle(a, b), .01f);
            }
        }
#endif

        private static IEnumerator WaitForReturn(ProjectileInstance shot)
        {
            float timeout = Time.realtimeSinceStartup + 8f;
            while (shot.gameObject.activeSelf && Time.realtimeSinceStartup < timeout)
            {
                yield return null;
            }

            Assert.That(shot.gameObject.activeSelf, Is.False);
        }
    }
}

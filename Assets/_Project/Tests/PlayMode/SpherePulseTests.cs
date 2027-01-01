using System.Collections;
using System.Linq;
using NUnit.Framework;
using SphereCorridor.Combat;
using SphereCorridor.Foundation;
using SphereCorridor.Presentation;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SphereCorridor.Tests.PlayMode
{
    public sealed class SpherePulseTests
    {
        private Scene gameplay;
        private float originalScale;

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            Time.timeScale = originalScale;
            if (gameplay.IsValid() && gameplay.isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(gameplay);
            }
        }

        private IEnumerator LoadRing()
        {
            originalScale = Time.timeScale;
            Time.timeScale = 1f;
            yield return SceneManager.LoadSceneAsync(SceneIds.GameplayPath, LoadSceneMode.Additive);
            gameplay = SceneManager.GetSceneByPath(SceneIds.GameplayPath);
        }

        private PlayerWeaponController Player => gameplay.GetRootGameObjects().Single(o => o.name == "Level")
            .GetComponentInChildren<PlayerWeaponController>();

        [UnityTest]
        public IEnumerator FullKitFitsEightOutwardFacingSocketsAndCanBeRemoved()
        {
            yield return LoadRing();
            var player = Player;
            Assert.IsTrue(player.HasArsenal);
            Assert.IsFalse(player.Equip(0, RingWeapon.Empty));
            player.ApplyPreset(true);
            yield return null;
            int[] angles = { 0, 40, 90, 140, 180, 220, 270, 320 };
            for (int i = 0; i < angles.Length; ++i)
            {
                var socket = player.Socket(i);
                Assert.IsTrue(socket.gameObject.activeInHierarchy);
                Assert.IsNotNull(socket.GetComponentInChildren<MeshRenderer>());
                Assert.IsNull(socket.GetComponentInChildren<Collider>());
                Assert.That(Vector3.Dot(socket.forward, Quaternion.AngleAxis(-angles[i], Vector3.up)
                    * player.transform.right), Is.GreaterThan(.999f));
                Assert.AreNotEqual(RingWeapon.Empty, player.Equipped(i));
            }
            int fired = 0;
            player.Emitted += i => fired |= 1 << i;
            var trigger = typeof(PlayerWeaponController).GetMethod("FireRing",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.IsNotNull(trigger);
            trigger.Invoke(player, new object[] { true, true });
            Assert.AreEqual(255, fired);
            Assert.AreEqual(7, player.AuxiliaryShots);
            player.ApplyPreset(false);
            yield return null;
            Assert.AreEqual(RingWeapon.Plasma, player.Equipped(0));
            for (int i = 1; i < angles.Length; ++i) Assert.AreEqual(RingWeapon.Empty, player.Equipped(i));
        }

        [UnityTest]
        public IEnumerator WaveCatchesAnOffsetBlockAtSpawnAndInFlightWhilePlasmaMisses()
        {
            yield return LoadRing();
            var player = Player;
            var pool = (ProjectilePoolFactory)player.Factory;
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var origin = new Vector3(0, 900, 0);
            try
            {
                block.transform.localScale = Vector3.one * .12f;
                block.transform.position = origin + Vector3.forward * .63f;
                Physics.SyncTransforms();
                var wave = new ProjectileSpawnRequest(origin, Vector3.right, player.gameObject,
                    CombatFaction.Player, player.Arsenal.Gun(RingWeapon.Wave));
                var plasma = new ProjectileSpawnRequest(origin, Vector3.right, player.gameObject,
                    CombatFaction.Player, player.Arsenal.Gun(RingWeapon.Plasma));
                int before = pool.CountActive;
                Assert.IsTrue(pool.TrySpawn(wave));
                Assert.AreEqual(before, pool.CountActive);
                block.transform.position += Vector3.right * .65f;
                Physics.SyncTransforms();
                Assert.IsTrue(pool.TrySpawn(wave));
                Assert.IsTrue(pool.TrySpawn(plasma));
                Assert.AreEqual(before + 2, pool.CountActive);
                for (int i = 0; i < 5; ++i) yield return new WaitForFixedUpdate();
                Assert.AreEqual(before + 1, pool.CountActive);
            }
            finally { Object.Destroy(block); }
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator MissileLocksVisibleEnemyAndIgnoresEnemyBehindWall()
        {
            yield return LoadRing();
            var player = Player;
            var pool = (ProjectilePoolFactory)player.Factory;
            Assert.IsTrue(player.Equip(0, RingWeapon.Missile));
            var target = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var barrier = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                var hp = UnityEditor.AssetDatabase.LoadAssetAtPath<HealthDefinition>(
                    "Assets/_Project/Definitions/Combat/SentryHealth.asset");
                target.AddComponent<Health>().Configure(hp);
                Vector3 start = player.Socket(0).position;
                target.transform.position = start + new Vector3(10, 0, 3);
                barrier.transform.position = start + new Vector3(5, 0, 1.5f);
                Physics.SyncTransforms();
                player.SendMessage("FireOneShot");
                var first = pool.GetComponentsInChildren<ProjectileInstance>().Single(p => p.Destructible);
                yield return new WaitForFixedUpdate();
                Assert.That(Mathf.Abs(first.Heading.z), Is.LessThan(.001f));
                barrier.SetActive(false);
                Physics.SyncTransforms();
                player.SendMessage("FireOneShot");
                var second = pool.GetComponentsInChildren<ProjectileInstance>().Single(p => p.Destructible && p != first);
                yield return new WaitForFixedUpdate();
                Assert.That(second.Heading.z, Is.GreaterThan(.001f));
            }
            finally { Object.Destroy(target); Object.Destroy(barrier); }
        }
#endif

        [UnityTest]
        public IEnumerator AcceptedShotLightsChannelThenRestoresIt()
        {
            originalScale = Time.timeScale;
            Time.timeScale = 1f;
            Assert.That(SceneManager.GetSceneByPath(SceneIds.GameplayPath).isLoaded, Is.False);
            yield return SceneManager.LoadSceneAsync(SceneIds.GameplayPath, LoadSceneMode.Additive);
            gameplay = SceneManager.GetSceneByPath(SceneIds.GameplayPath);
            var level = gameplay.GetRootGameObjects().Single(o => o.name == "Level");
            var weapon = level.GetComponentInChildren<PlayerWeaponController>();
            var view = weapon.GetComponent<PlayerSpherePresentation>();
            if (view == null)
            {
                Assert.Ignore("Install Modular Sphere and save Gameplay before testing the pulse.");
            }

            var channel = weapon.transform.Find("Equipment Ring/Pulse Channel").gameObject;
            Assert.That(channel.activeSelf, Is.False);
            int before = weapon.ShotsFired;
            // Exercise the real factory without relying on the user's bindings or an input device.
            weapon.SendMessage("FireOneShot", SendMessageOptions.RequireReceiver);
            Assert.That(weapon.ShotsFired, Is.EqualTo(before + 1));
            yield return null;
            Assert.That(channel.activeSelf, Is.EqualTo(view.PulseEnabled));
            yield return new WaitForSeconds(0.25f);
            Assert.That(channel.activeSelf, Is.False);
        }
    }
}

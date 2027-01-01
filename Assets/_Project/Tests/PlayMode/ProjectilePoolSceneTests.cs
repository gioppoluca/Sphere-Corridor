using System.Collections;
using System.Linq;
using NUnit.Framework;
using SphereCorridor.Combat;
using SphereCorridor.Foundation;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SphereCorridor.Tests.PlayMode
{
    public sealed class ProjectilePoolSceneTests
    {
        private Scene gameplay;

        [UnityTearDown]
        public IEnumerator UnloadGameplay()
        {
            if (gameplay.IsValid() && gameplay.isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(gameplay);
            }
        }

        [UnityTest]
        public IEnumerator ReloadDiscardsActiveAndInactiveShotsAndResetsCounters()
        {
            Assert.That(SceneManager.GetSceneByPath(SceneIds.GameplayPath).isLoaded, Is.False);
            for (int pass = 0; pass < 2; pass++)
            {
                yield return SceneManager.LoadSceneAsync(SceneIds.GameplayPath, LoadSceneMode.Additive);
                gameplay = SceneManager.GetSceneByPath(SceneIds.GameplayPath);
                var level = gameplay.GetRootGameObjects().Single(root => root.name == "Level");
                var factory = level.GetComponentInChildren<ProjectilePoolFactory>();
                var weapon = level.GetComponentInChildren<PlayerWeaponController>();
                Assert.That(weapon.Factory, Is.SameAs(factory));
                Assert.That(factory.Prewarmed, Is.EqualTo(12));
                Assert.That(factory.RetentionLimit, Is.EqualTo(32));
                Assert.That(factory.CountInactive, Is.EqualTo(12));
                Assert.That(factory.PeakActive, Is.Zero);
                Assert.That(factory.CreatedAfterPrewarm, Is.Zero);
                var request = new ProjectileSpawnRequest(Vector3.up * 900f, Vector3.forward,
                    weapon.gameObject, CombatFaction.Player, weapon.Definition);
                Assert.That(factory.TrySpawn(request), Is.True);
                Assert.That(factory.CountActive, Is.EqualTo(1));
                var shots = factory.GetComponentsInChildren<ProjectileInstance>(true);
                Assert.That(shots.Length, Is.EqualTo(12));
                yield return SceneManager.UnloadSceneAsync(gameplay);
                Assert.That(shots.All(shot => shot == null), Is.True);
            }
        }
    }
}

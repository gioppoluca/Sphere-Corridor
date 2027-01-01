using System.Collections;
using System.Linq;
using NUnit.Framework;
using SphereCorridor.Foundation;
using SphereCorridor.Movement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SphereCorridor.Tests.PlayMode
{
    public sealed class RingContactTests
    {
        private Scene gameplay;
        private GameObject wall;
        private float originalScale;

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            Time.timeScale = originalScale;
            if (wall != null)
            {
                Object.Destroy(wall);
            }

            if (gameplay.IsValid() && gameplay.isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(gameplay);
            }
        }

        [UnityTest]
        public IEnumerator FrontArcStopsPlayerBeforeTheShellReachesAWall()
        {
            originalScale = Time.timeScale;
            Time.timeScale = 1f;
            Assert.That(SceneManager.GetSceneByPath(SceneIds.GameplayPath).isLoaded, Is.False);
            yield return SceneManager.LoadSceneAsync(SceneIds.GameplayPath, LoadSceneMode.Additive);
            gameplay = SceneManager.GetSceneByPath(SceneIds.GameplayPath);
            var level = gameplay.GetRootGameObjects().Single(o => o.name == "Level");
            var motor = level.GetComponentInChildren<PlayerMovementMotor>();
            Transform ring = motor.transform.Find("Equipment Ring");
            if (ring == null)
            {
                Assert.Ignore("Install Modular Sphere and save Gameplay before testing the ring.");
            }

            var hull = ring.Find("Front Arc/Collision");
            Assert.That(hull, Is.Not.Null, "Run Install Modular Sphere again to update the ring.");
            var body = motor.GetComponent<Rigidbody>();
            Assert.That(hull.GetComponent<MeshCollider>().attachedRigidbody, Is.SameAs(body));
            motor.enabled = false;
            motor.GetComponent<PlayerRearBoundary>().enabled = false;
            body.interpolation = RigidbodyInterpolation.None;
            var start = new Vector3(body.position.x, 700f, 0f);
            body.position = start;
            wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = start + Vector3.right * 2f;
            wall.transform.localScale = new Vector3(1f, 3f, 3f);
            Physics.SyncTransforms();
            for (int step = 0; step < 20; step++)
            {
                body.linearVelocity = Vector3.right * 5f;
                yield return new WaitForFixedUpdate();
            }

            float distance = wall.transform.position.x - 0.5f - body.position.x;
            Assert.That(distance, Is.InRange(0.67f, 0.735f));
        }
    }
}

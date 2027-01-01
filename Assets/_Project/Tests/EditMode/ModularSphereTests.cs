using System.Linq;
using NUnit.Framework;
using SphereCorridor.Combat;
using SphereCorridor.Editor;
using SphereCorridor.Foundation;
using SphereCorridor.Movement;
using SphereCorridor.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SphereCorridor.Tests.EditMode
{
    public sealed class ModularSphereTests
    {
        private static SphereAppearance Profile(string name) =>
            AssetDatabase.LoadAssetAtPath<SphereAppearance>(
                "Assets/_Project/Definitions/Appearance/" + name + ".asset");

        [TestCase("Ceramic", 0, 0, false, false)]
        [TestCase("Hybrid", 4, 2, true, false)]
        [TestCase("Graphite", 14, 2, true, true)]
        public void ProfilesMatchStudio(string name, int black, int blue, bool sides, bool rear)
        {
            SphereAppearance profile = Profile(name);
            Assert.That(profile, Is.Not.Null);
            Assert.That(profile.IsValid, Is.True);
            string[] plates = Enumerable.Range(0, 16).Select(i => profile.PlateMaterial(i).name).ToArray();
            Assert.That(plates.Count(x => x == "GraphiteCircuit"), Is.EqualTo(black));
            Assert.That(plates.Count(x => x == "SignalBlue"), Is.EqualTo(blue));
            Assert.That(plates.Count(x => x == "CeramicIvory"), Is.EqualTo(16 - blue - black));
            Assert.That(plates.Take(8), Is.EqualTo(plates.Skip(8)));
            Assert.That(profile.Includes(RingSections.Port), Is.EqualTo(sides));
            Assert.That(profile.Includes(RingSections.Starboard), Is.EqualTo(sides));
            Assert.That(profile.Includes(RingSections.Rear), Is.EqualTo(rear));
            if (black > 0)
            {
                foreach (Material material in new[] { profile.Trim, profile.PlateMaterial(1) })
                {
                    Assert.That(material.shader.name, Is.EqualTo("Universal Render Pipeline/Lit"));
                    foreach (string map in new[] { "_BaseMap", "_BumpMap", "_MetallicGlossMap" })
                    {
                        Assert.That(material.GetTexture(map), Is.Not.Null, material.name + " " + map);
                    }
                }
            }
        }

        [Test]
        public void InstallationBindsEmitterAndEnablesOnlyInstalledHulls()
        {
            var scene = EditorSceneManager.OpenPreviewScene(SceneIds.GameplayPath);
            GameObject player = null;
            try
            {
                var level = scene.GetRootGameObjects().Single(o => o.name == "Level");
                player = Object.Instantiate(level.transform.Find("Actors/Player Sphere").gameObject, level.transform, false);
                Transform root = player.transform;
                Transform muzzle = root.GetComponentsInChildren<Transform>(true).Single(x => x.name == "Plasma Muzzle");
                var collider = player.GetComponent<SphereCollider>();
                var view = ModularSphereSetup.Install(player);
                Assert.That(ModularSphereSetup.Install(player), Is.SameAs(view));
                Assert.That(player.GetComponentsInChildren<Collider>(true).Length, Is.EqualTo(5));
                Assert.That(player.GetComponentsInChildren<Rigidbody>(true).Length, Is.EqualTo(1));
                var hulls = player.GetComponentsInChildren<MeshCollider>(true);
                Assert.That(hulls.Length, Is.EqualTo(4));
                Assert.That(hulls.All(h => h.convex && h.enabled && !h.isTrigger && h.sharedMesh != null &&
                    h.sharedMaterial == collider.sharedMaterial), Is.True);
                Assert.That(collider.radius, Is.EqualTo(0.6f).Within(0.001f));
                Transform ring = root.Find("Equipment Ring");
                Transform armor = root.Find("Visual Shell/Rolling Armor");
                Assert.That(ring.GetComponentsInChildren<Transform>(true).Count(t => t.name.EndsWith(" Mount")),
                    Is.EqualTo(8));
                using (var motor = new SerializedObject(player.GetComponent<PlayerMovementMotor>()))
                using (var weapon = new SerializedObject(player.GetComponent<PlayerWeaponController>()))
                {
                    Assert.That(motor.FindProperty("visualShell").objectReferenceValue, Is.EqualTo(armor));
                    Assert.That(weapon.FindProperty("muzzle").objectReferenceValue, Is.EqualTo(muzzle));
                }

                Assert.That(view.ApplyAppearance(Profile("Graphite")), Is.True);
                Assert.That(ring.GetComponentsInChildren<MeshCollider>().Length, Is.EqualTo(4));
                Assert.That(ring.Find("Rear Arc").gameObject.activeSelf, Is.True);
                Assert.That(view.ApplyAppearance(Profile("Hybrid")), Is.True);
                Assert.That(ring.GetComponentsInChildren<MeshCollider>().Length, Is.EqualTo(3));
                Assert.That(ring.Find("Port Arc").gameObject.activeSelf, Is.True);
                Assert.That(view.ApplyAppearance(Profile("Ceramic")), Is.True);
                Assert.That(ring.Find("Rear Arc").gameObject.activeSelf, Is.False);
                Assert.That(ring.Find("Starboard Arc").gameObject.activeSelf, Is.False);
                Assert.That(ring.Find("Front Arc").gameObject.activeSelf, Is.True);
                Assert.That(armor.GetComponentsInChildren<MeshRenderer>(true)
                    .Count(r => r.name.StartsWith("Armor ") && r.sharedMaterial.name == "CeramicIvory"), Is.EqualTo(16));
                armor.Rotate(Vector3.forward, 137f);
                Assert.That(ring.GetComponentsInChildren<MeshCollider>().Length, Is.EqualTo(1));
                Assert.That(muzzle.parent, Is.EqualTo(ring.Find("Pulse Emitter")));
                Assert.That(Vector3.Distance(root.InverseTransformPoint(muzzle.position), Vector3.right * 0.691f),
                    Is.LessThan(0.002f));
                Assert.That(Vector3.Dot(root.right, muzzle.forward), Is.GreaterThan(0.999f));
                Assert.That(ring.parent, Is.EqualTo(root));
            }
            finally
            {
                if (player != null)
                {
                    Object.DestroyImmediate(player);
                }
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }
}

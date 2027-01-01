using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace SphereCorridor.Tests.EditMode
{
    /// <summary>Checks imported model prefabs without opening or editing a scene.</summary>
    public sealed class ArtImportTests
    {
        private const string Art = "Assets/_Project/Art/";
        private const float Tolerance = 0.002f;

        [TestCase("Player/PlayerSphere", "Energy Core", 1.20f, 1.20f, 1.068f, 0f)]
        [TestCase("Environment/FloorPanel", "Tread", 2f, 0.16f, 2f, -0.08f)]
        public void ImportedModelPreservesDimensionsAndSurfaces(
            string path, string landmark, float x, float y, float z, float centreY)
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "Models/" + path + ".fbx");
            Assert.That(model, Is.Not.Null, path);
            Assert.That(model.GetComponentsInChildren<Collider>(true), Is.Empty);
            Assert.That(model.GetComponentsInChildren<Animator>(true), Is.Empty);
            Assert.That(model.transform.Find(landmark), Is.Not.Null, landmark);
            Assert.That(Vector3.Distance(model.transform.localScale, Vector3.one), Is.LessThan(0.001f));
            Assert.That(Quaternion.Angle(model.transform.localRotation, Quaternion.identity), Is.LessThan(0.1f));
            MeshRenderer[] renderers = model.GetComponentsInChildren<MeshRenderer>(true);
            Assert.That(renderers, Is.Not.Empty);
            Bounds bounds = default;
            bool first = true;
            foreach (MeshRenderer renderer in renderers)
            {
                MeshFilter filter = renderer.GetComponent<MeshFilter>();
                Assert.That(filter, Is.Not.Null, renderer.name);
                Mesh mesh = filter.sharedMesh;
                Assert.That(mesh, Is.Not.Null, renderer.name);
                Assert.That(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0),
                    Is.True, renderer.name);
                Assert.That(renderer.sharedMaterials.Length, Is.EqualTo(mesh.subMeshCount), renderer.name);
                foreach (Material material in renderer.sharedMaterials)
                {
                    Assert.That(material, Is.Not.Null, renderer.name);
                    Assert.That(AssetDatabase.GetAssetPath(material),
                        Does.StartWith(Art + "Materials/Surfaces/"), renderer.name);
                    Assert.That(material.shader.name, Is.EqualTo("Universal Render Pipeline/Lit"), material.name);
                }

                // Mesh bounds are available on non-readable imports, even outside a loaded scene.
                Bounds local = mesh.bounds;
                Matrix4x4 toRoot = model.transform.worldToLocalMatrix * renderer.transform.localToWorldMatrix;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 point = toRoot.MultiplyPoint3x4(new Vector3(
                        (corner & 1) == 0 ? local.min.x : local.max.x,
                        (corner & 2) == 0 ? local.min.y : local.max.y,
                        (corner & 4) == 0 ? local.min.z : local.max.z));
                    if (first)
                    {
                        bounds = new Bounds(point, Vector3.zero);
                        first = false;
                    }
                    else
                    {
                        bounds.Encapsulate(point);
                    }
                }
            }

            Assert.That(Vector3.Distance(bounds.size, new Vector3(x, y, z)), Is.LessThan(Tolerance), path);
            Assert.That(Vector3.Distance(bounds.center, new Vector3(0f, centreY, 0f)), Is.LessThan(Tolerance), path);
        }
    }
}

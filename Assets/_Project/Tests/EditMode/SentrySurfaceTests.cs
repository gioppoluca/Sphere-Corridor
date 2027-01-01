using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace SphereCorridor.Tests.EditMode
{
    public sealed class SentrySurfaceTests
    {
        private const string Art = "Assets/_Project/Art/";

        [TestCase("ScoutDrone", "ScoutOptic")]
        [TestCase("CoordinatorDrone", "CoordinatorRelay")]
        [TestCase("SupportDrone", "SupportCharge")]
        public void SpecialistHasItsOwnShellAndFitsItsSingleCell(string modelName, string accent)
        {
            var entry = AssetDatabase.LoadAssetAtPath<SphereCorridor.Corridor.Grid.SegmentPlaceableDefinition>(
                "Assets/_Project/Definitions/Segments/" + modelName + ".asset");
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "Models/Enemies/" + modelName + ".fbx");
            Assert.That(entry, Is.Not.Null);
            Assert.That(model, Is.Not.Null);
            Assert.That(entry.VisualModel, Is.EqualTo(model));
            Assert.That(entry.Sentry.Specialist, Is.True);
            Assert.That(model.GetComponentsInChildren<Collider>(true), Is.Empty);
            var mesh = model.GetComponentInChildren<MeshFilter>(true).sharedMesh;
            Assert.That(Vector3.Distance(mesh.bounds.size, entry.LocalScale), Is.LessThan(0.04f));
            var signal = AssetDatabase.LoadAssetAtPath<Material>(Art + "Materials/Surfaces/" + accent + ".mat");
            Assert.That(signal, Is.Not.Null);
            var materials = model.GetComponentInChildren<MeshRenderer>(true).sharedMaterials;
            Assert.That(materials, Does.Contain(signal));
            foreach (var surface in materials)
                Assert.That(surface, Is.Not.Null);
        }

        [TestCase("SentryDrone")]
        [TestCase("TurretPulse")]
        [TestCase("TurretBurst")]
        public void EnemyUsesExternalSurfacesAndKeepsTheBeaconIndependent(string modelName)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "Models/Enemies/" + modelName + ".fbx");
            Assert.That(model, Is.Not.Null);
            var renderer = model.GetComponentInChildren<MeshRenderer>(true);
            Assert.That(renderer, Is.Not.Null);

            Assert.That(model.GetComponentInChildren<Collider>(true), Is.Null);
            var materials = renderer.sharedMaterials;
            Assert.That(materials, Has.Length.EqualTo(5));
            foreach (var name in new[] { "CarbonSteel", "BrushedAlloy", "Titanium", "SentryBeacon", "AmberCircuit" })
            {
                var asset = AssetDatabase.LoadAssetAtPath<Material>(Art + "Materials/Surfaces/" + name + ".mat");
                Assert.That(asset, Is.Not.Null, name);
                Assert.That(materials, Does.Contain(asset), name);
            }
        }

        [TestCase("_BaseMap", "BaseColor")]
        [TestCase("_MetallicGlossMap", "MetallicSmoothness")]
        [TestCase("_BumpMap", "Normal")]
        public void CircuitUsesDedicatedMapsAtNativeScale(string property, string map)
        {
            var surface = AssetDatabase.LoadAssetAtPath<Material>(Art + "Materials/Surfaces/AmberCircuit.mat");
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "Textures/Armor/AmberCircuit_" + map + ".png");
            Assert.That(surface, Is.Not.Null);
            Assert.That(texture, Is.Not.Null);
            Assert.That(surface.GetTexture(property), Is.EqualTo(texture));
            Assert.That(surface.GetTextureScale(property), Is.EqualTo(Vector2.one));
            Assert.That(surface.GetTextureOffset(property), Is.EqualTo(Vector2.zero));
        }
    }
}

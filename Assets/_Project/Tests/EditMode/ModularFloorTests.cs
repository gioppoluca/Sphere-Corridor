using System.Linq;
using NUnit.Framework;
using SphereCorridor.Corridor.Grid;
using UnityEditor;
using UnityEngine;

namespace SphereCorridor.Tests.EditMode
{
    public sealed class ModularFloorTests
    {
        private const string Root = "Assets/_Project/";
        private const string Segments = Root + "Definitions/Segments/";

        [TestCase("SatinDeck")]
        [TestCase("ServiceDeck")]
        public void PanelHasOneSurfaceAndNoPhysics(string name)
        {
            var model = Panel(name);
            Assert.That(model.GetComponentsInChildren<Collider>(true), Is.Empty);
            var renderer = model.GetComponentsInChildren<MeshRenderer>(true).Single();
            Material material = renderer.sharedMaterials.Single();
            Assert.That(AssetDatabase.GetAssetPath(material),
                Is.EqualTo(Root + "Art/Materials/Surfaces/" + name + ".mat"));
            foreach (string map in new[] { "_BaseMap", "_BumpMap", "_MetallicGlossMap" })
            {
                Assert.That(material.GetTexture(map), Is.Not.Null);
            }

            var filter = renderer.GetComponent<MeshFilter>();
            Bounds bounds = filter.sharedMesh.bounds;
            Assert.That(Vector3.Distance(renderer.transform.TransformPoint(bounds.center), Vector3.down * 0.5f),
                Is.LessThan(0.002f));
            Assert.That(Vector3.Distance(bounds.size, new Vector3(2f, 1f, 2f)), Is.LessThan(0.002f));
        }

        [Test]
        public void GapAndRotationKeepOneContinuousSupportPerRun()
        {
            var root = new GameObject("Modular floor test");
            var floor = Object.Instantiate(AssetDatabase.LoadAssetAtPath<FloorTileDefinition>(Segments + "StandardFloor.asset"));
            var gap = AssetDatabase.LoadAssetAtPath<FloorTileDefinition>(Segments + "GapFloor.asset");
            var blueprint = ScriptableObject.CreateInstance<SegmentBlueprintDefinition>();
            try
            {
                using (var serialized = new SerializedObject(floor))
                {
                    serialized.FindProperty("surfaceModel").objectReferenceValue = Panel("SatinDeck");
                    serialized.FindProperty("gapApproachModel").objectReferenceValue = Panel("ServiceDeck");
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }

                var cells = new FloorGridCell[12];
                for (int i = 0; i < cells.Length; i++)
                {
                    cells[i] = new FloorGridCell(i / 2 == 3 ? gap : floor, i == 2 ? 1 : 0);
                }

                blueprint.Configure("deck_test", 6, 2, 2f, 1, 1, 1, cells, new ContentGridCell[12],
                    new BoundaryGridCell[6], new BoundaryGridCell[6]);
                var assembler = root.AddComponent<GridSegmentAssembler>();
                Assert.That(assembler.ConfigureAndBuild(blueprint), Is.True);
                Assert.That(assembler.Build(), Is.True);
                Transform layer = root.transform.Find("Geometry/Floor Grid");
                var boxes = layer.GetComponentsInChildren<BoxCollider>();
                Assert.That(boxes.Length, Is.EqualTo(4));
                Assert.That(boxes.Count(b => Mathf.Approximately(b.size.x, 6f)), Is.EqualTo(2));
                Assert.That(boxes.All(b => Mathf.Approximately(b.center.y + b.size.y * 0.5f, 0f)), Is.True);
                var panels = layer.GetComponentsInChildren<MeshRenderer>();
                Assert.That(panels.Length, Is.EqualTo(10));
                Assert.That(panels.Count(r => r.sharedMaterial.name == "ServiceDeck"), Is.EqualTo(2));
                Assert.That(panels.Any(r => Mathf.Abs(r.transform.position.x - 1f) < 0.5f), Is.False);
                var rotated = layer.GetComponentsInChildren<Transform>().Single(x => x.name.StartsWith("Tile [01,00]"));
                Assert.That(Quaternion.Angle(rotated.localRotation, Quaternion.Euler(0f, 90f, 0f)), Is.LessThan(0.01f));
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(blueprint);
                Object.DestroyImmediate(floor);
            }
        }

        private static GameObject Panel(string name) =>
            AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Art/Models/Environment/" + name + ".fbx");
    }
}

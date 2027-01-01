using System.Linq;
using NUnit.Framework;
using SphereCorridor.Corridor.Grid;
using UnityEditor;
using UnityEngine;

namespace SphereCorridor.Tests.EditMode
{
    public sealed class ModularAssemblyTests
    {
        private const string Root = "Assets/_Project/";

        [TestCase("HullPanel", 1.996f, 0.9f, 0.5f)]
        [TestCase("PortFrame", 2f, 1.2f, 0.5f)]
        [TestCase("FrangiblePlate", 1.748f, 1.0895f, 0.5f)]
        [TestCase("ReleaseLatch", 0.24f, 0.624f, 1.14f)]
        [TestCase("MachineBlock", 1f, 1.2155f, 1.6f)]
        [TestCase("PulseCanister", 1.12f, 1.502f, 1.12f)]
        [TestCase("FreightCase", 1.5f, 1.25f, 1.5f)]
        [TestCase("BreakawayRail", 0.66f, 0.822f, 3.7f)]
        [TestCase("RetractingGate", 0.64f, 2.45f, 3.682f)]
        [TestCase("GateSill", 1.67f, 0.0285f, 3.88f)]
        [TestCase("GateSignal", 0.22f, 0.019f, 0.873f)]
        [TestCase("GapLiner", 0.195f, 0.969f, 1.998f)]
        public void ImportedModelIsVisualOnlyAndToScale(string name, float x, float y, float z)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Art/Models/Environment/" + name + ".fbx");
            Assert.That(model.GetComponentsInChildren<Collider>(true), Is.Empty);
            Assert.That(model.GetComponentsInChildren<Rigidbody>(true), Is.Empty);
            var renderer = model.GetComponentsInChildren<MeshRenderer>(true).Single();
            Assert.That(renderer.sharedMaterials.All(m => m != null &&
                AssetDatabase.GetAssetPath(m).StartsWith(Root + "Art/Materials/Surfaces/")), Is.True);
            Vector3 size = renderer.GetComponent<MeshFilter>().sharedMesh.bounds.size;
            Assert.That(Vector3.Distance(size, new Vector3(x, y, z)), Is.LessThan(0.003f));
        }

        [Test]
        public void ObstacleRangeHasSingleBodiesAndAnUnbridgedGap()
        {
            var grid = AssetDatabase.LoadAssetAtPath<SegmentBlueprintDefinition>(
                Root + "Definitions/Segments/ObstacleRangeGrid.asset");
            Assert.That(grid.IsValid(out string reason), Is.True, reason);
            var root = new GameObject("Obstacle assembly");
            try
            {
                Assert.That(root.AddComponent<GridSegmentAssembler>().ConfigureAndBuild(grid), Is.True);
                var content = root.transform.Find("Geometry/Content Grid");
                Assert.That(content.GetComponentsInChildren<Collider>().Length, Is.EqualTo(5));
                var gate = content.GetComponentsInChildren<RetractingGate>().Single();
                Assert.That(gate.transform.localPosition, Is.EqualTo(new Vector3(3f, 1.225f, 2f)));
                Assert.That(gate.GetComponent<Rigidbody>().isKinematic, Is.True);
                var rail = content.GetComponentsInChildren<BoxCollider>().Single(b => b.name.EndsWith("breakaway_rail"));
                Assert.That(rail.transform.localPosition, Is.EqualTo(new Vector3(-5f, 0.41f, -2f)));
                Physics.SyncTransforms();
                Assert.That(rail.bounds.size.z, Is.EqualTo(3.7f).Within(0.002f));
                var floor = root.transform.Find("Geometry/Floor Grid");
                Assert.That(floor.GetComponentsInChildren<Collider>().Any(b =>
                    b.bounds.min.x < 13.99f && b.bounds.max.x > 12.01f), Is.False);
                if (grid.GetFloorCell(16, 0).Definition.GapLiner != null)
                {
                    var edges = root.transform.Find("Geometry/Gap Edges");
                    Assert.That(edges.childCount, Is.EqualTo(12));
                    Assert.That(edges.GetComponentsInChildren<Collider>(), Is.Empty);
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void CladdingRepeatsAtTwoMetreIntervalsOnOneCoverPerSide()
        {
            var grid = AssetDatabase.LoadAssetAtPath<SegmentBlueprintDefinition>(
                Root + "Definitions/Segments/ClearStraightGrid.asset");
            if (grid.GetNearBoundary(0).Definition.SurfaceModel == null)
            {
                Assert.Ignore("Run Install Modular Walls before checking the cladding.");
            }

            var root = new GameObject("Cladding test");
            try
            {
                Assert.That(root.AddComponent<GridSegmentAssembler>().ConfigureAndBuild(grid), Is.True);
                Transform walls = root.transform.Find("Geometry/Boundary Strips");
                Assert.That(walls.GetComponentsInChildren<MeshRenderer>().Length, Is.EqualTo(40));
                Assert.That(walls.GetComponentsInChildren<BoxCollider>().Length, Is.EqualTo(4));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [TestCase(2, 1, 0, 1f, 0f)]
        [TestCase(2, 1, 1, 0f, 1f)]
        [TestCase(2, 2, 2, 1f, 1f)]
        [TestCase(3, 2, 3, 1f, 0f)]
        public void LargeObjectUsesOneCentredModel(int length, int width, int turns, float dx, float dz)
        {
            var grid = ScriptableObject.CreateInstance<SegmentBlueprintDefinition>();
            var block = ScriptableObject.CreateInstance<SegmentPlaceableDefinition>();
            var floor = ScriptableObject.CreateInstance<FloorTileDefinition>();
            var root = new GameObject("Placement test");
            try
            {
                block.Configure("housing", null, GridPrimitiveShape.Cube, null, new Vector3(2 * length, 1, 2 * width),
                    Vector3.up * 0.5f, length, width, true, 1, null);
                var content = new ContentGridCell[48];
                content[3 * 6 + 2] = new ContentGridCell(block, turns);
                grid.Configure("placement", 8, 6, 2f, 1, 1, 0, Enumerable.Repeat(
                    new FloorGridCell(floor), 48).ToArray(), content, new BoundaryGridCell[8], new BoundaryGridCell[8]);
                Assert.That(root.AddComponent<GridSegmentAssembler>().ConfigureAndBuild(grid), Is.True);
                Transform layer = root.transform.Find("Geometry/Content Grid");
                Assert.That(layer.childCount, Is.EqualTo(1));
                var model = layer.GetChild(0);
                Assert.That(model.localPosition, Is.EqualTo(grid.GetLocalCellCenter(3, 2) + new Vector3(dx, 0.5f, dz)));
                Physics.SyncTransforms();
                var size = model.GetComponent<Collider>().bounds.size;
                Assert.That(size.x, Is.EqualTo(2 * ((turns & 1) == 0 ? length : width)).Within(0.001f));
                Assert.That(size.z, Is.EqualTo(2 * ((turns & 1) == 0 ? width : length)).Within(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(grid);
                Object.DestroyImmediate(block);
                Object.DestroyImmediate(floor);
            }
        }
    }
}

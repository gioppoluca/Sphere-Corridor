using System.Linq;
using NUnit.Framework;
using SphereCorridor.Combat;
using SphereCorridor.Corridor.Grid;
using UnityEditor;
using UnityEngine;

namespace SphereCorridor.Tests.EditMode
{
    public sealed class ModularWallTests
    {
        private const string Root = "Assets/_Project/Definitions/Segments/";

        [Test]
        public void BreachUsesImportedAudioClip()
        {
            var tile = AssetDatabase.LoadAssetAtPath<BoundaryTileDefinition>(Root + "HullBreach.asset");
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/BreachVent.wav");
            Assert.IsNotNull(clip);
            Assert.Greater(clip.samples, 0);
            Assert.AreSame(clip, tile.BreachCue);
        }

        [Test]
        public void RangeRebuildPreservesContinuousSidesAndDistinctInserts()
        {
            var range = AssetDatabase.LoadAssetAtPath<SegmentBlueprintDefinition>(Root + "WallRangeGrid.asset");
            var root = new GameObject("Wall test");
            try
            {
                var assembler = root.AddComponent<GridSegmentAssembler>();
                Assert.That(assembler.ConfigureAndBuild(range), Is.True);
                Assert.That(assembler.Build(), Is.True);
                Transform walls = root.transform.Find("Geometry/Boundary Strips");
                var guards = walls.GetComponentsInChildren<BoxCollider>()
                    .Where(box => box.gameObject.layer == LayerMask.NameToLayer("Ignore Raycast")).ToArray();
                Assert.That(guards.Length, Is.EqualTo(2));
                Assert.That(guards.All(box => box.size.x == range.LengthMeters && !box.isTrigger), Is.True);
                Assert.That(walls.GetComponentsInChildren<Health>().Length, Is.EqualTo(4));
                Assert.That(range.GetNearBoundary(8).Definition.LatchDepth, Is.Zero);
                Assert.That(range.GetFarBoundary(13).Definition.LatchDepth, Is.Zero);
                Assert.That(walls.GetComponentsInChildren<Transform>().Count(t => t.name == "Forward Latch"), Is.EqualTo(2));
                Assert.That(range.GetNearBoundary(5).Definition.Kind, Is.EqualTo(BoundaryKind.Window));
                Assert.That(range.GetFarBoundary(15).Definition.Kind, Is.EqualTo(BoundaryKind.Destructible));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void LatchCannotInvadeTheSafeEntry()
        {
            var grid = ScriptableObject.CreateInstance<SegmentBlueprintDefinition>();
            try
            {
                var floor = AssetDatabase.LoadAssetAtPath<FloorTileDefinition>(Root + "StandardFloor.asset");
                var panel = AssetDatabase.LoadAssetAtPath<BoundaryTileDefinition>(Root + "BreakawayPanel.asset");
                var near = new BoundaryGridCell[4];
                near[0] = new BoundaryGridCell(panel);
                grid.Configure("unsafe_wall", 4, 2, 2f, 1, 1, 0, Enumerable.Repeat(
                    new FloorGridCell(floor), 8).ToArray(), new ContentGridCell[8], near, new BoundaryGridCell[4]);
                Assert.That(grid.IsValid(out string reason), Is.False);
                Assert.That(reason, Does.Contain("Wall target"));
            }
            finally
            {
                Object.DestroyImmediate(grid);
            }
        }
    }
}

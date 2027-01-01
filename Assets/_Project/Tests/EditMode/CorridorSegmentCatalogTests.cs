using System.Collections.Generic;
using NUnit.Framework;
using SphereCorridor.Corridor;
using UnityEditor;
using UnityEngine;

namespace SphereCorridor.Tests.EditMode
{
    /// <summary>
    /// Protects the M2.3 catalog boundary: stable IDs are unique and planning uses a
    /// snapshot that callers cannot use to reorder the serialized source asset.
    /// </summary>
    public sealed class CorridorSegmentCatalogTests
    {
        private readonly List<Object> temporaryObjects = new List<Object>();

        /// <summary>Destroys every temporary Unity object created by the completed test.</summary>
        [TearDown]
        public void TearDown()
        {
            for (int index = temporaryObjects.Count - 1; index >= 0; index--)
            {
                Object.DestroyImmediate(temporaryObjects[index]);
            }

            temporaryObjects.Clear();
        }

        /// <summary>
        /// Proves that changing a planner snapshot does not change catalog order.
        /// Deterministic selection depends on catalog order, so only explicit asset
        /// configuration should be able to alter it.
        /// </summary>
        [Test]
        public void PlanningSnapshotCannotReorderCatalog()
        {
            CorridorSegmentDefinition first = CreateSegment("first");
            CorridorSegmentDefinition second = CreateSegment("second");
            CorridorSegmentCatalog catalog = Track(ScriptableObject.CreateInstance<CorridorSegmentCatalog>());
            catalog.Configure(new[] { first, second });

            CorridorSegmentDefinition[] snapshot = catalog.CreatePlanningSnapshot();
            (snapshot[0], snapshot[1]) = (snapshot[1], snapshot[0]);

            CorridorSegmentDefinition[] freshSnapshot = catalog.CreatePlanningSnapshot();
            Assert.That(freshSnapshot[0], Is.SameAs(first));
            Assert.That(freshSnapshot[1], Is.SameAs(second));
        }

        /// <summary>
        /// Confirms duplicate IDs are rejected because adjacency rules and generation
        /// reports could not distinguish two definitions carrying the same key.
        /// </summary>
        [Test]
        public void DuplicateStableIdsAreRejected()
        {
            CorridorSegmentCatalog catalog = Track(ScriptableObject.CreateInstance<CorridorSegmentCatalog>());
            catalog.Configure(new[] { CreateSegment("duplicate"), CreateSegment("duplicate") });

            bool valid = catalog.IsValid(out string reason);

            Assert.That(valid, Is.False);
            Assert.That(reason, Does.Contain("appears more than once"));
        }

        [Test]
        public void MissingFollowingIdReportsSourceAndDestination()
        {
            CorridorSegmentDefinition source = CreateSegment("straight");
            source.ConfigureGenerationRules(default, null, 0, 1, 1f, 0, 0, 0, new[] { "missing" });
            CorridorSegmentCatalog catalog = Track(ScriptableObject.CreateInstance<CorridorSegmentCatalog>());
            catalog.Configure(new[] { source });
            Assert.That(catalog.IsValid(out string reason), Is.False);
            Assert.That(reason, Does.Contain("straight").And.Contain("missing"));
        }

        [Test]
        public void AuthoredCatalogStillBuildsTheReferencePlan()
        {
            const string directory = "Assets/_Project/Definitions/Generation/";
            var catalog = AssetDatabase.LoadAssetAtPath<CorridorSegmentCatalog>(directory + "CorridorCatalog.asset");
            var run = Track(ScriptableObject.CreateInstance<CorridorRunDefinition>());
            run.Configure(2201, 2, 3, 12, 0, false);
            Assert.That(catalog, Is.Not.Null);
            Assert.That(run, Is.Not.Null);
            Assert.That(catalog.IsValid(out string reason), Is.True, reason);
            Assert.That(run.Seed, Is.EqualTo(2201));
            Assert.That(CorridorRunPlanner.TryCreatePlan(run, catalog.CreatePlanningSnapshot(),
                out CorridorRunPlan plan, out reason), Is.True, reason);
            Assert.That(plan.SegmentCount, Is.EqualTo(12));
            Assert.That(plan.HasEndpoints, Is.True);
            Assert.That(plan.TravelDistance, Is.EqualTo(440f));
            Assert.That(plan.Progress(-1f), Is.Zero);
            Assert.That(plan.Progress(220f), Is.EqualTo(0.5f));
            Assert.That(plan.Progress(441f), Is.EqualTo(1f));
            var expected = new[] { "launch_bay", "clear_straight", "target_gallery", "block_slalom",
                "clear_straight", "target_gallery", "clear_straight", "target_gallery", "clear_straight",
                "block_slalom", "combat_gap", "arrival_bay" };
            for (int i = 0; i < plan.SegmentCount; i++)
            {
                CorridorSegmentDefinition segment = plan.GetSegment(i);
                Assert.That(segment.SegmentId, Is.EqualTo(expected[i]));
                Assert.That(segment.Blueprint.StableId, Is.EqualTo(expected[i] + "_grid"));
                Assert.That(segment.Prefab.GetComponent<CorridorSegmentInstance>(), Is.Not.Null);
            }
        }

        [TestCase(751)]
        [TestCase(991)]
        public void FiniteEndpointsAreSafeAndReplayableEvenWhenInitialSelectionFails(int seed)
        {
            const string root = "Assets/_Project/Definitions/Generation/";
            var catalog = AssetDatabase.LoadAssetAtPath<CorridorSegmentCatalog>(root + "CorridorCatalog.asset");
            var run = Track(ScriptableObject.CreateInstance<CorridorRunDefinition>());
            run.Configure(seed, 2, 3, 12, 0, false);
            var definitions = catalog.CreatePlanningSnapshot();
            Assert.That(CorridorRunPlanner.TryCreatePlan(run, definitions, out var first, out var message), Is.True, message);
            Assert.That(CorridorRunPlanner.TryCreatePlan(run, definitions, out var replay, out message), Is.True, message);
            for (int i = 0; i < first.SegmentCount; i++)
            {
                var item = first.GetSegment(i);
                Assert.That(replay.GetSegment(i), Is.SameAs(item));
                if (i > 0)
                {
                    Assert.That(CorridorSegmentCompatibility.CanFollow(first.GetSegment(i - 1), item, out message), Is.True, message);
                }
                if (i != 0 && i != first.SegmentCount - 1)
                {
                    Assert.That(item.Role, Is.EqualTo(CorridorSegmentRole.Traversal));
                    continue;
                }

                Assert.That(item.EndBulkhead, Is.Not.Null);
                Assert.That(item.Length, Is.EqualTo(40f));
                var grid = item.Blueprint;
                Assert.That(grid.LengthCells, Is.EqualTo(20));
                Assert.That(grid.WidthCells, Is.EqualTo(6));
                for (int x = 0; x < grid.LengthCells; x++)
                {
                    for (int z = 0; z < grid.WidthCells; z++)
                    {
                        var floor = grid.GetFloorCell(x, z).Definition;
                        Assert.That(floor.IsWalkable, Is.True);
                        Assert.That(grid.GetContentCell(x, z).Definition == null, Is.True);
                        if (x == 9 || x == 10)
                        {
                            Assert.That(floor.SurfaceModel.name, Is.EqualTo(i == 0 ? "LaunchDeck" : "FinishDeck"));
                        }
                    }
                }
            }

            var incomplete = System.Array.FindAll(definitions, d => d.Role != CorridorSegmentRole.Exit);
            Assert.That(CorridorRunPlanner.TryCreatePlan(run, incomplete, out _, out message), Is.False);
        }

        /// <summary>Creates the smallest valid type needed to isolate catalog behavior.</summary>
        private CorridorSegmentDefinition CreateSegment(string stableId)
        {
            GameObject prefab = Track(new GameObject($"{stableId} prefab"));
            CorridorSegmentDefinition definition =
                Track(ScriptableObject.CreateInstance<CorridorSegmentDefinition>());
            definition.Configure(stableId, 40f, prefab);
            return definition;
        }

        /// <summary>Adds one Unity object to the cleanup list and returns it unchanged.</summary>
        private T Track<T>(T value) where T : Object
        {
            temporaryObjects.Add(value);
            return value;
        }
    }
}

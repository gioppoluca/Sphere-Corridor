using System.Collections.Generic;
using NUnit.Framework;
using SphereCorridor.Corridor;
using UnityEngine;

namespace SphereCorridor.Tests.EditMode
{
    /// <summary>
    /// Protects the M2.2 guarantees that planning is finite, deterministic, and fails
    /// clearly when its catalog is absent.
    /// </summary>
    public sealed class CorridorRunPlannerTests
    {
        private readonly List<Object> temporaryObjects = new List<Object>();

        /// <summary>
        /// Destroys every in-memory Unity object created by a test so one case cannot
        /// leak definitions or GameObjects into another EditMode test.
        /// </summary>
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
        /// Confirms that all run-identity inputs produce a stable sequence and that
        /// the planner returns exactly the requested finite number of entries.
        /// </summary>
        [Test]
        public void SameIdentityProducesSameFinitePlan()
        {
            CorridorRunDefinition run = Track(ScriptableObject.CreateInstance<CorridorRunDefinition>());
            run.Configure(12345, 1, 1, 10, 0);
            CorridorSegmentDefinition[] catalog =
            {
                CreateSegment("neutral_a"),
                CreateSegment("neutral_b")
            };

            Assert.That(
                CorridorRunPlanner.TryCreatePlan(run, catalog, out CorridorRunPlan first, out string firstReason),
                Is.True,
                firstReason);
            Assert.That(
                CorridorRunPlanner.TryCreatePlan(run, catalog, out CorridorRunPlan second, out string secondReason),
                Is.True,
                secondReason);
            Assert.That(first.SegmentCount, Is.EqualTo(10));

            for (int index = 0; index < first.SegmentCount; index++)
            {
                Assert.That(
                    second.GetSegment(index).SegmentId,
                    Is.EqualTo(first.GetSegment(index).SegmentId),
                    $"Plan differs at sequence position {index}.");
            }
        }

        /// <summary>
        /// Confirms that invalid source data is rejected before any runtime streaming
        /// begins and supplies a diagnostic reason for the Console.
        /// </summary>
        [Test]
        public void MissingCatalogIsRejected()
        {
            CorridorRunDefinition run = Track(ScriptableObject.CreateInstance<CorridorRunDefinition>());
            run.Configure(9, 1, 1, 6, 0);

            bool created = CorridorRunPlanner.TryCreatePlan(
                run,
                System.Array.Empty<CorridorSegmentDefinition>(),
                out CorridorRunPlan plan,
                out string reason);

            Assert.That(created, Is.False);
            Assert.That(plan, Is.Null);
            Assert.That(reason, Does.Contain("At least one segment"));
        }

        /// <summary>
        /// Confirms that endless laboratory streaming is an explicit run setting,
        /// allowing M3 to disable it when a real exit is available.
        /// </summary>
        [Test]
        public void DevelopmentLoopCanBeDisabledForFiniteLevels()
        {
            CorridorRunDefinition run = Track(ScriptableObject.CreateInstance<CorridorRunDefinition>());
            run.Configure(9, 1, 1, 6, 0, repeatPlannedSequence: false);

            Assert.That(run.RepeatForDevelopment, Is.False);
        }

        /// <summary>
        /// Creates the smallest valid segment definition required by the planner.
        /// The GameObject is only a non-persistent test stand-in for a prefab.
        /// </summary>
        private CorridorSegmentDefinition CreateSegment(string stableId)
        {
            GameObject prefab = Track(new GameObject($"{stableId} prefab"));
            CorridorSegmentDefinition definition =
                Track(ScriptableObject.CreateInstance<CorridorSegmentDefinition>());
            definition.Configure(stableId, 40f, prefab);
            return definition;
        }

        /// <summary>Adds one temporary Unity object to the shared test cleanup list.</summary>
        private T Track<T>(T value) where T : Object
        {
            temporaryObjects.Add(value);
            return value;
        }
    }
}

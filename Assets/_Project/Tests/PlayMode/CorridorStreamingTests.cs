using System.Collections;
using System.Linq;
using NUnit.Framework;
using SphereCorridor.Corridor;
using SphereCorridor.Foundation;
using SphereCorridor.Corridor.Grid;
using SphereCorridor.Movement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SphereCorridor.Tests.PlayMode
{
    public sealed class CorridorStreamingTests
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
        public IEnumerator GameplayStopsOnTheMarkedExitAndKeepsTheFinalWindow()
        {
            Assert.That(SceneManager.GetSceneByPath(SceneIds.GameplayPath).isLoaded, Is.False);
            yield return SceneManager.LoadSceneAsync(SceneIds.GameplayPath, LoadSceneMode.Additive);
            gameplay = SceneManager.GetSceneByPath(SceneIds.GameplayPath);
            yield return null;
            Transform level = gameplay.GetRootGameObjects().Single(root => root.name == "Level").transform;
            CorridorSegmentStreamer stream = level.Find("Corridor").GetComponent<CorridorSegmentStreamer>();
            Transform segments = level.Find("Corridor/Active Segments");
            Assert.That(stream.enabled, Is.True, stream.FailureReason);
            Assert.That(stream.RunDefinition.RepeatForDevelopment, Is.False);
            var route = stream.Route;
            Assert.That(route, Is.Not.Null);
            Assert.That(route.Level.ChecksTraversal, Is.True);
            Assert.That(route.Level.Plan.Level, Is.EqualTo(11));
            Assert.That(stream.RunTier, Is.EqualTo(1));
            Assert.That(stream.RunSeed, Is.EqualTo(2201));
            Assert.That(route.Count, Is.EqualTo(17));
            Assert.That(stream.PlannedSegmentCount, Is.EqualTo(route.Count));
            Assert.That(stream.GeneratorVersion, Is.EqualTo(3));
            Assert.That(stream.ContentVersion, Is.EqualTo(11));
            Assert.That(level.Find("Presentation/Main Camera"), Is.Not.Null);
            Assert.That(level.Find("Combat/Projectile Pool"), Is.Not.Null);
            Assert.That(level.Find("Diagnostics").GetComponent<PlayerMovementDebugOverlay>(), Is.Not.Null);

            // Move the real camera target in controlled steps. No dependency on keyboard,
            // fire timing or successfully jumping the intentional gap.
            Transform player = level.Find("Actors/Player Sphere");
            var run = player.GetComponent<MovementLabRespawner>();
            Assert.That(stream.CurrentSegmentNumber, Is.EqualTo(1));
            Assert.That(stream.CurrentSegmentId, Is.EqualTo("launch_bay"));
            Assert.That(stream.FinishX - stream.StartX, Is.EqualTo(640f).Within(0.001f));
            Assert.That(stream.ReachedExit(new Vector3(stream.FinishX, 2f, -5f)), Is.False);
            player.GetComponent<PlayerMovementMotor>().enabled = false;
            player.GetComponent<PlayerRearBoundary>().enabled = false;
            Rigidbody body = player.GetComponent<Rigidbody>();
            body.interpolation = RigidbodyInterpolation.None;
            body.collisionDetectionMode = CollisionDetectionMode.Discrete;
            body.isKinematic = true;

            var preview = stream.RunDefinition.OpeningCourse();
            Assert.That(route.Level.RunHash, Is.EqualTo(preview.Level.RunHash));
            Assert.That(route.Level.LayoutHash, Is.EqualTo(preview.Level.LayoutHash));
            var camera = level.Find("Presentation/Main Camera").GetComponent<Camera>();
            Quaternion initialRotation = camera.transform.rotation;
            float timeout = Time.realtimeSinceStartup + 45f;
            while (true)
            {
                Assert.That(stream.enabled, Is.True, stream.FailureReason);
                Assert.That(stream.ActiveSegmentCount, Is.EqualTo(3));
                var active = segments.GetComponentsInChildren<CorridorSegmentInstance>().OrderBy(s => s.StartX).ToArray();
                Assert.That(active.Length, Is.EqualTo(3));
                Physics.SyncTransforms();
                for (int i = 0; i < active.Length; i++)
                {
                    CorridorSegmentInstance segment = active[i];
                    int sequence = stream.CreatedSegmentCount - active.Length + i;
                    Assert.That(segment.SequenceNumber, Is.EqualTo(sequence));
                    var node = route.NodeAt(sequence);
                    Assert.That(segment.Definition.SegmentId, Is.EqualTo(route.Id(sequence)));
                    if (sequence > 0)
                    {
                        var arrival = route.ArrivalAt(sequence);
                        Assert.That(arrival.From, Is.SameAs(route.NodeAt(sequence - 1)));
                        Assert.That(arrival.To, Is.SameAs(node));
                        Assert.That(arrival.Id, Is.EqualTo(preview.ArrivalAt(sequence).Id));
                    }
                    Assert.That(segment.Definition.SegmentId, Is.EqualTo(preview.Id(sequence)));
                    Assert.That(segment.GetComponent<GridSegmentAssembler>().Blueprint, Is.SameAs(segment.Definition.Blueprint));
                    if (sequence > 0 && sequence < route.Count - 1)
                        CheckLayout(segment.Definition.Blueprint, preview.CreateBlueprint(sequence));
                    if (i > 0)
                    {
                        Assert.That(segment.StartX, Is.EqualTo(active[i - 1].EndX).Within(0.001f));
                    }
                    if (segment.Definition.Role != CorridorSegmentRole.Traversal)
                    {
                        var cap = segment.transform.Find("Terminal Bulkhead");
                        Assert.That(cap, Is.Not.Null);
                        var stop = cap.GetComponentInChildren<BoxCollider>();
                        Assert.That(stop, Is.Not.Null);
                        Assert.That(stop.bounds.size.z, Is.EqualTo(12f).Within(0.01f));
                        float edge = segment.SequenceNumber == 0 ? segment.StartX : segment.EndX;
                        Assert.That(stop.bounds.center.x, Is.EqualTo(edge).Within(0.01f));
                    }
                    if (!route.IsJunction(sequence)) CheckPanels(segment);
                    CheckFloor(segment, segment.StartX + 0.1f);
                    if (sequence != stream.Split.ForkIndex || !stream.Split.Pending)
                        CheckFloor(segment, segment.EndX - 0.1f);
                }

                if (stream.CreatedSegmentCount == route.Count)
                {
                    Assert.That(active[2].Definition.Role, Is.EqualTo(CorridorSegmentRole.Exit));
                    Assert.That(active[2].transform.position.x, Is.EqualTo(stream.FinishX).Within(0.001f));
                    Assert.That(active[2].EndX - stream.FinishX, Is.EqualTo(20f).Within(0.001f));
                    break;
                }

                int before = stream.CreatedSegmentCount;
                var retired = active[0].Definition;
                var retiredGrid = retired.Blueprint;
                bool temporary = active[0].SequenceNumber > 0;
                Bounds oldBounds = new Bounds(active[0].transform.position, Vector3.zero);
                foreach (Renderer part in active[0].GetComponentsInChildren<Renderer>())
                {
                    oldBounds.Encapsulate(part.bounds);
                }
                // This kinematic fixture has the movement motor disabled. Supply the actual high crossing.
                if (active[2].SequenceNumber == stream.Split.ForkIndex && stream.Split.Pending)
                    Assert.That(stream.Split.TryCommit(stream.Split.CommitX, 0f, 1f), Is.True);
                player.position = active[2].transform.position + Vector3.up;
                do
                {
                    yield return null;
                    Assert.That(stream.enabled, Is.True, stream.FailureReason);
                    Assert.That(Quaternion.Angle(camera.transform.rotation, initialRotation), Is.LessThan(0.1f));
                    Assert.That(Time.realtimeSinceStartup, Is.LessThan(timeout), $"Stopped after {before} segments");
                }
                while (stream.CreatedSegmentCount == before);
                if (temporary)
                {
                    yield return null;
                    yield return null;
                    Assert.That(retired == null && retiredGrid == null, Is.True, "Retired definitions must be released.");
                }
                else Assert.That(retired != null && retiredGrid != null, Is.True, "The bay is a shared asset.");
                Assert.That(GeometryUtility.TestPlanesAABB(GeometryUtility.CalculateFrustumPlanes(camera), oldBounds),
                    Is.False, "Visible geometry was retired.");
            }
            Assert.That(stream.ReachedExit(new Vector3(stream.FinishX, -2f, 0f)), Is.False);
            Assert.That(stream.ReachedExit(new Vector3(stream.FinishX, 2f, 8f)), Is.False);
            Assert.That(stream.ReachedExit(new Vector3(stream.FinishX, 2f, -5f)), Is.True);
            body.position = new Vector3(stream.FinishX - 0.1f, 0.6f, 0f);
            yield return new WaitForFixedUpdate();
            Assert.That(run.ShowingResult, Is.False);
            Assert.That(stream.CurrentSegmentNumber, Is.EqualTo(route.Count));
            body.position = new Vector3(stream.FinishX + 0.1f, 2.2f, 4f);
            for (int i = 0; i < 120 && !run.ShowingResult; i++)
            {
                yield return null;
            }
            Assert.That(run.Won && run.ShowingResult, Is.True);
            Assert.That(run.IsGameOver, Is.False);
            Assert.That(run.RemainingLives, Is.EqualTo(3));
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(stream.Progress, Is.EqualTo(1f));
            yield return null;
            Assert.That(stream.CreatedSegmentCount, Is.EqualTo(route.Count));
            Assert.That(stream.ActiveSegmentCount, Is.EqualTo(3));
            Assert.That(player.GetComponent<PlayerInputReader>().IsSuspended, Is.True);
            yield return SceneManager.UnloadSceneAsync(gameplay);
            Assert.That(Time.timeScale, Is.GreaterThan(0f));
        }

        private static void CheckLayout(SegmentBlueprintDefinition actual, SegmentBlueprintDefinition expected)
        {
            try
            {
                for (int x = 0; x < expected.LengthCells; x++)
                {
                    Assert.That(actual.GetNearBoundary(x).Definition, Is.SameAs(expected.GetNearBoundary(x).Definition));
                    Assert.That(actual.GetFarBoundary(x).Definition, Is.SameAs(expected.GetFarBoundary(x).Definition));
                    for (int lane = 0; lane < expected.WidthCells; lane++)
                    {
                        Assert.That(actual.GetFloorCell(x, lane).Definition, Is.SameAs(expected.GetFloorCell(x, lane).Definition));
                        Assert.That(actual.GetContentCell(x, lane).Definition, Is.SameAs(expected.GetContentCell(x, lane).Definition));
                        Assert.That(actual.GetContentCell(x, lane).QuarterTurns, Is.EqualTo(expected.GetContentCell(x, lane).QuarterTurns));
                    }
                }
            }
            finally { Object.Destroy(expected); }
        }

        private static void CheckPanels(CorridorSegmentInstance segment)
        {
            var grid = segment.Definition.Blueprint;
            if (grid == null)
            {
                return;
            }

            int expected = 0;
            for (int column = 0; column < grid.LengthCells; column++)
            {
                for (int lane = 0; lane < grid.WidthCells; lane++)
                {
                    var floor = grid.GetFloorCell(column, lane).Definition;
                    if (floor.IsWalkable && floor.SurfaceModel != null)
                    {
                        expected++;
                    }
                }
            }

            Transform layer = segment.transform.Find("Geometry/Floor Grid");
            Assert.That(layer, Is.Not.Null);
            int panels = layer.GetComponentsInChildren<Transform>().Count(t => t.name.StartsWith("Tile ["));
            Assert.That(panels, Is.EqualTo(expected), segment.name);
        }

        private static void CheckFloor(CorridorSegmentInstance segment, float x)
        {
            var ray = new Ray(new Vector3(x, 1f, 1f), Vector3.down);
            Assert.That(segment.GetComponentsInChildren<Collider>().Any(c => !c.isTrigger && c.enabled &&
                c.Raycast(ray, out _, 1.1f)), Is.True, $"Missing floor on {segment.name} at X={x}");
        }
    }
}

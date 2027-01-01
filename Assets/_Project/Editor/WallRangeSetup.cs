using System.Linq;
using SphereCorridor.Corridor;
using SphereCorridor.Corridor.Grid;
using SphereCorridor.Foundation;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SphereCorridor.Editor
{
    /// <summary>Temporary replacement of the next live segment on explicit request in Play.</summary>
    internal static class WallRangeSetup
    {
        private const string Command = "Tools/Sphere Corridor/Gameplay/Place Wall Range Ahead";

        private const string Obstacles = "Tools/Sphere Corridor/Gameplay/Place Obstacle Range Ahead";

        private const string Sentry = "Tools/Sphere Corridor/Gameplay/Place Sentry Range Ahead";

        [MenuItem(Sentry, true)]
        private static bool CanPlaceSentry() => CanPlace();

        [MenuItem(Sentry)]
        private static void PlaceSentry() => Place("SentryRangeGrid");

        [MenuItem(Obstacles, true)]
        private static bool CanPlaceObstacles() => CanPlace();

        [MenuItem(Obstacles)]
        private static void PlaceObstacles() => Place("ObstacleRangeGrid");

        [MenuItem(Command, true)]
        private static bool CanPlace() => EditorApplication.isPlaying &&
            SceneManager.GetSceneByPath(SceneIds.GameplayPath).isLoaded;

        [MenuItem(Command)]
        private static void PlaceWalls() => Place("WallRangeGrid");

        private static void Place(string grid)
        {
            if (!CanPlace())
            {
                return;
            }

            var level = SceneManager.GetSceneByPath(SceneIds.GameplayPath).GetRootGameObjects()
                .SingleOrDefault(item => item.name == "Level");
            Transform player = level == null ? null : level.transform.Find("Actors/Player Sphere");
            Transform root = level == null ? null : level.transform.Find("Corridor/Active Segments");
            var range = AssetDatabase.LoadAssetAtPath<SegmentBlueprintDefinition>(
                $"Assets/_Project/Definitions/Segments/{grid}.asset");
            if (root == null || player == null || range == null)
            {
                Debug.LogError($"Check Gameplay hierarchy and {grid}.");
                return;
            }

            var next = root.GetComponentsInChildren<CorridorSegmentInstance>()
                .Where(item => item.StartX > player.position.x && item.Definition.Role == CorridorSegmentRole.Traversal)
                .OrderBy(item => item.StartX).FirstOrDefault();
            if (next == null || !next.TryGetComponent(out GridSegmentAssembler assembler) ||
                assembler.Blueprint == null || !Mathf.Approximately(next.Definition.Length, range.LengthMeters) ||
                !Mathf.Approximately(assembler.Blueprint.WidthMeters, range.WidthMeters))
            {
                Debug.LogWarning("No matching segment ahead yet. Advance a little and try again.");
                return;
            }

            if (assembler.ConfigureAndBuild(range))
            {
                Selection.activeGameObject = next.gameObject;
                Debug.Log($"{grid} on segment {next.SequenceNumber}, X {next.StartX:F1} to {next.EndX:F1}. " +
                    "Play override only. The plan still shows the original segment.", next);
            }
        }
    }
}

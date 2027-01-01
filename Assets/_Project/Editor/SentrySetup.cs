using SphereCorridor.Corridor.Grid;
using UnityEditor;
using UnityEngine;

namespace SphereCorridor.Editor
{
    internal static class SentrySetup
    {
        private const string Root = "Assets/_Project/Definitions/Segments/";

        [MenuItem("Tools/Sphere Corridor/Gameplay/Install Sentry Drone")]
        private static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            var item = AssetDatabase.LoadAssetAtPath<SegmentPlaceableDefinition>(Root + "SentryDrone.asset");
            var range = AssetDatabase.LoadAssetAtPath<SegmentBlueprintDefinition>(Root + "SentryRangeGrid.asset");
            if (item == null || item.StableId != "sentry_drone" || item.Sentry == null ||
                range == null || !range.IsValid(out _))
            {
                Debug.LogError("Check SentryDrone and SentryRangeGrid before installation.");
                return;
            }

            if (item.VisualModel == null)
            {
                var model = EnvironmentModel.Load("SentryDrone", "Enemies");
                using (var serialized = new SerializedObject(item))
                {
                    serialized.FindProperty("visualModel").objectReferenceValue = model;
                    serialized.ApplyModifiedProperties();
                }
                AssetDatabase.SaveAssetIfDirty(item);
            }

            Selection.activeObject = range;
            Debug.Log($"Sentry ready. Risk {item.DifficultyCost}, minimum tier {item.MinimumTier}. " +
                "Use Place Sentry Range Ahead during Play.", range);
        }
    }
}

using System.Linq;
using IngameDebugConsole;
using SphereCorridor.CameraSystem;
using SphereCorridor.Combat;
using SphereCorridor.Corridor;
using SphereCorridor.Diagnostics;
using SphereCorridor.Foundation;
using SphereCorridor.Movement;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SphereCorridor.Editor.Build
{
    /// <summary>Only modify the transient scene Unity processes for Play or a development build.</summary>
    [BuildCallbackVersion(1)]
    public sealed class ConsoleSceneProcessor : IProcessSceneWithReport
    {
        public int callbackOrder => 100;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            bool player = BuildPipeline.isBuildingPlayer;
            bool playMode = !player && report == null && EditorApplication.isPlayingOrWillChangePlaymode;
            if (!playMode && (!player || report == null || !ConsoleBuildPolicy.Development(report.summary.options)))
            {
                return;
            }

            switch (scene.path)
            {
                case SceneIds.BootstrapPath:
                    InstallConsole(scene);
                    break;
                case SceneIds.MainMenuPath:
                    var menu = Required<FoundationMainMenu>(scene);
                    if (menu.GetComponent<ConsoleScene>() == null)
                    {
                        menu.gameObject.AddComponent<ConsoleScene>().Configure(null, null, menu);
                    }
                    break;
                case SceneIds.GameplayPath:
                    var overlay = Required<PlayerMovementDebugOverlay>(scene);
                    if (overlay.GetComponent<ConsoleScene>() == null)
                    {
                        var motor = Required<PlayerMovementMotor>(scene);
                        var stream = Required<CorridorSegmentStreamer>(scene);
                        overlay.gameObject.AddComponent<ConsoleScene>().Configure(motor, stream,
                            overlay, overlay.GetComponent<CombatDebugOverlay>(), motor.GetComponent<PlayerWeaponController>(),
                            stream, Required<OverheadFollowCamera>(scene));
                    }
                    break;
            }
        }

        private static T Required<T>(Scene scene) where T : Component
        {
            // Validate once on the editor's scene copy. The player gets serialized references.
            T[] matches = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();
            if (matches.Length != 1)
            {
                throw new BuildFailedException($"Expected one {typeof(T).Name} in {scene.path}, found {matches.Length}.");
            }
            return matches[0];
        }

        private static void InstallConsole(Scene scene)
        {
            if (scene.GetRootGameObjects().Any(root => root.GetComponent<DevelopmentConsole>() != null))
            {
                return;
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ConsoleBuildPolicy.PrefabPath);
            if (!ConsoleResources.Ready || prefab == null)
            {
                throw new BuildFailedException("Console prefab or TMP resources missing. Check Package Manager and Tools > Sphere Corridor > Diagnostics > Check Console Resources.");
            }

            GameObject root = Object.Instantiate(prefab, new InstantiateParameters { scene = scene });
            root.name = "Development Console";
            var manager = root.GetComponent<DebugLogManager>();
            using (var settings = new SerializedObject(manager))
            {
                settings.FindProperty("singleton").boolValue = true;
                settings.FindProperty("startMinimized").boolValue = true;
                settings.FindProperty("popupVisibility").intValue = (int)PopupVisibility.Never;
                settings.FindProperty("toggleWithKey").boolValue = false;
                settings.FindProperty("maxLogCount").intValue = 1000;
                settings.FindProperty("queuedLogLimit").intValue = 0;
                settings.FindProperty("captureLogTimestamps").boolValue = true;
                settings.FindProperty("enableSearchbar").boolValue = true;
                settings.ApplyModifiedPropertiesWithoutUndo();
            }
            root.AddComponent<DevelopmentConsole>();
        }
    }
}

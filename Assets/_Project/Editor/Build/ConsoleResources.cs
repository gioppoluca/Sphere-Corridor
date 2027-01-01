using System.IO;
using SphereCorridor.Foundation;
using TMPro;
using UnityEditor;

namespace SphereCorridor.Editor.Build
{
    /// <summary>The unmodified console prefab references Unity's standard LiberationSans SDF.</summary>
    internal static class ConsoleResources
    {
        private const string Font = "8f586378b4e144a9851e7b34d9b748ee";
        private const string Settings = "3f5b5dff67a942289a9defa416b206f3";
        private const string Folder = "f54d1bd14bd3ca042bd867b519fee8cc";
        private const string Attempted = "SphereCorridor.Diagnostics.TmpImport";

        internal static bool Ready =>
            !string.IsNullOrEmpty(AssetDatabase.GUIDToAssetPath(Font)) &&
            !string.IsNullOrEmpty(AssetDatabase.GUIDToAssetPath(Settings));

        [InitializeOnLoadMethod]
        private static void Schedule()
        {
            EditorApplication.delayCall += ImportIfMissing;
        }

        [MenuItem("Tools/Sphere Corridor/Diagnostics/Check Console Resources")]
        private static void ImportIfMissing()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                Schedule();
                return;
            }

            if (EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer || Ready)
            {
                return;
            }

            // Do not touch partial imports, relocated files or existing custom settings.
            if (Directory.Exists("Assets/TextMesh Pro") ||
                !string.IsNullOrEmpty(AssetDatabase.GUIDToAssetPath(Folder)) ||
                !string.IsNullOrEmpty(AssetDatabase.GUIDToAssetPath(Font)) ||
                AssetDatabase.FindAssets("t:TMP_Settings", new[] { "Assets" }).Length > 0 ||
                SessionState.GetBool(Attempted, false))
            {
                AppLog.Warning("Diagnostics", "Check existing TMP assets. Use Window > TextMeshPro > Import TMP Essential Resources to resolve missing defaults.");
                return;
            }

            SessionState.SetBool(Attempted, true);
            AppLog.Info("Diagnostics", "Importing TMP Essential Resources from the installed uGUI package.");
            TMP_PackageResourceImporter.ImportResources(true, false, false);
        }
    }
}

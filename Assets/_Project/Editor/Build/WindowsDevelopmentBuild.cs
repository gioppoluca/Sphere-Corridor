using System.IO;
using System.Linq;
using SphereCorridor.Foundation;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace SphereCorridor.Editor.Build
{
    /// <summary>Separate output directories and clean scene processing across configurations.</summary>
    public static class WindowsDevelopmentBuild
    {
        [MenuItem("Tools/Sphere Corridor/Build/Windows Development")]
        public static void Build()
        {
            BuildWindows(true);
        }

        [MenuItem("Tools/Sphere Corridor/Build/Windows Release")]
        public static void BuildRelease()
        {
            BuildWindows(false);
        }

        private static void BuildWindows(bool development)
        {
            if (!M0ProjectSetup.ValidateFoundation(logSuccess: false))
            {
                throw new BuildFailedException("Foundation validation failed.");
            }

            string directory = development ? "Builds/WindowsDevelopment" : "Builds/WindowsRelease";
            Directory.CreateDirectory(directory);
            BuildOptions flags = BuildOptions.CleanBuildCache | BuildOptions.DetailedBuildReport;
            if (development)
            {
                flags |= BuildOptions.Development | BuildOptions.AllowDebugging;
            }

            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                locationPathName = directory + "/SphereCorridor.exe",
                target = BuildTarget.StandaloneWindows64,
                options = flags
            };

            AppLog.Info("Build", $"Starting Windows x64 build at '{options.locationPathName}'.");
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            if (summary.result != BuildResult.Succeeded)
            {
                throw new BuildFailedException($"Build {summary.result}. Errors {summary.totalErrors}, warnings {summary.totalWarnings}.");
            }

            if (development)
            {
                File.Copy("Docs/ThirdParty/IngameDebugConsole-LICENSE.txt", directory + "/IngameDebugConsole-LICENSE.txt", true);
            }
            AppLog.Info("Build", $"Build succeeded in {summary.totalTime.TotalSeconds:F1}s, {summary.totalSize / (1024f * 1024f):F1} MiB.");
        }
    }
}

using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace SphereCorridor.Editor.Build
{
    /// <summary>Filter both managed assemblies before Unity links a non-development player.</summary>
    public sealed class ConsoleBuildPolicy : IFilterBuildAssemblies, IPostprocessBuildWithReport
    {
        public const string PackageRoot = "Packages/com.yasirkula.ingamedebugconsole/";
        public const string PrefabPath = PackageRoot + "Plugins/IngameDebugConsole/IngameDebugConsole.prefab";
        public int callbackOrder => 1000;

        public static bool Development(BuildOptions options) => (options & BuildOptions.Development) != 0;

        private static bool IsConsoleDll(string path)
        {
            string file = Path.GetFileName(path.Replace('\\', '/'));
            return string.Equals(file, "IngameDebugConsole.Runtime.dll", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(file, "SphereCorridor.Diagnostics.dll", StringComparison.OrdinalIgnoreCase);
        }

        public string[] OnFilterAssemblies(BuildOptions buildOptions, string[] assemblies)
        {
            return Development(buildOptions) ? assemblies : assemblies.Where(path => !IsConsoleDll(path)).ToArray();
        }

        private static bool IsConsoleAsset(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return false;
            }
            string asset = path.Replace('\\', '/');
            return asset.StartsWith(PackageRoot, StringComparison.OrdinalIgnoreCase) ||
                   asset.StartsWith("Assets/_Project/Diagnostics/", StringComparison.OrdinalIgnoreCase) ||
                   asset.IndexOf("/Plugins/IngameDebugConsole/", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public void OnPostprocessBuild(BuildReport report)
        {
            if (Development(report.summary.options))
            {
                return;
            }

            bool included = report.GetFiles().Any(file => IsConsoleDll(file.path)) ||
                report.packedAssets.SelectMany(pack => pack.contents).Any(asset => IsConsoleAsset(asset.sourceAssetPath));
            if (included)
            {
                throw new BuildFailedException("Release contains development console files. Do not distribute this build.");
            }
        }
    }
}

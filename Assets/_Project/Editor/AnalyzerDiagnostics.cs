using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Linq;
using SphereCorridor.Foundation;
using UnityEditor;
using UnityEditor.Compilation;

namespace SphereCorridor.Editor
{
    /// <summary>Report analyzer references without modifying generated projects or installing DLLs.</summary>
    internal static class AnalyzerDiagnostics
    {
        private const string Analyzer = "Microsoft.Unity.Analyzers.dll";

        [MenuItem("Tools/Sphere Corridor/Diagnostics/Check Code Analyzers")]
        private static void Report()
        {
            var report = new StringBuilder("Microsoft.Unity.Analyzers — configured references");
            foreach (Assembly assembly in CompilationPipeline.GetAssemblies(AssembliesType.Editor)
                         .Where(item => item.name.StartsWith("SphereCorridor.", StringComparison.Ordinal)))
            {
                string project = assembly.name + ".csproj";
                string ide = "project file not generated";
                if (File.Exists(project))
                {
                    string[] paths = XDocument.Load(project).Descendants()
                        .Where(node => node.Name.LocalName == "Analyzer")
                        .Select(node => (string)node.Attribute("Include")).ToArray();
                    ide = Describe(paths);
                }

                report.AppendLine().Append(assembly.name).Append(" | Visual Studio project: ").Append(ide)
                    .Append(" | Unity compiler: ").Append(Describe(assembly.compilerOptions.RoslynAnalyzerDllPaths));
            }
            AppLog.Info("Diagnostics", report.ToString());
        }

        private static string Describe(string[] paths)
        {
            string[] matches = (paths ?? Array.Empty<string>()).Where(path =>
                string.Equals(Path.GetFileName(path), Analyzer, StringComparison.OrdinalIgnoreCase)).ToArray();
            if (matches.Length == 0)
            {
                return "no reference";
            }

            return string.Join(", ", matches.Select(path => File.Exists(path) ? path : $"unresolved ({path})"));
        }
    }
}

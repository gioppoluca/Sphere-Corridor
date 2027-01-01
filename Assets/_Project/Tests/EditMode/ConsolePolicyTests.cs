using NUnit.Framework;
using SphereCorridor.Diagnostics;
using SphereCorridor.Editor.Build;
using UnityEditor;
using UnityEngine;

namespace SphereCorridor.Tests.EditMode
{
    public sealed class ConsolePolicyTests
    {
        private static readonly string[] Assemblies =
        {
            "Managed/SphereCorridor.Runtime.dll",
            "Managed/SphereCorridor.Diagnostics.dll",
            @"Managed\IngameDebugConsole.Runtime.dll",
            "Managed/Unity.InputSystem.dll"
        };

        [Test]
        public void ReleaseDropsOnlyConsoleAssemblies()
        {
            var filter = new ConsoleBuildPolicy();
            string[] result = filter.OnFilterAssemblies(BuildOptions.CleanBuildCache, Assemblies);
            Assert.That(result, Is.EqualTo(new[] { Assemblies[0], Assemblies[3] }));
        }

        [Test]
        public void DevelopmentKeepsConsoleWithOtherFlags()
        {
            var filter = new ConsoleBuildPolicy();
            Assert.That(filter.OnFilterAssemblies(BuildOptions.Development | BuildOptions.AllowDebugging,
                Assemblies), Is.EqualTo(Assemblies));
        }

        [Test]
        public void NoSessionCommandsHandleMainMenu()
        {
            var commands = new ConsoleCommands();
            Assert.That(commands.RunInfo(), Does.Contain("No active run"));
            Assert.That(commands.RunPlan(), Does.Contain("No active run"));
            Assert.That(commands.CorridorStatus(), Does.Contain("No active run"));
            Assert.That(commands.PlayerStatus(), Does.Contain("No active run"));
            Assert.That(commands.CombatStatus(), Does.Contain("No active run"));
            Assert.That(commands.InputStatus(), Does.StartWith("Devices"));
        }

        [Test]
        public void ConsolePrefabAndDefaultFontResolve()
        {
            Assert.That(AssetDatabase.LoadAssetAtPath<GameObject>(ConsoleBuildPolicy.PrefabPath), Is.Not.Null);
            Assert.That(AssetDatabase.GUIDToAssetPath("8f586378b4e144a9851e7b34d9b748ee"), Is.Not.Empty);
        }
    }
}

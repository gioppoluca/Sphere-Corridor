using System.IO;
using SphereCorridor.Corridor;
using SphereCorridor.Foundation;
using SphereCorridor.Movement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SphereCorridor.Editor
{
    /// <summary>
    /// Adds a finite run definition to the generated M2.1 laboratory automatically.
    /// Runtime planning stays in the Runtime assembly; this Editor class only creates
    /// the development asset and connects it to the generated scene.
    /// </summary>
    public static class M22FiniteRunSetup
    {
        private const int CurrentRevision = 6;
        private const int DevelopmentSeed = 2201;
        private const int DevelopmentSegmentCount = 10;
        private const string LogSubsystem = "M2.2Setup";
        private const string RunDefinitionsDirectory = "Assets/_Project/Definitions/Generation";
        private const string RunDefinitionPath = RunDefinitionsDirectory + "/StandardRun.asset";
        private const string SegmentDefinitionPath = GameplaySetup.CombatPath;

        public static void ApplyFiniteRunSetup()
        {
            M21GridSegmentSetup.ApplyGridSegmentSetup();
            BootstrapPlayModeSetup.Configure();
            Directory.CreateDirectory(RunDefinitionsDirectory);
            AssetDatabase.Refresh();

            Scene gameplayScene = EditorSceneManager.OpenScene(SceneIds.GameplayPath, OpenSceneMode.Single);
            GameObject labRoot = GameplaySetup.FindLevel(gameplayScene);
            if (labRoot == null)
            {
                AppLog.Error(LogSubsystem, "The generated movement/combat laboratory root was not found.");
                return;
            }

            MovementLabRevision revision = labRoot.GetComponent<MovementLabRevision>();
            if (revision != null && revision.Revision >= CurrentRevision)
            {
                AppLog.Info(LogSubsystem, "M2.2 finite run setup is already current.", labRoot);
                return;
            }

            CorridorRunDefinition run = EnsureAsset<CorridorRunDefinition>(RunDefinitionPath);
            run.Configure(
                DevelopmentSeed,
                runGeneratorVersion: 1,
                runContentVersion: 1,
                plannedSegmentCount: DevelopmentSegmentCount,
                tier: 0,
                repeatPlannedSequence: true);

            CorridorSegmentDefinition segment =
                AssetDatabase.LoadAssetAtPath<CorridorSegmentDefinition>(SegmentDefinitionPath);
            if (segment == null)
            {
                AppLog.Error(LogSubsystem, "Combat gap segment definition is missing.", run);
                return;
            }

            if (!CorridorRunPlanner.TryCreatePlan(
                    run,
                    new[] { segment },
                    out CorridorRunPlan previewPlan,
                    out string planReason))
            {
                AppLog.Error(LogSubsystem, $"Cannot create the M2.2 development plan: {planReason}", run);
                return;
            }

            CorridorSegmentStreamer streamer = labRoot.GetComponentInChildren<CorridorSegmentStreamer>(true);
            if (streamer == null)
            {
                AppLog.Error(LogSubsystem, "The generated corridor streamer was not found.", labRoot);
                return;
            }

            // M2.3 assigns the run and its catalog together. M2.2 creates only the
            // finite run asset because a one-type array is no longer scene data.
            EditorUtility.SetDirty(run);
            EditorUtility.SetDirty(streamer);

            if (revision == null)
            {
                revision = labRoot.AddComponent<MovementLabRevision>();
            }
            revision.Configure(CurrentRevision);

            EditorSceneManager.MarkSceneDirty(gameplayScene);
            EditorSceneManager.SaveScene(gameplayScene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeObject = run;
            AppLog.Info(
                LogSubsystem,
                $"M2.2.2 created automatically: seed {previewPlan.Seed} selected " +
                $"{previewPlan.SegmentCount} finite entries; development looping is enabled.",
                run);
        }

        /// <summary>
        /// Rebuilds the lightweight plan and checks that the generated scene points to
        /// the same run asset. This command is optional recovery evidence, not setup.
        /// </summary>
        public static void ValidateFiniteRunSetup()
        {
            bool valid = true;
            CorridorRunDefinition run =
                AssetDatabase.LoadAssetAtPath<CorridorRunDefinition>(RunDefinitionPath);
            CorridorSegmentDefinition segment =
                AssetDatabase.LoadAssetAtPath<CorridorSegmentDefinition>(SegmentDefinitionPath);
            CorridorRunPlan plan = null;

            if (run == null)
            {
                AppLog.Error(LogSubsystem, "Finite run validation failed: run definition is missing.");
                valid = false;
            }
            else if (segment == null)
            {
                AppLog.Error(LogSubsystem, "Finite run validation failed: combat gap segment is missing.");
                valid = false;
            }
            else if (!CorridorRunPlanner.TryCreatePlan(
                         run,
                         new[] { segment },
                         out plan,
                         out string reason))
            {
                AppLog.Error(LogSubsystem, $"Finite run validation failed: {reason}");
                valid = false;
            }
            else if (plan.SegmentCount != run.SegmentCount)
            {
                AppLog.Error(LogSubsystem, "The generated plan length does not match the run definition.", run);
                valid = false;
            }

            EditorSceneManager.OpenScene(SceneIds.GameplayPath, OpenSceneMode.Single);
            CorridorSegmentStreamer streamer = Object.FindAnyObjectByType<CorridorSegmentStreamer>();
            if (streamer == null || streamer.RunDefinition != run)
            {
                AppLog.Error(LogSubsystem, "Gameplay streamer is not connected to the finite run asset.");
                valid = false;
            }

            if (valid)
            {
                AppLog.Info(LogSubsystem, "M2.2 finite run validation passed.", run);
            }
        }

        /// <summary>
        /// Returns the existing asset or creates it once at the stable project path.
        /// Stable paths preserve Unity references and make Git changes predictable.
        /// </summary>
        private static T EnsureAsset<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
            {
                return asset;
            }

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            AppLog.Info(LogSubsystem, $"Created finite-run definition '{path}'.", asset);
            return asset;
        }
    }
}

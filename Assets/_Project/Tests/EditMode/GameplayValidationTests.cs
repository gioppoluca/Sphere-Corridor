using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SaintsField.Editor.AutoValidator;
using SphereCorridor.Combat;
using SphereCorridor.Corridor;
using SphereCorridor.Foundation;
using SphereCorridor.Movement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SphereCorridor.Tests.EditMode
{
    /// <summary>Exercise the installed validator, including its actual field discovery and callbacks.</summary>
    public sealed class GameplayValidationTests
    {
        private const string ProfilePath = "Assets/_Project/Editor/GameplayValidation.asset";

        [Test]
        public void ProjectProfileCoversBuildScenesDefinitionsAndPrefabs()
        {
            var profile = AssetDatabase.LoadAssetAtPath<AutoValidatorTargets>(ProfilePath);
            Assert.That(profile, Is.Not.Null);
            Assert.That(profile.includeBuildScenes, Is.True);
            Assert.That(profile.folderSearches.Any(folder => folder.path == "Assets/_Project/Definitions" &&
                folder.searchPattern == "*.asset" && folder.searchOption == SearchOption.AllDirectories), Is.True);
            Assert.That(profile.folderSearches.Any(folder => folder.path == "Assets/_Project/Prefabs" &&
                folder.searchPattern == "*.prefab" && folder.searchOption == SearchOption.AllDirectories), Is.True);
        }

        [Test]
        public void ShippedScenesAndAssetsPassAutoValidator()
        {
            var failures = SaintsValidator.ValidateByConfig(ProfilePath)
                .SelectMany(result => Describe(result, string.Empty)).ToArray();
            Assert.That(failures, Is.Empty, string.Join("\n", failures));
        }

        [Test]
        public void MotorReportsBothMissingFieldsAndClearsAfterRepair()
        {
            Scene preview = EditorSceneManager.OpenPreviewScene(SceneIds.GameplayPath);
            try
            {
                var motor = FindComponent<PlayerMovementMotor>(preview);
                Assert.That(Validate(motor), Is.Empty);
                Object definition = ReplaceReference(motor, "definition", null);
                Object body = ReplaceReference(motor, "body", null);
                Assert.That(Validate(motor).Keys, Is.EquivalentTo(new[] { "definition", "body" }));
                ReplaceReference(motor, "definition", definition);
                ReplaceReference(motor, "body", body);
                Assert.That(Validate(motor), Is.Empty);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        [Test]
        public void StreamerReportsMissingAndInvalidCatalogSeparately()
        {
            Scene preview = EditorSceneManager.OpenPreviewScene(SceneIds.GameplayPath);
            var empty = ScriptableObject.CreateInstance<CorridorSegmentCatalog>();
            try
            {
                var streamer = FindComponent<CorridorSegmentStreamer>(preview);
                Object catalog = ReplaceReference(streamer, "segmentCatalog", null);
                Assert.That(Validate(streamer).Keys, Is.EquivalentTo(new[] { "segmentCatalog" }));
                ReplaceReference(streamer, "segmentCatalog", empty);
                Assert.That(empty.IsValid(out string reason), Is.False);
                Assert.That(Validate(streamer)["segmentCatalog"], Is.EqualTo(reason));
                ReplaceReference(streamer, "segmentCatalog", catalog);
                Assert.That(Validate(streamer), Is.Empty);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
                Object.DestroyImmediate(empty);
            }
        }

        [Test]
        public void WeaponRejectsAnAssignedComponentWithoutFactoryContract()
        {
            Scene preview = EditorSceneManager.OpenPreviewScene(SceneIds.GameplayPath);
            try
            {
                var weapon = FindComponent<PlayerWeaponController>(preview);
                Object original = ReplaceReference(weapon, "projectileFactory", FindComponent<PlayerMovementMotor>(preview));
                Assert.That(Validate(weapon)["projectileFactory"], Does.Contain(nameof(IProjectileFactory)));
                ReplaceReference(weapon, "projectileFactory", original);
                Assert.That(Validate(weapon), Is.Empty);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        [Test]
        public void ProjectilePoolReportsMissingPrefabAndExcessPrewarm()
        {
            Scene preview = EditorSceneManager.OpenPreviewScene(SceneIds.GameplayPath);
            try
            {
                var factory = FindComponent<ProjectilePoolFactory>(preview);
                Assert.That(Validate(factory), Is.Empty);
                Object prefab = ReplaceReference(factory, "projectilePrefab", null);
                Assert.That(Validate(factory).Keys, Is.EquivalentTo(new[] { "projectilePrefab" }));
                ReplaceReference(factory, "projectilePrefab", prefab);
                using var settings = new SerializedObject(factory);
                settings.FindProperty("prewarmCount").intValue = 33;
                settings.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(Validate(factory)["maximumRetained"], Does.Contain("Prewarm"));
                settings.Update();
                settings.FindProperty("prewarmCount").intValue = 12;
                settings.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(Validate(factory), Is.Empty);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        [Test]
        public void SegmentReportsTheExistingRuleWithoutEditingTheShippedAsset()
        {
            var source = AssetDatabase.LoadAssetAtPath<CorridorSegmentDefinition>(
                "Assets/_Project/Definitions/Segments/ClearStraightSegment.asset");
            var copy = Object.Instantiate(source);
            try
            {
                Assert.That(Validate(copy), Is.Empty);
                using var serialized = new SerializedObject(copy);
                serialized.FindProperty("minimumAppearances").intValue = 3;
                serialized.FindProperty("maximumAppearances").intValue = 2;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(copy.IsValid(out string reason), Is.False);
                Assert.That(Validate(copy)["segmentId"], Is.EqualTo(reason));
                serialized.Update();
                serialized.FindProperty("maximumAppearances").intValue = 3;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(Validate(copy), Is.Empty);
            }
            finally
            {
                Object.DestroyImmediate(copy);
            }
        }

        private static T FindComponent<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).Single();

        private static Object ReplaceReference(Object owner, string field, Object value)
        {
            using var serialized = new SerializedObject(owner);
            SerializedProperty property = serialized.FindProperty(field);
            Object previous = property.objectReferenceValue;
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return previous;
        }

        private static Dictionary<string, string> Validate(Object owner)
        {
            using var serialized = new SerializedObject(owner);
            var findings = new Dictionary<string, string>();
            var validator = new Validator(serialized, Entrance.ValidatedHashSet());
            validator.OnResultEvent.AddListener((target, check) =>
            {
                Assert.That(check.executeErrorMessage, Is.Null.Or.Empty, check.executeErrorMessage);
                findings.Add(target.PropertyPath, check.validateMessage);
            });
            var scan = validator.Run();
            while (scan.MoveNext())
            {
                // Consume each incremental check synchronously in EditMode.
            }

            return findings;
        }

        private static IEnumerable<string> Describe(ValidationResult result, string parent)
        {
            string path = $"{parent}/{result.name}.{result.target}";
            foreach (ValidationCheck check in result.validate)
            {
                yield return $"{path} {check.executeErrorMessage} {check.validateMessage}";
            }

            foreach (ValidationResult child in result.subResults)
            {
                foreach (string message in Describe(child, path))
                {
                    yield return message;
                }
            }
        }
    }
}

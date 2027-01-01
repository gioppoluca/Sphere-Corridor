using System.IO;
using System.Linq;
using NUnit.Framework;
using SphereCorridor.Foundation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.InputSystem;

namespace SphereCorridor.Tests.EditMode
{
    /// <summary>
    /// Protects the structural assumptions required before gameplay development begins.
    /// These fast EditMode tests identify missing assets before a player build is attempted.
    /// </summary>
    public sealed class ProjectFoundationTests
    {
        private const string InputActionsPath = "Assets/_Project/Input/SphereCorridorInputActions.inputactions";
        private const string VersionControlSettingsPath = "ProjectSettings/VersionControlSettings.asset";

        /// <summary>
        /// Verifies that each application-flow scene exists as a Unity scene asset.
        /// </summary>
        [Test]
        public void RequiredScenesExist()
        {
            foreach (string scenePath in SceneIds.GetBuildScenePaths())
            {
                SceneAsset scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath);
                Assert.That(scene, Is.Not.Null, $"Required scene is missing: {scenePath}");
            }

            AppLog.Development("Tests", "Required scene assets exist.");
        }

        /// <summary>
        /// Verifies the exact enabled scene order because standalone players start at index zero.
        /// </summary>
        [Test]
        public void BuildScenesUseCanonicalOrder()
        {
            string[] actualPaths = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();

            string[] canonicalPaths = SceneIds.GetBuildScenePaths();
            Assert.That(actualPaths.Take(canonicalPaths.Length), Is.EqualTo(canonicalPaths));
            AppLog.Development("Tests", "Build scene order is canonical.");
        }

        /// <summary>
        /// Verifies that pressing Play while authoring Gameplay still enters through
        /// the application Bootstrap and therefore displays the Main Menu first.
        /// </summary>
        [Test]
        public void EditorPlayModeStartsFromBootstrap()
        {
            string playStartPath = AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene);

            Assert.That(playStartPath, Is.EqualTo(SceneIds.BootstrapPath));
            AppLog.Development("Tests", "Editor Play Mode start scene is Bootstrap.");
        }

        /// <summary>
        /// Verifies the project input contract needed by M1 movement and later UI work.
        /// </summary>
        [Test]
        public void InputActionsContainRequiredMapsAndActions()
        {
            InputActionAsset inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            Assert.That(inputAsset, Is.Not.Null, $"Input action asset is missing: {InputActionsPath}");

            Assert.That(inputAsset.FindAction("Player/MoveHorizontal"), Is.Not.Null);
            Assert.That(inputAsset.FindAction("Player/MoveLateral"), Is.Not.Null);
            Assert.That(inputAsset.FindAction("Player/Jump"), Is.Not.Null);
            Assert.That(inputAsset.FindAction("Player/Fire"), Is.Not.Null);
            Assert.That(inputAsset.FindAction("Player/Interact"), Is.Not.Null);
            Assert.That(inputAsset.FindAction("Player/Pause"), Is.Not.Null);
            Assert.That(inputAsset.FindActionMap("UI"), Is.Not.Null);

            AppLog.Development("Tests", "Required input maps and actions exist.");
        }

        /// <summary>
        /// Protects the intended keyboard and Xbox-style controller layout. Testing
        /// binding paths here catches accidental Input Actions editor changes without
        /// coupling gameplay code to a particular device.
        /// </summary>
        [Test]
        public void PlayerActionsContainKeyboardAndGamepadBindings()
        {
            InputActionAsset inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            Assert.That(inputAsset, Is.Not.Null, $"Input action asset is missing: {InputActionsPath}");

            AssertBinding(inputAsset, "Player/MoveHorizontal", "<Keyboard>/leftArrow");
            AssertBinding(inputAsset, "Player/MoveHorizontal", "<Keyboard>/rightArrow");
            AssertCompositePart(inputAsset, "Player/MoveHorizontal", "<Keyboard>/leftArrow", "negative");
            AssertCompositePart(inputAsset, "Player/MoveHorizontal", "<Keyboard>/rightArrow", "positive");
            AssertBinding(inputAsset, "Player/MoveHorizontal", "<Gamepad>/leftStick/x");
            AssertBindingExcludesProcessor(inputAsset, "Player/MoveHorizontal", "<Gamepad>/leftStick/x", "invert");
            AssertBinding(inputAsset, "Player/MoveHorizontal", "<Gamepad>/dpad/left");
            AssertBinding(inputAsset, "Player/MoveHorizontal", "<Gamepad>/dpad/right");
            AssertCompositePart(inputAsset, "Player/MoveHorizontal", "<Gamepad>/dpad/left", "negative");
            AssertCompositePart(inputAsset, "Player/MoveHorizontal", "<Gamepad>/dpad/right", "positive");
            AssertBinding(inputAsset, "Player/MoveLateral", "<Keyboard>/upArrow");
            AssertBinding(inputAsset, "Player/MoveLateral", "<Keyboard>/downArrow");
            AssertCompositePart(inputAsset, "Player/MoveLateral", "<Keyboard>/upArrow", "positive");
            AssertCompositePart(inputAsset, "Player/MoveLateral", "<Keyboard>/downArrow", "negative");
            AssertBinding(inputAsset, "Player/MoveLateral", "<Gamepad>/leftStick/y");
            AssertBinding(inputAsset, "Player/MoveLateral", "<Gamepad>/dpad/up");
            AssertBinding(inputAsset, "Player/MoveLateral", "<Gamepad>/dpad/down");
            AssertCompositePart(inputAsset, "Player/MoveLateral", "<Gamepad>/dpad/up", "positive");
            AssertCompositePart(inputAsset, "Player/MoveLateral", "<Gamepad>/dpad/down", "negative");
            AssertBinding(inputAsset, "Player/Jump", "<Gamepad>/buttonSouth");
            AssertBinding(inputAsset, "Player/Fire", "<Gamepad>/buttonWest");
            AssertBinding(inputAsset, "Player/Fire", "<Gamepad>/rightShoulder");

            AppLog.Development("Tests", "Keyboard and gamepad bindings are present.");
        }

        /// <summary>
        /// Gives binding-test failures the missing action and control path instead of
        /// a generic collection mismatch, shortening diagnosis in Unity's Test Runner.
        /// </summary>
        private static void AssertBinding(InputActionAsset inputAsset, string actionPath, string controlPath)
        {
            InputAction action = inputAsset.FindAction(actionPath, throwIfNotFound: false);
            Assert.That(action, Is.Not.Null, $"Input action is missing: {actionPath}");
            Assert.That(
                action.bindings.Any(binding => binding.path == controlPath),
                Is.True,
                $"Action '{actionPath}' is missing binding '{controlPath}'.");
        }

        /// <summary>
        /// Checks the sign assigned inside a 1D composite. This proves, for example,
        /// that Right is forward rather than merely proving the Right Arrow is present.
        /// </summary>
        private static void AssertCompositePart(
            InputActionAsset inputAsset,
            string actionPath,
            string controlPath,
            string expectedPartName)
        {
            InputAction action = inputAsset.FindAction(actionPath, throwIfNotFound: false);
            Assert.That(action, Is.Not.Null, $"Input action is missing: {actionPath}");
            Assert.That(
                action.bindings.Any(binding =>
                    binding.path == controlPath &&
                    binding.isPartOfComposite &&
                    binding.name == expectedPartName),
                Is.True,
                $"Binding '{controlPath}' must be the '{expectedPartName}' composite part.");
        }

        /// <summary>
        /// Protects natural stick direction by rejecting a processor that would flip
        /// physical Right into negative brake input.
        /// </summary>
        private static void AssertBindingExcludesProcessor(
            InputActionAsset inputAsset,
            string actionPath,
            string controlPath,
            string excludedProcessor)
        {
            InputAction action = inputAsset.FindAction(actionPath, throwIfNotFound: false);
            Assert.That(action, Is.Not.Null, $"Input action is missing: {actionPath}");
            Assert.That(
                action.bindings.Any(binding =>
                    binding.path == controlPath &&
                    !binding.processors.Contains(excludedProcessor)),
                Is.True,
                $"Binding '{controlPath}' must not use processor '{excludedProcessor}'.");
        }

        /// <summary>
        /// Verifies text serialization so Git can inspect scenes, prefabs, and project assets.
        /// </summary>
        [Test]
        public void ProjectUsesForceTextSerialization()
        {
            Assert.That(EditorSettings.serializationMode, Is.EqualTo(SerializationMode.ForceText));
            AppLog.Development("Tests", "Force Text serialization is enabled.");
        }

        /// <summary>
        /// Verifies that Unity writes visible meta files carrying stable asset identifiers.
        /// </summary>
        [Test]
        public void ProjectUsesVisibleMetaFiles()
        {
            Assert.That(File.Exists(VersionControlSettingsPath), Is.True);

            string settings = File.ReadAllText(VersionControlSettingsPath);
            Assert.That(settings, Does.Contain("m_Mode: Visible Meta Files"));
            AppLog.Development("Tests", "Visible Meta Files mode is enabled.");
        }
    }
}

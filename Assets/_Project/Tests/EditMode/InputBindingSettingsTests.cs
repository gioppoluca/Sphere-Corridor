using NUnit.Framework;
using SphereCorridor.Movement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SphereCorridor.Tests.EditMode
{
    public sealed class InputBindingSettingsTests : InputTestFixture
    {
        private string key;
        private SphereCorridorInputActions controls;
        private InputBindingSettings bindings;
        private Keyboard keyboard;

        public override void Setup()
        {
            base.Setup();
            key = "SphereCorridor.Tests." + System.Guid.NewGuid().ToString("N");
            keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Gamepad>();
            Open();
        }

        private void Open()
        {
            controls = new SphereCorridorInputActions();
            bindings = new InputBindingSettings(controls.Player.Get(), key);
            controls.Player.Enable();
        }

        private void Close()
        {
            controls.Disable();
            Object.DestroyImmediate(controls.asset);
            controls = null;
        }

        public override void TearDown()
        {
            if (controls != null) Close();
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
            base.TearDown();
        }

        [Test]
        public void RemapChangesInputAndSurvivesFreshInstanceUntilReset()
        {
            InputAction jump = controls.Player.Jump;
            int index = jump.GetBindingIndex(group: "Keyboard&Mouse");
            Assert.That(bindings.TryApply(jump, index, "<Keyboard>/enter"), Is.True);
            Assert.That(jump.bindings[index].path, Is.EqualTo("<Keyboard>/space"));
            Press(keyboard.spaceKey);
            Assert.That(jump.IsPressed(), Is.False);
            Release(keyboard.spaceKey);
            Press(keyboard.enterKey);
            Assert.That(jump.IsPressed(), Is.True);
            Release(keyboard.enterKey);

            Close();
            Open();
            Assert.That(controls.Player.Jump.bindings[index].effectivePath, Is.EqualTo("<Keyboard>/enter"));
            bindings.RestoreDefaults();
            Assert.That(controls.Player.Jump.bindings[index].effectivePath, Is.EqualTo("<Keyboard>/space"));
            Close();
            Open();
            Press(keyboard.spaceKey);
            Assert.That(controls.Player.Jump.IsPressed(), Is.True);
        }

        [Test]
        public void IncompletePreferencesKeepDefaultJump()
        {
            Close();
            PlayerPrefs.SetString(key, "{}");
            Open();
            Press(keyboard.spaceKey);
            Assert.That(controls.Player.Jump.IsPressed(), Is.True);
        }

        [Test]
        public void RejectsConflictsWrongDeviceAndCompositeRootWithoutSaving()
        {
            var jump = controls.Player.Jump;
            int index = jump.GetBindingIndex(group: "Keyboard&Mouse");
            Assert.That(bindings.TryApply(jump, index, "<Keyboard>/w"), Is.False);
            Assert.That(bindings.TryApply(jump, index, "<Gamepad>/buttonNorth"), Is.False);
            Assert.That(bindings.TryApply(controls.Player.MoveHorizontal, 0, "<Keyboard>/f"), Is.False);
            Assert.That(PlayerPrefs.HasKey(key), Is.False);
        }

        [Test]
        public void RemappingOneCompositePartPreservesItsSignAndAlternate()
        {
            var axis = controls.Player.MoveHorizontal;
            int index = axis.GetBindingIndex(path: "<Keyboard>/s");
            Assert.That(bindings.TryApply(axis, index, "<Keyboard>/f"), Is.True);
            Press(keyboard.fKey);
            Assert.That(axis.ReadValue<float>(), Is.EqualTo(-1f));
            Release(keyboard.fKey);
            Press(keyboard.leftArrowKey);
            Assert.That(axis.ReadValue<float>(), Is.EqualTo(-1f));
        }
    }
}

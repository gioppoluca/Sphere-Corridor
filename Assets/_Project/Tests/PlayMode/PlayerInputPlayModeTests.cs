using System.Collections;
using NUnit.Framework;
using SphereCorridor.Movement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace SphereCorridor.Tests.PlayMode
{
    public sealed class PlayerInputPlayModeTests : InputTestFixture
    {
        private string key;
        private GameObject player;
        private GameObject floor;
        private PlayerMovementDefinition definition;
        private PlayerInputReader reader;
        private Keyboard keyboard;
        private Gamepad pad;

        public override void Setup()
        {
            base.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>();
            pad = InputSystem.AddDevice<Gamepad>();
            key = "SphereCorridor.PlayMode." + System.Guid.NewGuid().ToString("N");
            player = new GameObject("Input test");
            player.SetActive(false);
            reader = player.AddComponent<PlayerInputReader>();
            reader.SetPreferencesKey(key);
        }

        public override void TearDown()
        {
            if (player != null) Object.DestroyImmediate(player);
            if (floor != null) Object.DestroyImmediate(floor);
            if (definition != null) Object.DestroyImmediate(definition);
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator DockUsesTheBoundInteractionAndCannotReplayFromPause()
        {
            player.SetActive(true);
            Press(keyboard.eKey);
            Assert.IsTrue(reader.ConsumeInteractPressed());
            Assert.IsFalse(reader.ConsumeInteractPressed());
            reader.SetSuspended(true);
            reader.SetSuspended(false);
            yield return null;
            Assert.IsFalse(reader.ConsumeInteractPressed());
            Release(keyboard.eKey);
            yield return null;
            Press(pad.buttonEast);
            Assert.IsTrue(reader.ConsumeInteractPressed());
            Assert.IsTrue(reader.Prompts.UsingGamepad);
            Assert.IsNotEmpty(reader.Prompts.Interact);
            Release(pad.buttonEast);
        }

        [UnityTest]
        public IEnumerator ModalInputDiscardsEdgesAndWaitsForRelease()
        {
            player.SetActive(true);
            Press(keyboard.spaceKey);
            Press(pad.rightShoulder);
            reader.SetSuspended(true);
            Assert.That(reader.ConsumeJumpPressed(), Is.False);
            Assert.That(reader.ConsumeFirePressed(), Is.False);
            Assert.That(reader.Bindings.Map.enabled, Is.False);
            Press(keyboard.rightArrowKey);
            yield return null;
            reader.SetSuspended(false);
            yield return null;
            Assert.That(reader.JumpHeld || reader.FireHeld, Is.False);
            Assert.That(reader.Horizontal, Is.Zero);
            Assert.That(reader.ConsumeJumpPressed() || reader.ConsumeFirePressed(), Is.False);
            Release(keyboard.spaceKey);
            Release(pad.rightShoulder);
            Release(keyboard.rightArrowKey);
            yield return null;
            Press(keyboard.spaceKey);
            Press(pad.rightShoulder);
            yield return null;
            Assert.That(reader.ConsumeJumpPressed() && reader.ConsumeFirePressed(), Is.True);
        }

        [UnityTest]
        public IEnumerator ModalInputBlocksRebindButKeepsDeviceNotifications()
        {
            player.SetActive(true);
            reader.SetSuspended(true);
            var jump = reader.Bindings.Map.FindAction("Jump", true);
            Assert.That(reader.BeginRebind(jump, jump.GetBindingIndex(group: "Keyboard&Mouse")), Is.False);
            InputSystem.RemoveDevice(pad);
            pad = InputSystem.AddDevice<Gamepad>();
            reader.SetSuspended(false);
            Press(pad.buttonSouth);
            yield return null;
            Assert.That(reader.ConsumeJumpPressed(), Is.True);
            Assert.That(reader.Prompts.UsingGamepad, Is.True);
        }

        [UnityTest]
        public IEnumerator HoldDoesNotRepeatAndReleaseStopsHeldState()
        {
            player.SetActive(true);
            Press(keyboard.spaceKey);
            yield return null;
            Assert.That(reader.JumpHeld, Is.True);
            Assert.That(reader.ConsumeJumpPressed(), Is.True);
            yield return null;
            Assert.That(reader.ConsumeJumpPressed(), Is.False);
            Release(keyboard.spaceKey);
            yield return null;
            Assert.That(reader.JumpHeld, Is.False);
        }

        [UnityTest]
        public IEnumerator ActualDeviceSelectsPromptsAndNoiseDoesNotStealFocus()
        {
            player.SetActive(true);
            Set(pad.leftStick, new Vector2(0.05f, 0f));
            yield return null;
            Assert.That(reader.Prompts.UsingGamepad, Is.False);
            Press(pad.buttonSouth);
            yield return null;
            Assert.That(reader.Prompts.UsingGamepad, Is.True);
            Assert.That(reader.ConsumeJumpPressed(), Is.True);
            Press(keyboard.rightArrowKey);
            yield return null;
            Assert.That(reader.Prompts.UsingGamepad, Is.False);
            Assert.That(reader.Horizontal, Is.GreaterThan(0f));
        }

        [UnityTest]
        public IEnumerator DisconnectClearsHeldAndQueuedFire()
        {
            player.SetActive(true);
            Press(pad.rightShoulder);
            yield return null;
            Assert.That(reader.FireHeld, Is.True);
            InputSystem.RemoveDevice(pad);
            yield return null;
            Assert.That(reader.Prompts.UsingGamepad, Is.False);
            Assert.That(reader.ConsumeFirePressed(), Is.False);
            Assert.That(reader.FireHeld, Is.False);
        }

        [UnityTest]
        public IEnumerator ShortMouseClickIsQueuedOnceAfterRelease()
        {
            Mouse mouse = InputSystem.AddDevice<Mouse>();
            player.SetActive(true);
            Press(mouse.leftButton);
            Release(mouse.leftButton);
            yield return null;
            Assert.That(reader.FireHeld, Is.False);
            Assert.That(reader.ConsumeFirePressed(), Is.True);
            Assert.That(reader.ConsumeFirePressed(), Is.False);
        }

        [UnityTest]
        public IEnumerator TimeoutKeepsOriginalBindingAndReenablesMap()
        {
            player.SetActive(true);
            var jump = reader.Bindings.Map.FindAction("Jump", true);
            int index = jump.GetBindingIndex(group: "Keyboard&Mouse");
            Assert.That(reader.BeginRebind(jump, index), Is.True);
            currentTime += 11;
            yield return null;
            Assert.That(reader.IsRebinding, Is.False);
            Assert.That(reader.Bindings.Map.enabled, Is.True);
            Assert.That(jump.bindings[index].effectivePath, Is.EqualTo("<Keyboard>/space"));
            Assert.That(PlayerPrefs.HasKey(key), Is.False);
        }

        [UnityTest]
        public IEnumerator DisablingClearsAllTransientInput()
        {
            player.SetActive(true);
            Press(keyboard.spaceKey);
            yield return null;
            Press(keyboard.leftCtrlKey);
            yield return null;
            Assert.That(reader.FireHeld, Is.True);
            reader.enabled = false;
            Assert.That(reader.ConsumeJumpPressed(), Is.False);
            Assert.That(reader.ConsumeFirePressed(), Is.False);
            Assert.That(reader.FireHeld || reader.JumpHeld, Is.False);
            Assert.That(reader.Bindings.Map.enabled, Is.False);
            reader.enabled = true;
            Assert.That(reader.ConsumeJumpPressed(), Is.False);
        }

        [UnityTest]
        public IEnumerator CancelRebindResumesInputWithoutChangingPreferences()
        {
            player.SetActive(true);
            var jump = reader.Bindings.Map.FindAction("Jump", true);
            int index = jump.GetBindingIndex(group: "Keyboard&Mouse");
            Assert.That(reader.BeginRebind(jump, index), Is.True);
            Assert.That(reader.Bindings.Map.enabled, Is.False);
            reader.CancelRebind();
            Assert.That(reader.IsRebinding, Is.False);
            Assert.That(reader.Bindings.Map.enabled, Is.True);
            Assert.That(PlayerPrefs.HasKey(key), Is.False);
            Press(keyboard.spaceKey);
            yield return null;
            Assert.That(reader.ConsumeJumpPressed(), Is.True);
        }

        [UnityTest]
        public IEnumerator InteractiveRemapUpdatesPromptsAndConsumesOnlyNewPresses()
        {
            player.SetActive(true);
            var jump = reader.Bindings.Map.FindAction("Jump", true);
            int index = jump.GetBindingIndex(group: "Keyboard&Mouse");
            string original = reader.Prompts.Text;
            Assert.That(reader.BeginRebind(jump, index), Is.True);
            Press(keyboard.enterKey);
            yield return null;
            currentTime += 0.2;
            yield return null;
            Release(keyboard.enterKey);
            yield return null;
            Assert.That(reader.IsRebinding, Is.False);
            Assert.That(reader.Prompts.Text, Is.Not.EqualTo(original));
            Assert.That(reader.Prompts.Text, Does.Contain(jump.GetBindingDisplayString(index)));
            Assert.That(reader.ConsumeJumpPressed(), Is.False);
            Press(keyboard.enterKey);
            yield return null;
            Assert.That(reader.ConsumeJumpPressed(), Is.True);
            reader.Bindings.RestoreDefaults();
            Assert.That(reader.Prompts.Text, Is.EqualTo(original));
        }

        private PlayerMovementMotor StartMotor(Quaternion rest, out Transform shell)
        {
            definition = ScriptableObject.CreateInstance<PlayerMovementDefinition>();
            floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0f, -0.5f, 1500f);
            floor.transform.localScale = new Vector3(100f, 1f, 100f);
            player.transform.position = new Vector3(0f, definition.SphereRadius, 1500f);
            var sphere = player.AddComponent<SphereCollider>();
            sphere.radius = definition.SphereRadius;
            var body = player.AddComponent<Rigidbody>();
            shell = new GameObject("Shell").transform;
            shell.SetParent(player.transform, false);
            var motor = player.AddComponent<PlayerMovementMotor>();
            motor.Configure(definition, reader, body, sphere, shell);
            shell.localRotation = rest;
            player.SetActive(true);
            Physics.SyncTransforms();
            return motor;
        }

        [UnityTest]
        public IEnumerator LateralReleaseRestoresImportedAxleWhileRolling()
        {
            Quaternion rest = Quaternion.AngleAxis(180f, Vector3.up);
            var motor = StartMotor(rest, out Transform shell);
            Vector3 axle = rest * Vector3.forward;
            yield return new WaitForFixedUpdate();
            Assert.That(motor.IsGrounded, Is.True);

            foreach (var keyControl in new[] { keyboard.upArrowKey, keyboard.downArrowKey })
            {
                Press(keyControl);
                yield return null;
                for (int step = 0; step < 15; step++)
                {
                    yield return new WaitForFixedUpdate();
                    Assert.That(Vector3.Angle(shell.forward, axle), Is.LessThanOrEqualTo(definition.MaximumShellLean + 0.01f));
                }

                Assert.That(Mathf.Abs(motor.ShellLeanDegrees), Is.GreaterThan(0f));
                Release(keyControl);
                yield return null;
                for (int step = 0; step < 20; step++)
                {
                    yield return new WaitForFixedUpdate();
                }

                Assert.That(motor.ShellLeanDegrees, Is.Zero);
                Assert.That(Vector3.Distance(shell.forward, axle), Is.LessThan(0.0001f));
                Assert.That(motor.CurrentSpeed, Is.GreaterThan(0f));
            }
        }

        [UnityTest]
        public IEnumerator TapBetweenPhysicsStepsLaunchesTheRealMotorOnce()
        {
            var motor = StartMotor(Quaternion.identity, out _);
            yield return new WaitForFixedUpdate();
            Assert.That(motor.IsGrounded, Is.True);

            Press(keyboard.spaceKey);
            Release(keyboard.spaceKey);
            yield return null;
            yield return new WaitForFixedUpdate();
            float speed = motor.VerticalSpeed;
            Assert.That(speed, Is.GreaterThan(0f));
            Assert.That(reader.JumpHeld, Is.False);
            Assert.That(reader.ConsumeJumpPressed(), Is.False);
            yield return new WaitForFixedUpdate();
            Assert.That(motor.VerticalSpeed, Is.LessThan(speed));
        }
    }
}

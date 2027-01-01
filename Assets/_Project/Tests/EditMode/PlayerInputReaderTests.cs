using NUnit.Framework;
using SphereCorridor.Movement;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SphereCorridor.Tests.EditMode
{
    /// <summary>Exercise the generated map through real Input System virtual devices.</summary>
    public sealed class PlayerInputReaderTests : InputTestFixture
    {
        private SphereCorridorInputActions controls;
        private Keyboard keyboard;
        private Gamepad pad;

        public override void Setup()
        {
            base.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>();
            pad = InputSystem.AddDevice<Gamepad>();
            controls = new SphereCorridorInputActions();
            controls.Player.Enable();
        }

        public override void TearDown()
        {
            if (controls != null)
            {
                controls.Disable();
                Object.DestroyImmediate(controls.asset);
            }

            base.TearDown();
        }

        [Test]
        public void GeneratedMapMatchesAuthoredBindingsAndStableIds()
        {
            var source = AssetDatabase.LoadAssetAtPath<InputActionAsset>(
                "Assets/_Project/Input/SphereCorridorInputActions.inputactions");
            var authored = source.FindActionMap("Player", true);
            var live = controls.Player.Get();
            Assert.That(live.id, Is.EqualTo(authored.id));
            Assert.That(live.actions.Count, Is.EqualTo(authored.actions.Count));
            Assert.That(live.bindings.Count, Is.EqualTo(authored.bindings.Count));
            foreach (var action in authored.actions)
            {
                Assert.That(live.FindAction(action.name, true).id, Is.EqualTo(action.id));
            }

            for (int i = 0; i < live.bindings.Count; i++)
            {
                InputBinding expected = authored.bindings[i];
                InputBinding actual = live.bindings[i];
                Assert.That(actual.id, Is.EqualTo(expected.id));
                Assert.That(actual.path, Is.EqualTo(expected.path));
                Assert.That(actual.groups, Is.EqualTo(expected.groups));
                Assert.That(actual.name, Is.EqualTo(expected.name));
                Assert.That(actual.action, Is.EqualTo(expected.action));
                Assert.That(actual.processors, Is.EqualTo(expected.processors));
            }
        }

        [TestCase(Key.RightArrow, 1, 0)]
        [TestCase(Key.LeftArrow, -1, 0)]
        [TestCase(Key.UpArrow, 0, 1)]
        [TestCase(Key.DownArrow, 0, -1)]
        [TestCase(Key.W, 1, 0)]
        [TestCase(Key.S, -1, 0)]
        [TestCase(Key.D, 0, 1)]
        [TestCase(Key.A, 0, -1)]
        public void KeyboardPreservesDirection(Key key, int forward, int lateral)
        {
            Press(keyboard[key]);
            Assert.That(controls.Player.MoveHorizontal.ReadValue<float>(), Is.EqualTo((float)forward));
            Assert.That(controls.Player.MoveLateral.ReadValue<float>(), Is.EqualTo((float)lateral));
        }

        [TestCase(1f, 0f)]
        [TestCase(-1f, 0f)]
        [TestCase(0f, 1f)]
        [TestCase(0f, -1f)]
        public void StickPreservesDirection(float x, float y)
        {
            Set(pad.leftStick, new Vector2(x, y));
            Assert.That(controls.Player.MoveHorizontal.ReadValue<float>(), Is.EqualTo(x).Within(0.001f));
            Assert.That(controls.Player.MoveLateral.ReadValue<float>(), Is.EqualTo(y).Within(0.001f));
        }

        [Test]
        public void TriggerRetainsIntermediateValue()
        {
            Set(pad.rightTrigger, 0.6f);
            Assert.That(controls.Player.MoveHorizontal.ReadValue<float>(), Is.InRange(0.5f, 0.7f));
        }

        [Test]
        public void ControllerAndMouseCanFire()
        {
            Mouse mouse = InputSystem.AddDevice<Mouse>();
            Press(pad.buttonWest);
            Assert.That(controls.Player.Fire.IsPressed(), Is.True);
            Release(pad.buttonWest);
            Assert.That(controls.Player.Fire.IsPressed(), Is.False);
            Press(mouse.leftButton);
            Assert.That(controls.Player.Fire.IsPressed(), Is.True);
        }
    }
}

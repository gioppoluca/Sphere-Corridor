using NUnit.Framework;
using SphereCorridor.Movement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SphereCorridor.Tests.EditMode
{
    public sealed class InputPromptProviderTests : InputTestFixture
    {
        [Test]
        public void GroupsAlternativesAndCachesEachDeviceUntilInvalidated()
        {
            InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Gamepad>();
            var controls = new SphereCorridorInputActions();
            try
            {
                var player = controls.Player;
                var prompts = new InputPromptProvider(player);
                string original = prompts.Text;
                Assert.That(prompts.Text, Is.SameAs(original));
                Assert.That(original, Does.Contain("Keyboard / Mouse"));
                foreach (var action in new[] { player.MoveHorizontal, player.MoveLateral, player.Jump, player.Fire })
                {
                    for (int i = 0; i < action.bindings.Count; i++)
                    {
                        if (action.bindings[i].groups == "Keyboard&Mouse")
                        {
                            Assert.That(original, Does.Contain(action.GetBindingDisplayString(i)));
                        }
                    }
                }

                prompts.SetGamepad(true);
                Assert.That(prompts.Text, Does.StartWith("Gamepad"));
                int padJump = player.Jump.GetBindingIndex(group: "Gamepad");
                Assert.That(prompts.Text, Does.Contain(player.Jump.GetBindingDisplayString(padJump)));
                prompts.SetGamepad(false);
                Assert.That(prompts.Text, Is.EqualTo(original));
            }
            finally
            {
                Object.DestroyImmediate(controls.asset);
            }
        }
    }
}

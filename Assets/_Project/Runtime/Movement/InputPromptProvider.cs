using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace SphereCorridor.Movement
{
    /// <summary>Builds labels on demand after a device, layout or binding change.</summary>
    public sealed class InputPromptProvider
    {
        private readonly SphereCorridorInputActions.PlayerActions actions;
        private string cachedText;

        public bool UsingGamepad { get; private set; }

        public InputPromptProvider(SphereCorridorInputActions.PlayerActions player)
        {
            actions = player;
        }

        public string Text => cachedText ?? (cachedText = BuildText());

        private string interactText, fireText;
        public string Interact => interactText ??= Labels(actions.Interact);
        public string Fire => fireText ??= Labels(actions.Fire);
        public void Invalidate() => cachedText = interactText = fireText = null;

        public void SetGamepad(bool useGamepad)
        {
            if (UsingGamepad != useGamepad)
            {
                UsingGamepad = useGamepad;
                Invalidate();
            }
        }

        private string BuildText()
        {
            string device = UsingGamepad ? "Gamepad" : "Keyboard / Mouse";
            return $"{device}    Jump: {Labels(actions.Jump)}    Fire: {Labels(actions.Fire)}\n" +
                   Axis(actions.MoveHorizontal, "Accelerate", "Brake / reverse") + "\n" +
                   Axis(actions.MoveLateral, "Far wall", "Near wall");
        }

        private string Axis(InputAction action, string positive, string negative)
        {
            string both = Labels(action);
            string analog = both.Length == 0 ? "" : $"    Axis (+/-): {both}";
            return $"{positive}: {Labels(action, "positive")}    {negative}: {Labels(action, "negative")}{analog}";
        }

        private string Labels(InputAction action, string part = null)
        {
            var labels = new List<string>();
            for (int i = 0; i < action.bindings.Count; i++)
            {
                InputBinding binding = action.bindings[i];
                if (binding.isComposite || string.IsNullOrEmpty(binding.effectivePath) ||
                    !InputBindingSettings.InGroup(binding, UsingGamepad) || binding.isPartOfComposite != (part != null) ||
                    (part != null && !string.Equals(binding.name, part, StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }

                string label = action.GetBindingDisplayString(i);
                if (!string.IsNullOrEmpty(label) && !labels.Contains(label))
                {
                    labels.Add(label);
                }
            }

            return string.Join(" / ", labels);
        }
    }
}

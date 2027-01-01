using System;
using SphereCorridor.Foundation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace SphereCorridor.Movement
{
    /// <summary>Persists only Unity binding overrides. The authored asset stays untouched.</summary>
    public sealed class InputBindingSettings
    {
        public const string PreferencesKey = "SphereCorridor.PlayerBindings.v1";
        private readonly string key;

        public InputActionMap Map { get; }
        public event Action Changed;

        public InputBindingSettings(InputActionMap map, string preferencesKey = PreferencesKey)
        {
            Map = map ?? throw new ArgumentNullException(nameof(map));
            key = preferencesKey;
            string json = PlayerPrefs.GetString(key, string.Empty);
            if (string.IsNullOrEmpty(json))
            {
                return;
            }

            try
            {
                Map.LoadBindingOverridesFromJson(json);
            }
            catch (Exception error) when (error is ArgumentException || error is InvalidOperationException ||
                                          error is NullReferenceException || error is FormatException)
            {
                Map.RemoveAllBindingOverrides();
                AppLog.Warning("Input", $"Cannot read bindings. Using defaults. {error.Message}");
            }
        }

        /// <summary>Change one physical binding, including a single part of a composite.</summary>
        public bool TryApply(InputAction action, int index, string path)
        {
            if (action == null || action.actionMap != Map || index < 0 ||
                index >= action.bindings.Count || string.IsNullOrWhiteSpace(path))
            {
                return false;
            }

            InputBinding binding = action.bindings[index];
            InputControl control = InputSystem.FindControl(path);
            if (binding.isComposite || !(control is AxisControl) ||
                !InGroup(binding, control.device is Gamepad) ||
                !(control.device is Keyboard || control.device is Mouse || control.device is Gamepad))
            {
                return false;
            }

            bool needsButton = binding.isPartOfComposite || action.type == InputActionType.Button;
            if (needsButton != (control is ButtonControl))
            {
                return false;
            }

            foreach (InputBinding other in Map.bindings)
            {
                if (other.id != binding.id && !other.isComposite &&
                    !string.IsNullOrEmpty(other.effectivePath) &&
                    InputControlPath.Matches(other.effectivePath, control))
                {
                    return false;
                }
            }

            action.ApplyBindingOverride(index, path);
            Save();
            return true;
        }

        public void RestoreDefaults()
        {
            Map.RemoveAllBindingOverrides();
            Save();
        }

        internal static bool InGroup(InputBinding binding, bool gamepad)
        {
            string group = gamepad ? "Gamepad" : "Keyboard&Mouse";
            return InputBinding.MaskByGroup(group).Matches(binding);
        }

        private void Save()
        {
            string json = Map.SaveBindingOverridesAsJson();
            if (string.IsNullOrEmpty(json))
            {
                PlayerPrefs.DeleteKey(key);
            }
            else
            {
                PlayerPrefs.SetString(key, json);
            }

            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}

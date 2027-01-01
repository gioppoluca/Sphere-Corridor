using IngameDebugConsole;
using SphereCorridor.Foundation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SphereCorridor.Diagnostics
{
    /// <summary>The vendor singleton owns persistence and log collection.</summary>
    [DefaultExecutionOrder(-2000)]
    [RequireComponent(typeof(DebugLogManager))]
    public sealed class DevelopmentConsole : MonoBehaviour
    {
        private DebugLogManager window;
        private ConsoleScene scene;
        private ConsoleCommands commands;
        private float previousTimeScale;
        private bool paused;

        private void Awake()
        {
            window = GetComponent<DebugLogManager>();
            commands = new ConsoleCommands();
        }

        private void OnEnable()
        {
            if (DebugLogManager.Instance != null && DebugLogManager.Instance != window)
            {
                // A second Bootstrap can be loaded. The package disposes of its duplicate.
                enabled = false;
                return;
            }

            window.OnLogWindowShown += Pause;
            window.OnLogWindowHidden += Resume;
            commands.Register();
        }

        private void OnDisable()
        {
            if (window != null)
            {
                window.OnLogWindowShown -= Pause;
                window.OnLogWindowHidden -= Resume;
            }
            Resume();
            commands?.Unregister();
        }

        internal void Attach(ConsoleScene context)
        {
            if (scene != null && scene != context)
            {
                scene.Resume();
            }
            scene = context;
            commands.Scene = scene;
            if (paused)
            {
                context.Suspend();
            }
        }

        internal void Detach(ConsoleScene context)
        {
            if (scene == context)
            {
                scene = null;
                commands.Scene = null;
            }
        }

        private static bool Bound(InputActionMap map, InputControl key)
        {
            foreach (var binding in map.bindings)
            {
                if (!binding.isComposite && !string.IsNullOrEmpty(binding.effectivePath) &&
                    InputControlPath.Matches(binding.effectivePath, key))
                {
                    return true;
                }
            }
            return false;
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || (!keyboard.f12Key.wasPressedThisFrame && !keyboard.f11Key.wasPressedThisFrame))
            {
                return;
            }

            // Do not steal a remapped gameplay key or take focus during interactive rebinding.
            var reader = scene != null ? scene.Input : null;
            if (scene != null && scene.Player != null &&
                scene.Player.TryGetComponent(out SphereCorridor.Movement.MovementLabRespawner recovery) &&
                recovery.ShowingResult)
            {
                return;
            }
            if (reader != null && (reader.IsRebinding || (!paused && reader.IsSuspended)))
            {
                return;
            }

            var key = keyboard.f12Key;
            if (reader != null && Bound(reader.Bindings.Map, key))
            {
                key = keyboard.f11Key;
                if (Bound(reader.Bindings.Map, key))
                {
                    AppLog.Warning("Diagnostics", "F12 and F11 are both bound to gameplay.");
                    return;
                }
            }
            if (!key.wasPressedThisFrame)
            {
                return;
            }

            if (window.IsLogWindowVisible)
            {
                window.HideLogWindow();
            }
            else
            {
                window.ShowLogWindow();
            }
        }

        private void Pause()
        {
            if (paused)
            {
                return;
            }
            previousTimeScale = Time.timeScale;
            paused = true;
            Time.timeScale = 0f;
            if (scene != null)
            {
                scene.Suspend();
            }
        }

        private void Resume()
        {
            if (!paused)
            {
                return;
            }
            paused = false;
            Time.timeScale = previousTimeScale;
            if (scene != null)
            {
                scene.Resume();
            }
        }
    }
}

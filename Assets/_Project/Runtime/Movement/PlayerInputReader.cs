using SphereCorridor.Foundation;
using UnityEngine;
using UnityEngine.InputSystem;
using Rebind = UnityEngine.InputSystem.InputActionRebindingExtensions.RebindingOperation;

namespace SphereCorridor.Movement
{
    /// <summary>One live Player map shared by movement, weapons, prompts and preferences.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class PlayerInputReader : MonoBehaviour
    {
        // Only prompt switching uses this threshold. Movement keeps its own dead zone.
        [SerializeField, Range(0f, 1f), Tooltip("Gamepad axis threshold for switching control hints only.")]
        private float deviceSwitchThreshold = 0.25f;

        private SphereCorridorInputActions controls;
        private InputDevice activeDevice;
        private Rebind capture;
        private string preferencesKey = InputBindingSettings.PreferencesKey;
        private InputDevice jumpSource;
        private InputDevice fireSource;
        private InputDevice interactSource;
        private bool waitForInteractRelease;
        private bool waitForJumpRelease;
        private bool waitForFireRelease;
        private bool waitForHorizontalRelease;
        private bool waitForLateralRelease;

        public bool IsSuspended { get; private set; }

        public float Horizontal { get; private set; }
        public float Lateral { get; private set; }
        public bool JumpHeld { get; private set; }
        public bool FireHeld { get; private set; }
        public InputBindingSettings Bindings { get; private set; }
        public InputPromptProvider Prompts { get; private set; }
        public bool IsRebinding => capture != null;

        /// <summary>Allows isolated tests to use a private key before first activation.</summary>
        public void SetPreferencesKey(string key)
        {
            if (controls != null || string.IsNullOrWhiteSpace(key))
            {
                throw new System.InvalidOperationException("Set a non-empty preferences key before Awake.");
            }

            preferencesKey = key;
        }

        private void Awake()
        {
            controls = new SphereCorridorInputActions();
            Bindings = new InputBindingSettings(controls.Player.Get(), preferencesKey);
            Prompts = new InputPromptProvider(controls.Player);
            Bindings.Changed += HandleBindingsChanged;
        }

        private void OnEnable()
        {
            Bindings.Map.actionTriggered += HandleAction;
            InputSystem.onDeviceChange += HandleDeviceChange;
            if (!IsSuspended)
            {
                Bindings.Map.Enable();
            }
            Prompts.Invalidate();
        }

        private void OnDisable()
        {
            controls.UI.Disable();
            InputSystem.onDeviceChange -= HandleDeviceChange;
            Bindings.Map.actionTriggered -= HandleAction;
            CancelRebind();
            Bindings.Map.Disable();
            ClearInput();
            activeDevice = null;
            Prompts.SetGamepad(false);
        }

        internal void EnableResultInput()
        {
            SetSuspended(true);
            controls.UI.Enable();
        }

        internal bool PausePressed => !IsSuspended && !IsRebinding && controls.Player.Pause.WasPressedThisFrame();

        internal void ResumeGameplay()
        {
            controls.UI.Disable();
            SetSuspended(false);
        }

        internal Vector2 ResultAxes => controls.UI.Navigate.ReadValue<Vector2>();
        internal float ResultNavigation => ResultAxes.y;
        internal bool RetryPressed => controls.UI.Submit.WasPressedThisFrame();
        internal bool MenuPressed => controls.UI.Cancel.WasPressedThisFrame();

        /// <summary>Keep device notifications active while a modal UI owns the controls.</summary>
        public void SetSuspended(bool suspended)
        {
            if (IsSuspended == suspended)
            {
                return;
            }

            IsSuspended = suspended;
            ClearInput();
            if (suspended)
            {
                CancelRebind();
                Bindings.Map.Disable();
                return;
            }

            // Enabling an action map can report a key already held while typing.
            // Re-arm each action independently so a held direction never blocks jumping.
            var player = controls.Player;
            waitForJumpRelease = Held(player.Jump);
            waitForFireRelease = Held(player.Fire);
            waitForInteractRelease = Held(player.Interact);
            waitForHorizontalRelease = Held(player.MoveHorizontal);
            waitForLateralRelease = Held(player.MoveLateral);
            if (isActiveAndEnabled)
            {
                Bindings.Map.Enable();
            }
        }

        private static bool Held(InputAction action)
        {
            foreach (InputControl control in action.controls)
            {
                if (control.EvaluateMagnitude() > 0.25f)
                {
                    return true;
                }
            }
            return false;
        }

        private void OnDestroy()
        {
            if (controls != null)
            {
                Bindings.Changed -= HandleBindingsChanged;
                controls.Dispose();
            }
        }

        // Latch each press at the input event. A release before Update must not erase the edge.
        private void HandleAction(InputAction.CallbackContext context)
        {
            if (!context.performed || IsRebinding || IsSuspended)
            {
                return;
            }

            InputDevice device = context.control.device;
            if (context.action == controls.Player.Jump && !waitForJumpRelease)
            {
                jumpSource = device;
            }
            else if (context.action == controls.Player.Fire && !waitForFireRelease)
            {
                fireSource = device;
            }
            else if (context.action == controls.Player.Interact && !waitForInteractRelease)
            {
                interactSource = device;
            }

            if (device == activeDevice || (device is Gamepad && context.action.type == InputActionType.Value &&
                                           Mathf.Abs(context.ReadValue<float>()) < deviceSwitchThreshold))
            {
                return;
            }

            activeDevice = device;
            Prompts.SetGamepad(device is Gamepad);
        }

        private void Update()
        {
            if (IsRebinding || IsSuspended)
            {
                return;
            }

            var player = controls.Player;
            waitForHorizontalRelease = waitForHorizontalRelease && Held(player.MoveHorizontal);
            waitForLateralRelease = waitForLateralRelease && Held(player.MoveLateral);
            waitForJumpRelease = waitForJumpRelease && Held(player.Jump);
            waitForFireRelease = waitForFireRelease && Held(player.Fire);
            waitForInteractRelease = waitForInteractRelease && Held(player.Interact);
            Horizontal = waitForHorizontalRelease ? 0f : player.MoveHorizontal.ReadValue<float>();
            Lateral = waitForLateralRelease ? 0f : player.MoveLateral.ReadValue<float>();
            JumpHeld = !waitForJumpRelease && player.Jump.IsPressed();
            FireHeld = !waitForFireRelease && player.Fire.IsPressed();
        }

        public bool ConsumeJumpPressed() => Consume(ref jumpSource);
        public bool ConsumeInteractPressed() => Consume(ref interactSource);
        public bool ConsumeFirePressed() => Consume(ref fireSource);

        private static bool Consume(ref InputDevice source)
        {
            bool pressed = source != null;
            source = null;
            return pressed;
        }

        private void ClearInput()
        {
            Horizontal = Lateral = 0f;
            JumpHeld = FireHeld = false;
            jumpSource = fireSource = interactSource = null;
        }

        private void HandleBindingsChanged()
        {
            ClearInput();
            Prompts.Invalidate();
        }

        private void HandleDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (change == InputDeviceChange.Removed || change == InputDeviceChange.Disconnected ||
                change == InputDeviceChange.Disabled || change == InputDeviceChange.SoftReset ||
                change == InputDeviceChange.HardReset)
            {
                if (jumpSource == device)
                {
                    jumpSource = null;
                }

                if (fireSource == device)
                {
                    fireSource = null;
                }

                if (interactSource == device) interactSource = null;

                if (activeDevice == device)
                {
                    activeDevice = null;
                    Prompts.SetGamepad(false);
                    Horizontal = Lateral = 0f;
                    JumpHeld = FireHeld = false;
                }
            }

            Prompts.Invalidate();
            if (device is Gamepad)
            {
                AppLog.Development("Input", $"Gamepad '{device.displayName}': {change}.", this);
            }
        }

        /// <summary>Capture one physical control. Cancel or timeout leaves all bindings intact.</summary>
        public bool BeginRebind(InputAction action, int index)
        {
            if (!isActiveAndEnabled || IsSuspended || IsRebinding || action == null || action.actionMap != Bindings.Map ||
                index < 0 || index >= action.bindings.Count || action.bindings[index].isComposite)
            {
                return false;
            }

            ClearInput();
            Bindings.Map.Disable();
            try
            {
                capture = action.PerformInteractiveRebinding(index);
                capture.WithCancelingThrough("<Keyboard>/escape")
                    .WithTimeout(10f)
                    .OnApplyBinding((operation, path) =>
                    {
                        if (!Bindings.TryApply(action, index, path))
                        {
                            AppLog.Warning("Input", "Control already used or incompatible. Binding unchanged.", this);
                        }
                    })
                    .OnComplete(FinishRebind)
                    .OnCancel(FinishRebind);
                capture.Start();
                return true;
            }
            catch
            {
                FinishRebind(capture);
                throw;
            }
        }

        public void CancelRebind() => capture?.Cancel();

        private void FinishRebind(Rebind operation)
        {
            capture = null;
            operation?.Dispose();
            ClearInput();
            if (isActiveAndEnabled && !IsSuspended)
            {
                Bindings.Map.Enable();
            }
        }
    }
}

using SphereCorridor.Corridor;
using UnityEngine;

namespace SphereCorridor.Movement
{
    /// <summary>
    /// Shows live M1 tuning evidence in the Editor and Development Builds.
    /// It is intentionally read-only and does not participate in movement logic.
    /// </summary>
    public sealed class PlayerMovementDebugOverlay : MonoBehaviour
    {
        [SerializeField] private PlayerMovementMotor motor;
        [SerializeField] private CorridorSegmentStreamer segmentStreamer;

        private PlayerInputReader input;

        private void Start()
        {
            if (motor != null)
            {
                input = motor.GetComponent<PlayerInputReader>();
            }
        }

        /// <summary>
        /// Assigns the generated player motor displayed by the overlay.
        /// </summary>
        /// <param name="movementMotor">The active M1 motor.</param>
        public void Configure(
            PlayerMovementMotor movementMotor,
            CorridorSegmentStreamer corridorStreamer)
        {
            motor = movementMotor;
            segmentStreamer = corridorStreamer;
        }

        /// <summary>
        /// Draws a compact diagnostic panel without generating per-frame Console spam.
        /// </summary>
        private void OnGUI()
        {
            if (!Debug.isDebugBuild || motor == null)
            {
                return;
            }

            if (segmentStreamer != null && !string.IsNullOrEmpty(segmentStreamer.FailureReason))
            {
                GUI.Box(new Rect(20f, 20f, Screen.width - 40f, 80f),
                    $"CORRIDOR STOPPED\n{segmentStreamer.FailureReason}");
                return;
            }

            // The combat panel starts at y=280. Keep all lab statistics above it.
            GUILayout.BeginArea(new Rect(20f, 20f, Mathf.Min(1280f, Screen.width - 40f), 250f), GUI.skin.box);
            GUILayout.Label("MOVEMENT & CORRIDOR");
            GUILayout.Label($"Forward: {motor.CurrentSpeed:F2} m/s    Target: {motor.TargetSpeed:F2} m/s    " +
                            $"Lateral: {motor.LateralSpeed:F2} m/s    Vertical: {motor.VerticalSpeed:F2} m/s    Lean: {motor.ShellLeanDegrees:F1} deg");
            GUILayout.Label($"Speed input: {motor.HorizontalInput:F2}    Lateral input: {motor.LateralInput:F2}    " +
                            $"Grounded: {motor.IsGrounded}");
            if (segmentStreamer != null)
            {
                GUILayout.Label($"Live segments: {segmentStreamer.ActiveSegmentCount}    Current type: {segmentStreamer.CurrentSegmentId}    " +
                                $"Run seed / plan: {segmentStreamer.RunSeed} / {segmentStreamer.PlannedSegmentCount} entries");
                GUILayout.Label($"Created total: {segmentStreamer.CreatedSegmentCount}    Position: {segmentStreamer.CurrentSegmentNumber}/{segmentStreamer.PlannedSegmentCount}    Progress: {segmentStreamer.Progress:P0}");
                GUILayout.Label(segmentStreamer.Route == null ? $"Plan: {segmentStreamer.PlanSequence}" :
                    segmentStreamer.RunIdentity);
            }

            if (input != null && input.Prompts != null)
            {
                GUILayout.Label(input.IsRebinding ? "Waiting for input... Esc to cancel" : input.Prompts.Text);
            }

            GUILayout.EndArea();
        }
    }
}

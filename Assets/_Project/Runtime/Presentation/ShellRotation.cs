using SphereCorridor.Movement;
using UnityEngine;

namespace SphereCorridor.Presentation
{
    /// <summary>Visual pose of one vehicle. Only signed travel along the corridor accumulates.</summary>
    public sealed class ShellRotation
    {
        private readonly Quaternion restRotation;
        private float rollDegrees;

        public float LeanDegrees { get; private set; }

        public ShellRotation(Quaternion restRotation)
        {
            this.restRotation = restRotation;
        }

        public Quaternion Step(Vector3 velocity, bool grounded, float deltaTime, PlayerMovementDefinition settings)
        {
            // Forward +X turns the wheel around -Z. Reversing unwinds the same phase.
            if (grounded)
            {
                float distance = velocity.x * deltaTime;
                rollDegrees = Mathf.Repeat(rollDegrees - distance / settings.SphereRadius * Mathf.Rad2Deg, 360f);
            }

            // The motor already accelerates and brakes laterally. Follow that speed even when
            // X is zero, so the lean settles to exactly zero as soon as the sideways motion stops.
            float lateralFraction = Mathf.Clamp(velocity.z / settings.MaximumLateralSpeed, -1f, 1f);
            LeanDegrees = lateralFraction * settings.MaximumShellLean;

            // Keep the FBX correction innermost. Lean is in the parent frame, outside the
            // spin, so the axle never orbits as the plates turn.
            Quaternion lean = Quaternion.AngleAxis(LeanDegrees, Vector3.right);
            Quaternion spin = Quaternion.AngleAxis(rollDegrees, Vector3.forward);
            return lean * spin * restRotation;
        }
    }
}

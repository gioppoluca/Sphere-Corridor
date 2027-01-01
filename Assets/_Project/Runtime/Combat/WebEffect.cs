using SphereCorridor.Movement;
using UnityEngine;

namespace SphereCorridor.Combat
{
    [CreateAssetMenu(menuName = "Sphere Corridor/Combat/Web Effect")]
    public sealed class WebEffect : DamageEffectDefinition
    {
        public override void Apply(Health recipient, in DamagePacket hit)
        {
            if (recipient.TryGetComponent<PlayerMovementMotor>(out var motor))
                motor.Contact?.Entangle(hit.Payload.SlowSeconds, hit.Payload.HoldSeconds);
        }
    }
}

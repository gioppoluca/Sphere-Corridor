using UnityEngine;

namespace SphereCorridor.Combat
{
    [CreateAssetMenu(fileName = "TimedDamageEffect", menuName = "Sphere Corridor/Combat/Timed Damage Effect")]
    public sealed class TimedDamageEffect : DamageEffectDefinition
    {
        [SerializeField] private string effectId;
        [SerializeField, Tooltip("Incoming applies after shields and resistances. Otherwise modifies attacks.")]
        private bool incoming;
        [SerializeField] private float percent;
        [SerializeField, Min(0.01f)] private float duration = 3f;

        public override void Apply(Health recipient, in DamagePacket hit)
        {
            if (duration > 0f)
            {
                var modifiers = incoming ? recipient.Incoming : recipient.Outgoing;
                modifiers.Set(effectId, 0f, percent, duration, Time.time);
            }
        }
    }
}

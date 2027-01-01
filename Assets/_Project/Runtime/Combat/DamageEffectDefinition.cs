using UnityEngine;

namespace SphereCorridor.Combat
{
    /// <summary>Immutable effect executed once after nonlethal damage penetrates the shield.</summary>
    public abstract class DamageEffectDefinition : ScriptableObject
    {
        public abstract void Apply(Health recipient, in DamagePacket hit);
    }
}

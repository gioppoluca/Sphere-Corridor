using System;
using UnityEngine;

namespace SphereCorridor.Combat
{
    [Serializable]
    public struct DamageExtras
    {
        [SerializeField] private float bonus;
        [SerializeField, Tooltip("25 adds 25 percent.")] private float percent;
        [SerializeField] private DamageEffectDefinition[] additionalEffects;

        public float Bonus => bonus;
        public float Percent => percent;
        public DamageEffectDefinition[] AdditionalEffects => additionalEffects;

        public DamageExtras(float bonus, float percent, DamageEffectDefinition[] effects = null)
        {
            this.bonus = bonus;
            this.percent = percent;
            additionalEffects = effects;
        }
    }

    /// <summary>Freeze outgoing stats at emission. Effect definitions are shared, runtime state is not.</summary>
    public readonly struct DamagePayload
    {
        private readonly DamageEffectDefinition[] effects;
        public float BaseDamage { get; }
        public float Bonus { get; }
        public float Percent { get; }
        public float SlowSeconds { get; }
        public float HoldSeconds { get; }
        public float Amount { get; }
        public int EffectCount => effects?.Length ?? 0;
        public DamageEffectDefinition EffectAt(int index) => effects[index];

        public DamagePayload(float amount, GameObject source, DamageExtras extras = default,
            WeaponDefinition gun = null, Corridor.Generation.ElementStats stats = null)
        {
            float flat = 0f;
            float percent = 0f;
            if (source != null && source.TryGetComponent(out Health owner))
            {
                owner.Outgoing.Totals(Time.time, out flat, out percent);
            }

            bool web = gun != null && gun.Pattern == ShotPattern.Web;
            SlowSeconds = web ? stats?.Read(Corridor.Generation.ElementParameter.SlowTime, gun.SlowTime) ?? gun.SlowTime : 0f;
            HoldSeconds = web ? stats?.Read(Corridor.Generation.ElementParameter.LockTime, gun.LockTime) ?? gun.LockTime : 0f;
            BaseDamage = amount;
            Bonus = flat + extras.Bonus;
            Percent = percent + extras.Percent;
            Amount = DamageModifiers.Calculate(amount, Bonus, Percent);
            effects = extras.AdditionalEffects;
        }
    }
}

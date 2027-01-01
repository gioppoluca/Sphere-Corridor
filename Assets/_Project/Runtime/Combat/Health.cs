using System;
using SphereCorridor.Foundation;
using UnityEngine;

namespace SphereCorridor.Combat
{
    /// <summary>
    /// Reusable, single-pool health runtime. It owns faction filtering, optional shield
    /// mitigation, typed resistance, and one idempotent death transition.
    /// </summary>
    public sealed class Health : MonoBehaviour, IDamageable
    {
        private const string LogSubsystem = "Combat";

        [SerializeField] private HealthDefinition definition;
        [SerializeField] private DamageShield shield;

        private bool isDead;
        private float shieldSuppressedUntil;
        public DamageShield Shield => shield;
        public bool ShieldSuppressed => shieldSuppressedUntil > Time.time;
        public float SuppressionRemaining => Mathf.Max(0f, shieldSuppressedUntil - Time.time);
        public bool SuppressionEnded => shieldSuppressedUntil > 0f && !ShieldSuppressed &&
            Time.time - shieldSuppressedUntil < 1.5f;

        public void SuppressShield(float seconds)
        {
            if (!isDead && seconds > 0f && !float.IsInfinity(seconds))
                shieldSuppressedUntil = Mathf.Max(shieldSuppressedUntil, Time.time + seconds);
        }

        // Equipping a shield never restores hull integrity or cancels an active field.
        public void EquipShield(DamageShield layer) => shield = layer;

        internal bool Repair(float amount)
        {
            if (IsDead || !(amount > 0) || CurrentHealth >= MaximumHealth) return false;
            CurrentHealth = Mathf.Min(MaximumHealth, CurrentHealth + amount);
            return true;
        }

        private float protectedUntil;
        private float spawnProtectedUntil;
        public bool HasSpawnProtection => spawnProtectedUntil > 0f && spawnProtectedUntil > Time.time;
        // Exit grace is independent of respawn. It does not reset active encounters.
        internal void ProtectExit(float seconds) => protectedUntil = Mathf.Max(protectedUntil, Time.time + seconds);
        public bool IsProtected => protectedUntil > 0f && protectedUntil > Time.time;

        public DamageModifiers Outgoing { get; } = new DamageModifiers();
        public DamageModifiers Incoming { get; } = new DamageModifiers();

        public event Action<DamageResult> Damaged;
        public event Action<DamagePacket> Died;

        public float CurrentHealth { get; private set; }
        private float? levelHealth;
        public float MaximumHealth => levelHealth ?? (definition == null ? 0f : definition.MaximumHealth);
        public bool IsDead => isDead;
        public CombatFaction Faction => definition == null ? CombatFaction.Neutral : definition.Faction;

        /// <summary>Assigns an immutable policy and optional runtime shield layer.</summary>
        public void Configure(HealthDefinition healthDefinition, DamageShield damageShield = null, float? maximum = null)
        {
            definition = healthDefinition;
            levelHealth = maximum;
            shield = damageShield;
            enabled = definition != null;
            ResetRuntimeState();
        }

        /// <summary>Applies filtering, shield absorption, resistance, and death exactly once.</summary>
        public DamageResult ApplyDamage(in DamagePacket packet)
        {
            if (isDead || IsProtected || definition == null || packet.Amount <= 0f || packet.DamageType == null)
            {
                return DamageResult.Rejected;
            }

            if (!definition.AllowFriendlyFire && packet.Faction == definition.Faction &&
                packet.Faction != CombatFaction.Neutral)
            {
                AppLog.Development(LogSubsystem, $"Friendly damage rejected by '{name}'.", this);
                return DamageResult.Rejected;
            }

            float remainingDamage = packet.Amount;
            float shieldDamage = 0f;
            if (shield != null && !ShieldSuppressed)
            {
                remainingDamage = shield.Absorb(packet.DamageType, remainingDamage, out shieldDamage);
            }

            float multiplier = definition.GetDamageMultiplier(packet.DamageType);
            Incoming.Totals(Time.time, out float flat, out float percent);
            float healthDamage = remainingDamage <= 0f || multiplier <= 0f ? 0f :
                DamageModifiers.Calculate(remainingDamage * multiplier, flat, percent);
            bool immune = multiplier <= 0f && remainingDamage > 0f;
            if (immune)
            {
                AppLog.Info(LogSubsystem, $"'{name}' is immune to {packet.DamageType.DisplayName}.", this);
            }
            else if (healthDamage > 0f)
            {
                if (definition.InvulnerabilitySeconds > 0f)
                {
                    protectedUntil = Time.time + definition.InvulnerabilitySeconds;
                }
                CurrentHealth = Mathf.Max(0f, CurrentHealth - healthDamage);
                AppLog.Info(
                    LogSubsystem,
                    $"'{name}' took {healthDamage:F2} {packet.DamageType.DisplayName}; " +
                    $"{CurrentHealth:F2}/{MaximumHealth:F2} health remains.",
                    this);
            }

            bool killed = CurrentHealth <= 0f;
            isDead = killed;
            var result = new DamageResult(true, immune, shieldDamage, healthDamage, killed);
            if (!killed && healthDamage > 0f)
            {
                for (int i = 0; i < packet.Payload.EffectCount && !isDead; i++)
                {
                    var effect = packet.Payload.EffectAt(i);
                    if (effect != null)
                    {
                        effect.Apply(this, packet);
                    }
                }
            }

            Damaged?.Invoke(result);
            if (killed)
            {
                Die(packet);
            }

            return result;
        }

        /// <summary>Restores authoring state when the component awakens or is pooled later.</summary>
        public void ResetRuntimeState()
        {
            shieldSuppressedUntil = 0f;
            Incoming.Clear();
            Outgoing.Clear();
            protectedUntil = spawnProtectedUntil = 0f;
            isDead = false;
            CurrentHealth = MaximumHealth;
        }

        public void Revive(float protectionSeconds)
        {
            shieldSuppressedUntil = 0f;
            Outgoing.ClearTemporary();
            Incoming.ClearTemporary();
            isDead = false;
            CurrentHealth = MaximumHealth;
            protectedUntil = spawnProtectedUntil = Time.time + Mathf.Max(0f, protectionSeconds);
            if (shield != null)
            {
                shield.Recharge();
            }
        }

        /// <summary>Falling and consuming a breakable are terminal events, independent of attack bonuses.</summary>
        public bool ForceDeath(GameObject source, CombatFaction faction, DamageTypeDefinition type)
        {
            if (isDead || definition == null)
            {
                return false;
            }

            var cause = new DamagePacket(new DamagePayload(CurrentHealth, null), source, faction,
                transform.position, Vector3.zero, type);
            isDead = true;
            CurrentHealth = 0f;
            protectedUntil = spawnProtectedUntil = 0f;
            Die(cause);
            return true;
        }

        /// <summary>Emits one death event before executing the ordered response array.</summary>
        private void Die(in DamagePacket killingDamage)
        {
            isDead = true;
            AppLog.Info(LogSubsystem, $"'{name}' died.", this);
            Died?.Invoke(killingDamage);

            DeathContext context = new DeathContext(gameObject, killingDamage);
            DeathEffectDefinition[] effects = definition.DeathEffects;
            for (int index = 0; index < effects.Length; index++)
            {
                if (effects[index] != null)
                {
                    effects[index].Execute(context);
                }
            }
        }

        /// <summary>Initializes serialized health without rejecting runtime-added components.</summary>
        private void Awake()
        {
            if (definition != null)
            {
                ResetRuntimeState();
            }
        }

        /// <summary>
        /// Validates after all Awake calls. Runtime assemblers add and configure Health
        /// before Start, so this avoids a false missing-definition error during creation.
        /// </summary>
        private void Start()
        {
            if (definition == null)
            {
                AppLog.Error(LogSubsystem, $"Health definition is missing on '{name}'.", this);
                enabled = false;
            }
        }
    }
}

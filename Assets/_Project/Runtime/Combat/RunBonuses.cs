using System.Collections.Generic;
using SphereCorridor.Progression;
using UnityEngine;

namespace SphereCorridor.Combat
{
    [DisallowMultipleComponent]
    public sealed class RunBonuses : MonoBehaviour
    {
        private readonly HashSet<string> released = new HashSet<string>();
        private Health health;
        private DamageShield layer;
        private ShieldDefinition shield;
        private float messageUntil;
        private string message;
        public BonusInventory Inventory { get; private set; }
        public string Message => Time.time < messageUntil ? message : string.Empty;

        public void Initialize(Health owner, PlayerWeaponController weapon, BonusInventory inventory)
        {
            if (Inventory != null) throw new System.InvalidOperationException("Run inventory already initialized.");
            health = owner;
            Inventory = inventory;
            if (weapon != null) weapon.BindInventory(inventory);
            if (inventory.Get(BonusKind.Shield) > 0) Equip();
            health.Damaged += OnDamage;
            health.Died += OnDeath;
        }

        internal void Release(string id, BonusRule bonus, Transform parent, Vector3 position)
        {
            if (string.IsNullOrEmpty(id) || !released.Add(id)) return;
            var pickup = new GameObject("Bonus " + bonus.Label);
            pickup.transform.SetParent(parent, true);
            pickup.transform.position = position;
            pickup.layer = 2; // Ignore Raycast. Only the player trigger can collect it.
            var trigger = pickup.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = .65f;
            pickup.AddComponent<BonusPickup>().Initialize(this, bonus);
        }

        internal bool Collect(BonusRule bonus)
        {
            if (health == null || health.IsDead || bonus == null || Inventory.Catalog.Find(bonus.Id) != bonus)
                return false;
            if (bonus.Kind == BonusKind.Repair)
            {
                if (!health.Repair(Inventory.Rewards.Amount(bonus))) return false;
            }
            else
            {
                if (bonus.Kind == BonusKind.Shield && health.Shield != null && health.Shield != layer) return false;
                if (!Inventory.Add(bonus)) return false;
                if (bonus.Kind == BonusKind.Shield) Equip();
            }
            message = bonus.Label;
            messageUntil = Time.time + 1.5f;
            return true;
        }

        private void Equip()
        {
            if (layer == null)
            {
                shield = ScriptableObject.CreateInstance<ShieldDefinition>();
                shield.Configure(Inventory.Catalog.Find(BonusKind.Shield).Capacity, null);
                layer = gameObject.AddComponent<DamageShield>();
                layer.Configure(shield);
            }
            layer.SetRemaining(Inventory.Get(BonusKind.Shield));
            health.EquipShield(layer);
        }

        private void OnDamage(DamageResult result)
        {
            if (layer == null || health.Shield != layer) return;
            Inventory.SetShieldBalance(layer.CurrentCapacity);
        }

        private void OnDeath(DamagePacket hit)
        {
            if (layer == null || health.Shield != layer) return;
            Inventory.SetShieldBalance(0);
            layer.SetRemaining(0);
            health.EquipShield(null);
        }

        private void OnDestroy()
        {
            if (health != null)
            {
                health.Damaged -= OnDamage;
                health.Died -= OnDeath;
            }
            if (shield != null) Destroy(shield);
        }
    }
}

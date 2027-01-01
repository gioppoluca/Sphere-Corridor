using Stat = SphereCorridor.Corridor.Generation.ElementParameter;
using SphereCorridor.Corridor.Generation;
using SphereCorridor.Combat;
using UnityEngine;

namespace SphereCorridor.Corridor.Grid
{
    /// <summary>One impact per breakable, including simultaneous contacts on a compound player body.</summary>
    public sealed class BreakOnImpact : MonoBehaviour
    {
        private Health container;
        private SegmentPlaceableDefinition definition;
        private float damage;
        private bool consumed;

        public void Configure(Health health, SegmentPlaceableDefinition settings, ElementStats stats = null)
        {
            container = health;
            definition = settings;
            damage = stats?[Stat.ContactDamage] ?? settings.ImpactCost;
        }

        private void OnCollisionEnter(Collision collision)
        {
            Rigidbody body = collision.rigidbody;
            if (consumed || container == null || container.IsDead || body == null ||
                !body.TryGetComponent(out Health player) || player.IsDead || player.Faction != CombatFaction.Player)
            {
                return;
            }

            consumed = true;
            Vector3 point = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
            Vector3 direction = (body.worldCenterOfMass - transform.position).normalized;
            container.ForceDeath(player.gameObject, player.Faction, definition.ImpactDamageType);
            player.ApplyDamage(new DamagePacket(damage, gameObject, CombatFaction.Environment,
                point, direction, definition.ImpactDamageType, definition.ImpactExtras));
            gameObject.SetActive(false);
        }
    }
}

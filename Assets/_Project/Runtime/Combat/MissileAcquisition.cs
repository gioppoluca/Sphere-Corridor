using SphereCorridor.Corridor.Grid;
using UnityEngine;

namespace SphereCorridor.Combat
{
    /// <summary>Acquire once at the emitter. Flight and interception belong to ProjectileInstance.</summary>
    internal sealed class MissileAcquisition
    {
        private Collider[] candidates = new Collider[96];
        private readonly RaycastHit[] blockers = new RaycastHit[24];

        public Transform Select(Transform owner, Vector3 start, Vector3 axis, WeaponDefinition gun)
        {
            int count;
            // Keep the enlarged buffer for this player in densely populated sections.
            while ((count = Physics.OverlapSphereNonAlloc(start, gun.AcquisitionRange, candidates,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) == candidates.Length)
                candidates = new Collider[candidates.Length * 2];
            float limit = Mathf.Cos(gun.AcquisitionAngle * Mathf.Deg2Rad);
            float best = float.PositiveInfinity;
            Transform target = null;
            for (int i = 0; i < count; ++i)
            {
                var candidate = candidates[i];
                candidates[i] = null;
                if (candidate == null || candidate.transform.IsChildOf(owner)) continue;
                var hp = candidate.GetComponentInParent<Health>();
                if (hp == null || hp.Faction != CombatFaction.Enemy || hp.IsDead) continue;
                Vector3 delta = hp.transform.position - start;
                float distance = delta.magnitude;
                if (distance < .001f || distance > gun.AcquisitionRange) continue;
                var heading = delta / distance;
                float alignment = Vector3.Dot(axis, heading);
                float score = distance * (2f - alignment);
                if (alignment < limit || score >= best) continue;
                int hits = Physics.RaycastNonAlloc(start, heading, blockers, distance,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                if (hits == blockers.Length) continue;
                bool clear = true;
                for (int k = 0; k < hits; ++k)
                {
                    var obstacle = blockers[k].collider;
                    if (obstacle.transform.IsChildOf(owner) || obstacle.transform.IsChildOf(hp.transform) ||
                        (obstacle.TryGetComponent<BoundaryOpening>(out var opening) && opening.Admits(heading))) continue;
                    clear = false;
                    break;
                }
                if (!clear) continue;
                target = hp.transform;
                best = score;
            }
            return target;
        }
    }
}

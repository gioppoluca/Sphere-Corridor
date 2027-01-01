using SphereCorridor.Corridor.Generation;
using SphereCorridor.Combat;
using UnityEngine;

namespace SphereCorridor.Corridor.Grid
{
    /// <summary>Segment-owned pair, bound to the same player as the rest of the encounter.</summary>
    public sealed class ClosingWallTrap : MonoBehaviour
    {
        internal HazardIndicators Indicators { get; set; }
        private ClosingWallSettings settings;
        private ClosingWallCycle cycle;
        private Health player;
        private ClosingWallLeaf near;
        private ClosingWallLeaf far;

        public ClosingWallPhase Phase => cycle.Phase;
        public float WarningLeft => cycle.WarningLeft;
        private string NextPhase => Phase == ClosingWallPhase.Warning ? "Avvio" :
            Phase == ClosingWallPhase.Closing ? "Chiusura" : Phase == ClosingWallPhase.Holding ?
            "Riapertura" : "Passaggio libero";
        public string Clock => $"{NextPhase} fra {cycle.Remaining:0.0} s";
        public float Extension => cycle.Extension;
        public float TriggerDistance => settings.TriggerDistance;
        private SphereCollider shell;
        private float wallHeight, halfLength, halfWidth;
        public bool Hit => cycle.Hit;
        public bool Crushed { get; private set; }

        internal void Bind(Health target)
        {
            player = target;
            shell = target == null ? null : target.GetComponent<SphereCollider>();
        }

        internal void Build(SegmentBlueprintDefinition grid, BoundaryTileDefinition wall, Health target,
            ClosingWallSettings resolved = null)
        {
            settings = resolved ?? wall.ClosingWall;
            cycle = new ClosingWallCycle(settings);
            halfLength = ClosingWallSettings.HalfLength(grid.CellSize);
            wallHeight = wall.Height;
            halfWidth = grid.WidthMeters * .5f + BoundaryGeometry.CoverSetback;
            Bind(target);
            near = MakeLeaf("Near Press", -1, grid, wall);
            far = MakeLeaf("Far Press", 1, grid, wall);
        }

        private ClosingWallLeaf MakeLeaf(string label, int side, SegmentBlueprintDefinition grid,
            BoundaryTileDefinition wall)
        {
            var root = new GameObject(label);
            root.transform.SetParent(transform, false);
            var leaf = root.AddComponent<ClosingWallLeaf>();
            leaf.Build(this, grid, wall, side);
            return leaf;
        }

        private void FixedUpdate()
        {
            if (cycle == null || Phase == ClosingWallPhase.Spent) return;
            bool available = player != null && !player.IsDead && !player.HasSpawnProtection;
            float distance = available ? transform.position.x - player.transform.position.x : float.PositiveInfinity;
            if (!available) cycle.Release();
            if (Phase == ClosingWallPhase.Ready && (distance < 0f || distance > TriggerDistance)) return;

            cycle.Step(Time.fixedDeltaTime, available);
            if (available && cycle.Dangerous && shell != null && shell.enabled)
            {
                Bounds bounds = shell.bounds;
                Vector3 centre = transform.InverseTransformPoint(bounds.center);
                if (cycle.TrapsSphere(centre.x, centre.y, centre.z, bounds.extents.z,
                    halfLength, wallHeight, halfWidth * (1f - Extension)))
                {
                    // A fatal pinch finishes the travel before recovery orders a release.
                    cycle.CompleteStroke();
                    Crushed = player.ForceDeath(gameObject, CombatFaction.Environment, settings.DamageType);
                }
            }
            int signals = Phase == ClosingWallPhase.Warning
                ? Mathf.Clamp(Mathf.CeilToInt(3f * WarningLeft / settings.WarningSeconds), 1, 3)
                : Phase == ClosingWallPhase.Ready ? 3 : 0;
            if (Indicators?.Animations == false && Phase == ClosingWallPhase.Warning) signals = 1;
            near.Drive(Extension, signals);
            far.Drive(Extension, signals);
        }

        internal void OnImpact(Collision contact, Vector3 direction)
        {
            if (player == null || player.IsDead || player.HasSpawnProtection || contact.rigidbody == null ||
                contact.rigidbody.gameObject != player.gameObject || !cycle.TryImpact()) return;

            // The ring and shell share one hit. Damage does not interrupt the stroke.
            Vector3 point = contact.contactCount == 0 ? player.transform.position : contact.GetContact(0).point;
            player.ApplyDamage(new DamagePacket(settings.Damage, gameObject, CombatFaction.Environment,
                point, direction, settings.DamageType, settings.Extras));
        }

        internal void Release()
        {
            if (cycle == null || Phase == ClosingWallPhase.Ready || Phase == ClosingWallPhase.Spent) return;
            cycle.Release();
            if (Phase == ClosingWallPhase.Spent)
            {
                near.Drive(0f, 0);
                far.Drive(0f, 0);
            }
        }
    }
}

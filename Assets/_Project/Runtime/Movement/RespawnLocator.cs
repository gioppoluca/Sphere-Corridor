using UnityEngine.SceneManagement;
using SphereCorridor.Corridor.Grid;
using UnityEngine;

namespace SphereCorridor.Movement
{
    /// <summary>Remember actual ground contacts. Revalidate against live colliders only on recovery.</summary>
    internal sealed class RespawnLocator
    {
        private readonly Vector3[] history = new Vector3[48];
        private readonly RaycastHit[] supports = new RaycastHit[12];
        private readonly Collider[] overlaps = new Collider[24];
        private readonly Rigidbody player;
        private readonly Vector3 start;
        private readonly PhysicsScene world;
        private Bounds clearance;
        internal Corridor.CorridorSegmentStreamer ActiveCorridor { get; set; }
        internal Corridor.Generation.SplitJourney Split { get; set; }
        private int next;
        private int count;

        public RespawnLocator(Rigidbody player, Vector3 start)
        {
            this.player = player;
            this.start = start;
            world = player.gameObject.scene.GetPhysicsScene();
        }

        public void Reset(Vector3 position)
        {
            next = count = 0;
            Remember(position);
        }

        private float Floor(float x) => Split?.FloorY(x) ?? 0f;

        public void Remember(Vector3 position)
        {
            if (Mathf.Abs(position.y - start.y - Floor(position.x)) > 0.12f ||
                (count > 0 && (Previous(0) - position).sqrMagnitude < 0.16f))
            {
                return;
            }
            history[next] = position;
            next = (next + 1) % history.Length;
            count = Mathf.Min(count + 1, history.Length);
        }

        private Vector3 Previous(int offset) => history[(next + history.Length - offset - 1) % history.Length];

        public bool TryLocate(Vector3 death, bool fell, float approach, bool requireDeck, out Vector3 point)
        {
            // Use the active compound body so future ring modules automatically contribute.
            clearance = new Bounds(player.position, Vector3.zero);
            foreach (var part in player.GetComponentsInChildren<Collider>())
            {
                if (part.enabled && !part.isTrigger && part.attachedRigidbody == player)
                {
                    clearance.Encapsulate(part.bounds);
                }
            }
            clearance.center -= player.position;
            clearance.Encapsulate(Vector3.down * (start.y + 0.12f));
            clearance.Expand(0.06f);

            point = death;
            point.y = start.y + Floor(point.x);
            if (!fell && Mathf.Abs(death.y - point.y) < 0.15f && Safe(point, requireDeck))
            {
                return true;
            }

            // Leave room to repeat a jump. Never move forward past the cause of death.
            float limit = count > 0 ? Mathf.Min(death.x, Previous(0).x) : death.x;
            float preferred = fell ? limit - approach : limit;
            if (Split != null) preferred = Mathf.Max(preferred, Split.BackLimit);
            if (Split != null && !Split.Pending) preferred = Mathf.Max(preferred, Split.RecoveryStart);
            for (int i = 0; i < count; i++)
            {
                point = Previous(i);
                point.y = start.y + Floor(point.x);
                if (point.x <= preferred && Safe(point, requireDeck))
                {
                    return true;
                }
            }

            // The first metre of a landing or transfer cannot support the complete ring.
            if (Split != null && !Split.Pending && preferred <= Split.RecoveryStart)
            {
                point = new Vector3(Split.RecoveryStart, start.y + Floor(Split.RecoveryStart),
                    Split.CorridorAt(Split.RecoveryStart).Centre);
                if (Safe(point, requireDeck)) return true;
            }

            // Short history, a moved gate or a retired segment. Search the loaded deck only.
            point = new Vector3(preferred, start.y, death.z);
            for (int i = 0; i < 80; i++, point.x -= 0.5f)
            {
                point.y = start.y + Floor(point.x);
                if (Safe(point, requireDeck))
                {
                    return true;
                }
                point.z = Split?.CorridorAt(point.x).Centre ?? (start.z + (ActiveCorridor?.BendOffset(point.x) ?? 0f));
                if (Safe(point, requireDeck))
                {
                    return true;
                }
                point.z = death.z;
            }
            point = start;
            return Safe(point, requireDeck);
        }

        private bool Safe(Vector3 point, bool requireDeck)
        {
            if (Split != null && point.x < Split.BackLimit) return false;
            if (Split != null && !Split.Pending &&
                (point.x < Split.RecoveryStart || Mathf.Abs(point.z - Split.SafeZ(point.x, point.z)) > .01f)) return false;
            if (Split == null && ActiveCorridor?.Route?.Bend is Corridor.Generation.RoadShape bend)
            {
                float at = point.x - ActiveCorridor.BendStart;
                if (at >= 0 && at <= bend.ProjectedLength &&
                    Mathf.Abs(point.z - bend.SafeZ(at, point.z, ActiveCorridor.RunDefinition.Traversal.Extent)) > .01f)
                    return false;
            }
            // Probe each edge at the corresponding height on the active ramp.
            if (!Supported(point, requireDeck) ||
                !Supported(point - Vector3.right * 0.55f, requireDeck) ||
                !Supported(point + Vector3.right * 0.55f, requireDeck))
            {
                return false;
            }

            // Cover the shell, forward emitter and a gate retracted just below the floor.
            int hits = world.OverlapBox(point + clearance.center, clearance.extents,
                overlaps, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            if (hits == overlaps.Length)
            {
                return false;
            }
            for (int i = 0; i < hits; i++)
            {
                Collider other = overlaps[i];
                if (other.TryGetComponent<FloorPanel>(out _)) return false;
                if (other.attachedRigidbody == player || IsDeck(other))
                {
                    continue;
                }
                if (!requireDeck && other.attachedRigidbody == null && other.bounds.max.y <= 0.02f)
                {
                    continue;
                }
                return false;
            }
            return true;
        }

        private bool Supported(Vector3 point, bool requireDeck)
        {
            float deck = Floor(point.x);
            point.y = deck + 0.25f;
            int hits = world.Raycast(point, Vector3.down, supports, 0.29f, ~0, QueryTriggerInteraction.Ignore);
            bool supported = false;
            if (hits == supports.Length)
            {
                return false;
            }
            for (int i = 0; i < hits; i++)
            {
                RaycastHit hit = supports[i];
                if (hit.collider.TryGetComponent<FloorPanel>(out _)) return false;
                if (hit.collider.attachedRigidbody == null && Mathf.Abs(hit.point.y - deck) < 0.025f &&
                    (!requireDeck || IsDeck(hit.collider)))
                {
                    supported = true;
                }
            }
            return supported;
        }

        private static bool IsDeck(Collider other)
        {
            var grid = other.GetComponentInParent<GridSegmentAssembler>();
            return grid != null && grid.FloorLayer != null && other.transform.IsChildOf(grid.FloorLayer);
        }
    }
}

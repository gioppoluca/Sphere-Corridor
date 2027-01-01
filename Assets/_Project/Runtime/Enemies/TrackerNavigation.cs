using System.Collections.Generic;
using SphereCorridor.Corridor.Grid;
using UnityEngine;
using UnityEngine.AI;

namespace SphereCorridor.Enemies
{
    /// <summary>A hovering unit can cross gaps. It cannot cross solid content or leave its own segment.</summary>
    internal sealed class TrackerNavigation
    {
        private readonly SegmentBlueprintDefinition grid;
        private readonly Vector3 centre, half;
        private readonly Rigidbody body;
        private readonly RaycastHit[] hits = new RaycastHit[16];
        private readonly Vector3[] corners = new Vector3[32];
        private NavMeshData data;
        private NavMeshDataInstance instance;
        private NavMeshPath path;
        private bool attempted;
        private int count, corner;
        private float refresh;
        public float StartX => centre.x - grid.LengthMeters * .5f;
        public float EndX => centre.x + grid.LengthMeters * .5f;
        public float CombatEntry => StartX + grid.CellSize * grid.SafeEntryColumns;
        public float CombatExit => EndX - grid.CellSize * grid.SafeExitColumns;
        public bool IsCombat(float x) => x >= CombatEntry && x < CombatExit;
        public bool EscapeAvailable(Vector3 target)
        {
            int col = Mathf.FloorToInt((target.x - StartX) / grid.CellSize);
            int lane = Mathf.FloorToInt((target.z - centre.z + grid.WidthMeters * .5f) / grid.CellSize);
            if (col < grid.SafeEntryColumns || col >= grid.LengthCells - grid.SafeExitColumns ||
                lane < 0 || lane >= grid.WidthCells) return false;
            // Require a neighbouring escape strip. Reject gaps, altered handling and occupied cells.
            for (int side = -1; side <= 1; side += 2)
            {
                int next = lane + side;
                if (next < 0 || next >= grid.WidthCells) continue;
                bool clear = true;
                for (int i = col; i <= Mathf.Min(col + 5, grid.LengthCells - 1); ++i)
                {
                    if (!grid.GetFloorCell(i, next).Definition.IsSafeSupport ||
                        grid.GetNearBoundary(i).Definition?.IsClosingWall == true ||
                        grid.GetFarBoundary(i).Definition?.IsClosingWall == true)
                        clear = false;
                }
                if (!clear) continue;
                // Content is stored once at its origin, including multi-cell obstacles.
                for (int x = 0; clear && x < grid.LengthCells; ++x)
                for (int z = 0; z < grid.WidthCells; ++z)
                {
                    var item = grid.GetContentCell(x, z);
                    if (item.Definition == null || item.Definition.Sentry?.Style == PatrolStyle.Hunt) continue;
                    var area = item.Footprint(x, z);
                    if (area.xMin <= col + 5 && area.xMax > col && area.yMin <= next && area.yMax > next)
                    {
                        clear = false;
                        break;
                    }
                }
                if (clear) return true;
            }
            return false;
        }

        public bool AlongPath => corner < count;
        public TrackerNavigation(SegmentBlueprintDefinition grid, Vector3 centre, Rigidbody body, Vector3 size)
        {
            this.grid = grid;
            this.centre = centre;
            this.body = body;
            half = size * .5f;
        }

        public Vector3 Inside(Vector3 goal)
        {
            float side = grid.WidthMeters * .5f - half.z - .09f;
            return new Vector3(Mathf.Clamp(goal.x, StartX + half.x + .05f, EndX - half.x - .05f),
                body.position.y, Mathf.Clamp(goal.z, centre.z - side, centre.z + side));
        }

        // Include moving presses, gates, other enemies and newly exposed openings on every step.
        public bool Clear(Vector3 delta, Transform player)
        {
            float length = delta.magnitude;
            if (length < .0001f) return true;
            int n = Physics.BoxCastNonAlloc(body.position, half, delta / length, hits, Quaternion.identity,
                length + .015f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (n == hits.Length) return false;
            for (int i = 0; i < n; ++i)
            {
                var other = hits[i].collider;
                if (other.attachedRigidbody == body || other.transform.IsChildOf(player)) continue;
                if (other.GetComponentInParent<Combat.ProjectileInstance>() != null) continue;
                return false;
            }
            return true;
        }

        public void Move(Vector3 target, Transform player, float step)
        {
            Vector3 from = body.position;
            Vector3 next = Inside(target);
            if (Clear(next - from, player))
            {
                count = corner = 0;
                refresh = 0f;
            }
            else
            {
                if (Time.fixedTime >= refresh)
                {
                    refresh = Time.fixedTime + .18f;
                    Plan(from, next);
                }
                while (corner < count && (corners[corner] - from).sqrMagnitude < .01f) ++corner;
                if (corner >= count) return;
                next = corners[corner];
            }
            var end = Vector3.MoveTowards(from, next, step);
            if (Clear(end - from, player)) body.MovePosition(end);
        }

        private void Plan(Vector3 from, Vector3 goal)
        {
            count = corner = 0;
            if (!attempted) Build();
            if (!instance.valid) return;
            from.y = goal.y = centre.y;
            if (!NavMesh.SamplePosition(from, out var a, 1.5f, 1) ||
                !NavMesh.SamplePosition(goal, out var b, 1.5f, 1) ||
                !NavMesh.CalculatePath(a.position, b.position, 1, path)) return;
            count = path.GetCornersNonAlloc(corners);
            for (int i = 0; i < count; ++i) corners[i] = Inside(corners[i]);
        }

        private void Build()
        {
            attempted = true;
            if (NavMesh.GetSettingsCount() == 0) return;
            var settings = NavMesh.GetSettingsByIndex(0);
            settings.agentRadius = Mathf.Max(half.x, half.z) + .04f;
            settings.agentHeight = 1.4f;
            settings.agentClimb = .05f;
            settings.overrideVoxelSize = true;
            settings.voxelSize = .1f;
            settings.minRegionArea = 0f;
            var sources = new List<NavMeshBuildSource>();
            sources.Add(Box(Vector3.down * .1f, new Vector3(grid.LengthMeters, .2f, grid.WidthMeters), 0));
            for (int x = 0; x < grid.LengthCells; ++x)
            for (int z = 0; z < grid.WidthCells; ++z)
            {
                var cell = grid.GetContentCell(x,z);
                var def = cell.Definition;
                if (def == null || def.Retracts || def.Sentry != null) continue;
                var area = cell.Footprint(x,z);
                var pos = (grid.GetLocalCellCenter(area.xMin, area.yMin) +
                    grid.GetLocalCellCenter(area.xMax - 1, area.yMax - 1)) * .5f + def.LocalOffset;
                pos.y = 1f;
                var size = def.LocalScale;
                if ((cell.QuarterTurns & 1) != 0) size = new Vector3(size.z, 2, size.x);
                size.y = 2f;
                sources.Add(Box(pos, size, 1));
            }
            data = NavMeshBuilder.BuildNavMeshData(settings, sources,
                new Bounds(Vector3.zero, new Vector3(grid.LengthMeters, 6, grid.WidthMeters)),
                Vector3.zero, Quaternion.identity);
            if (data == null) return;
            instance = NavMesh.AddNavMeshData(data, centre, Quaternion.identity);
            path = new NavMeshPath();
        }

        private static NavMeshBuildSource Box(Vector3 point, Vector3 size, int area) =>
            new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Box, size = size, area = area,
                transform = Matrix4x4.TRS(point, Quaternion.identity, Vector3.one) };

        public void Release()
        {
            if (instance.valid) instance.Remove();
            if (data != null) Object.Destroy(data);
            data = null;
            attempted = false;
            count = corner = 0;
            refresh = 0f;
        }
    }
}

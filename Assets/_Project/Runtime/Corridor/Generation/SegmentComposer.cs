using Stat = SphereCorridor.Corridor.Generation.ElementParameter;
using System;
using System.Collections.Generic;
using SphereCorridor.Corridor.Grid;
using static SphereCorridor.Corridor.Generation.SegmentLayoutProfile;

namespace SphereCorridor.Corridor.Generation
{
    /// <summary>One forward-only composition cursor for a level. The selector owns prices and cooldowns.</summary>
    public sealed class SegmentComposer
    {
        private readonly LevelBudgetPlan plan;
        private readonly SegmentLayoutProfile layout;
        private readonly HazardSelection selection;
        private readonly List<HazardPlacement> placed = new List<HazardPlacement>();
        private readonly List<(int x, int lane, int turns)> options = new List<(int, int, int)>();
        private readonly Predicate<HazardRule> hasPosition;
        private readonly int[] occupied = new int[Columns];
        private readonly int[] wallSlots = new int[Columns];
        private GenerationRandom random;
        private readonly TraversalSolver solver;
        private readonly int[] rejected = new int[(int)TraversalRejection.Route + 1];
        private bool counting;
        private readonly RoadShape bend;
        private readonly TraversalProfile traversal;
        private RoadShape Shape => Index == plan.Budgets.Count - 1 ? bend : null;
        private int curveSkips;

        public int Rejections(TraversalRejection reason) => rejected[(int)reason];

        public int Index => selection.Index;
        public int Remaining => selection.Remaining;

        public SegmentComposer(LevelBudgetPlan plan, SegmentLayoutProfile layout, TraversalProfile traversal = null, RoadShape bend = null)
        {
            this.plan = plan ?? throw new ArgumentNullException(nameof(plan));
            if (layout == null) throw new ArgumentNullException(nameof(layout));
            layout.Validate();
            this.layout = layout;
            this.bend = bend;
            this.traversal = traversal;
            if (traversal != null) solver = new TraversalSolver(traversal, plan.Tier, layout.EntryColumns);
            selection = plan.BeginSelection();
            hasPosition = HasPosition;
        }

        public bool NextSegment()
        {
            if (!selection.NextSegment()) return false;
            solver?.Begin(placed, Index == plan.MidBossAfter);
            Array.Clear(rejected, 0, rejected.Length);
            groups.Clear();
            curveSkips = 0;
            placed.Clear();
            Array.Clear(occupied, 0, Columns);
            Array.Clear(wallSlots, 0, Columns);
            random = plan.PositionStream(Index, layout.LayoutVersion);
            return true;
        }

        public HazardExclusion Evaluate(int index, out int weight) =>
            selection.Evaluate(index, out weight, hasPosition);

        public bool TryPlace(out HazardPlacement placement)
        {
            placement = default;
            counting = true;
            groups.Clear();
            bool available = selection.TryDraw(out HazardDraw draw, hasPosition);
            counting = false;
            if (!available) return false;

            if (groups.TryGetValue(draw.Rule, out var group))
            {
                // Commit the exact positions already checked. No second lottery or partial squad.
                random = group.next;
                foreach (var part in group.items)
                {
                    placement = part.Rule == draw.Rule
                        ? new HazardPlacement(draw, part.Column, part.Lane, part.QuarterTurns, part.PositionTicket, part.PositionCount)
                        : part;
                    Reserve(placement);
                }
                return true;
            }

            // The filter above only checks existence. Each feasible (anchor, orientation)
            // now gets one ticket, irrespective of how many choices other types have.
            options.Clear();
            counting = true;
            bool found = FindPositions(draw.Rule, false);
            counting = false;
            if (!found)
                throw new InvalidOperationException("Candidate set changed during the draw.");
            if (draw.Rule.Exterior != null)
            {
                bool near = options.Exists(p => p.lane == 0);
                bool far = options.Exists(p => p.lane != 0);
                if (near && far)
                {
                    bool useFar = random.Next(100) < draw.Rule.Exterior.FarPercent;
                    options.RemoveAll(p => (p.lane != 0) != useFar);
                }
            }
            int ticket = random.Next(options.Count);
            var point = options[ticket];
            placement = new HazardPlacement(draw, point.x, point.lane, point.turns, ticket, options.Count);
            Reserve(placement);
            return true;
        }

        private void Reserve(HazardPlacement placement)
        {
            var point = (x: placement.Column, lane: placement.Lane);
            placed.Add(placement);
            if (placement.IsWallPair) wallSlots[point.x] |= 1 | (1 << (Lanes - 1));
            else if (placement.IsWall)
                for (int x = placement.Footprint.xMin; x < placement.Footprint.xMax; x++)
                    wallSlots[x] |= 1 << point.lane;
            if (ReservesFloor(placement.Rule))
            {
                var rect = placement.Footprint;
                int mask = placement.LaneMask;
                for (int x = rect.xMin; x < rect.xMax; x++) occupied[x] |= mask;
            }
        }

        private readonly Dictionary<HazardRule, (HazardPlacement[] items, GenerationRandom next)> groups =
            new Dictionary<HazardRule, (HazardPlacement[], GenerationRandom)>();
        private HazardRule groupRoot;

        private void Rollback(int count)
        {
            if (placed.Count == count) return;
            for (int i = placed.Count - 1; i >= count; --i)
            {
                var item = placed[i];
                var rect = item.Footprint;
                for (int x = rect.xMin; x < rect.xMax; ++x)
                {
                    if (item.IsWallPair) wallSlots[x] &= ~(1 | (1 << (Lanes - 1)));
                    else if (item.IsWall) wallSlots[x] &= ~(1 << item.Lane);
                    if (ReservesFloor(item.Rule)) occupied[x] &= ~item.LaneMask;
                }
            }
            placed.RemoveRange(count, placed.Count - count);
        }

        private bool HasPosition(HazardRule root)
        {
            if (root.Dependencies.Length == 0) return FindPositions(root, true);
            int start = placed.Count;
            var trial = random;
            var parts = new List<HazardRule>();
            foreach (int child in root.Dependencies)
                if (!selection.Present(child)) parts.Add(plan.Rules[child]);
            parts.Add(root);
            int probes = Columns * Lanes * parts.Count;
            bool Search(int depth)
            {
                if (depth == parts.Count) return true;
                var rule = parts[depth];
                options.Clear();
                if (!FindPositions(rule, false)) return false;
                var choices = options.ToArray();
                int offset = trial.Next(choices.Length);
                var draw = new HazardDraw(rule, 0, 0, 0, root.Id);
                for (int i = 0; i < choices.Length && probes-- > 0; ++i)
                {
                    int ticket = (offset + i) % choices.Length;
                    var point = choices[ticket];
                    Reserve(new HazardPlacement(draw, point.x, point.lane, point.turns, ticket, choices.Length));
                    if (Search(depth + 1)) return true;
                    Rollback(start + depth);
                }
                return false;
            }

            groupRoot = root;
            foreach (var part in parts)
                if (part.Unit?.Specialist == true) { groupRoot = part; break; }
            try
            {
                if (!Search(0)) return false;
                groups[root] = (placed.GetRange(start, parts.Count).ToArray(), trial);
                return true;
            }
            finally
            {
                Rollback(start);
                groupRoot = null;
            }
        }

        public ComposedSegment Snapshot() => Snapshot(null);

        internal ComposedSegment Snapshot(string segmentId)
        {
            if (Index < 0) throw new InvalidOperationException("Start a segment before taking a snapshot.");
            int[] path = new int[Columns];
            TraversalResult result = default;
            bool valid = solver == null ? HasPassage(0, 0, 0, path) :
                solver.Solve(occupied, placed, null, path, out result);
            if (!valid) throw new InvalidOperationException("No continuous passage.");
            return new ComposedSegment(plan, layout, Index, plan.Budgets[Index], Remaining, placed.ToArray(), path, result, segmentId, Shape, curveSkips, traversal?.Cruise ?? 0f);
        }

        private static bool ReservesFloor(HazardRule rule) =>
            rule.Exterior != null || !(rule.Source is BoundaryTileDefinition tile) || tile.LatchDepth > 0f || tile.IsClosingWall || tile.ExposesEdge;

        private bool FindPositions(HazardRule rule, bool firstOnly)
        {
            var item = rule.Source as SegmentPlaceableDefinition;
            var panel = rule.Source as BoundaryTileDefinition;
            if (item != null && item.Sentry != null && item.Sentry.Style == Enemies.PatrolStyle.Hunt)
                foreach (var existing in placed)
                    if (existing.Rule.Source is SegmentPlaceableDefinition other && other.Sentry != null &&
                        other.Sentry.Style == Enemies.PatrolStyle.Hunt) return false;
            if (item?.Sentry?.Specialist == true)
                foreach (var existing in placed)
                    if (existing.Rule.Unit?.Specialist == true) return false;
            if (item != null && item.IsDevice && solver == null) return false;
            if (panel != null && panel.LatchDepth > CellSize) return false;

            bool pair = panel != null && panel.IsClosingWall;
            if (rule.Exterior != null && solver == null) return false;
            if (panel != null && panel.ExposesEdge && solver == null) return false;
            if (pair && (solver == null || !rule.Stats.Walls.Fits(Lanes))) return false;
            bool reservesFloor = ReservesFloor(rule);
            int rotations = item != null && layout.CanTurn(item) ? 2 : 1;
            for (int turn = 0; turn < rotations; turn++)
            {
                int length = turn == 0 ? rule.Length : rule.Width;
                int width = turn == 0 ? rule.Width : rule.Length;
                if (length > Columns || width > Lanes || (item != null && !Fits(item, length, width, turn, rule.Stats)))
                    continue;

                for (int x = layout.EntryColumns; x + length <= Columns - layout.ExitColumns; x++)
                {
                    int laneStep = pair ? Lanes : panel != null ? Lanes - 1 : 1;
                    for (int lane = 0; lane + width <= Lanes; lane += laneStep)
                    {
                        if (Shape != null && !Shape.CanPlace(rule, x, lane, length, width, turn, traversal))
                        {
                            if (counting) curveSkips++;
                            continue;
                        }
                        if (item?.Sentry?.Specialist == true && !FitsSquad(rule, x, lane, width)) continue;
                        var reason = TraversalRejection.None;
                        if (rule.Source is FloorTileDefinition tile && tile.Effect == FloorEffect.Alarm &&
                            !CanAlert(rule.Stats[Stat.SoundRadius], x, lane))
                        {
                            if (counting) rejected[(int)TraversalRejection.Pressure]++;
                            continue;
                        }
                        int mask = pair ? rule.Stats.Walls.SweptMask(Lanes) : ((1 << width) - 1) << lane;
                        if (((panel != null || item?.IsField == true) && !WallSpace(x, length, mask)) ||
                            (reservesFloor && !CanReserve(x, length, mask)) ||
                            (panel != null && !reservesFloor && (occupied[x] & mask) != 0))
                            reason = TraversalRejection.Occupied;
                        else if (solver != null)
                        {
                            var probe = new HazardPlacement(new HazardDraw(rule, 0, 0, 0),
                                x + (length - 1) / 2, lane + (width - 1) / 2, turn, 0, 0);
                            reason = solver.CheckWindow(probe, placed, groupRoot);
                            if (reason == TraversalRejection.None && !solver.Solve(occupied, placed,
                                reservesFloor ? probe : (HazardPlacement?)null, null, out _))
                                reason = TraversalRejection.Route;
                        }
                        if (reason != TraversalRejection.None)
                        {
                            if (counting) rejected[(int)reason]++;
                            continue;
                        }
                        if (firstOnly) return true;

                        // ContentGridCell uses a central anchor, biased to the lower index on even spans.
                        options.Add((x + (length - 1) / 2, lane + (width - 1) / 2, turn));
                    }
                }
            }
            return !firstOnly && options.Count != 0;
        }

        private bool FitsSquad(HazardRule rule, int x, int lane, int width)
        {
            if (x < layout.EntryColumns + 4) return false;
            foreach (var ally in placed)
            {
                if (!rule.Requires(ally.Rule.Id) || ally.Rule.Unit == null) continue;
                int dx = ally.Column - x;
                if (rule.Unit.Role == Enemies.SquadRole.Scout && (dx < 3 || dx > 6)) return false;
                float dz = ally.Lane + (ally.Footprint.height - 1) * .5f - lane - (width - 1) * .5f;
                float range = rule.Stats[Stat.Detection] / CellSize;
                if (dx * dx + dz * dz > range * range) return false;
            }
            return true;
        }

        private bool CanAlert(float radius, int column, int lane)
        {
            foreach (var other in placed)
            {
                if (!(other.Rule.Source is SegmentPlaceableDefinition item) || item.Sentry == null ||
                    item.Sentry.Specialist || item.Sentry.FixedMount || item.Sentry.Style == Enemies.PatrolStyle.Blink ||
                    other.Column <= column) continue;
                float x = CellSize * (other.Column - column);
                float z = CellSize * (other.Lane + (other.Footprint.height - 1) * .5f - lane);
                if (x * x + z * z <= radius * radius) return true;
            }
            return false;
        }

        private static bool Fits(SegmentPlaceableDefinition item, int length, int width, int turn, ElementStats stats)
        {
            var scale = item.LocalScale;
            var offset = item.LocalOffset;
            float patrol = stats.Has(Stat.PatrolRadius) ? stats[Stat.PatrolRadius] : 0f;
            // The assembler rotates the mesh but adds LocalOffset in grid axes.
            return (turn == 0 ? scale.x : scale.z) + 2f * (Math.Abs(offset.x) + stats.Read(Stat.HuntReach, 0f)) <= length * CellSize &&
                (turn == 0 ? scale.z : scale.x) + 2f * (Math.Abs(offset.z) + patrol) <= width * CellSize;
        }

        private bool WallSpace(int start, int length, int mask)
        {
            for (int x = start; x < start + length; x++)
                if ((wallSlots[x] & mask) != 0) return false;
            return true;
        }

        private bool CanReserve(int x, int length, int mask)
        {
            int first = Math.Max(0, x - layout.ClearanceColumns);
            int end = Math.Min(Columns, x + length + layout.ClearanceColumns);
            for (int i = first; i < end; i++)
                if ((occupied[i] & mask) != 0) return false;

            return solver != null || HasPassage(x, x + length, mask, null);
        }

        // A bit denotes the lower lane of a free, two-cell-wide strip. Cross each boundary
        // straight, then stay or shift by one within the new column without clipping corners.
        // Recompute after each candidate: the route is never another authored layout.
        private bool HasPassage(int first, int end, int extra, int[] path)
        {
            const int pairs = (1 << (Lanes - 1)) - 1;
            const int centre = Lanes / 2 - 1;
            int reachable = 1 << centre;
            for (int x = 0; x < Columns; x++)
            {
                int blocked = occupied[x] | (x >= first && x < end ? extra : 0);
                int free = pairs & ~(blocked | (blocked >> 1));
                int aligned = reachable & free;
                if (aligned == 0) return false;
                if (path != null) path[x] = aligned;
                reachable = x == 0 ? aligned : free & (aligned | (aligned << 1) | (aligned >> 1));
            }
            if ((reachable & (1 << centre)) == 0) return false;
            if (path != null)
            {
                int lane = centre;
                for (int x = Columns - 1; x >= 0; x--)
                {
                    int aligned = path[x];
                    path[x] = lane;
                    if ((aligned & (1 << lane)) == 0)
                        lane += lane > 0 && (aligned & (1 << (lane - 1))) != 0 ? -1 : 1;
                }
            }
            return true;
        }
    }
}

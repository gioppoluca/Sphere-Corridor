using Stat = SphereCorridor.Corridor.Generation.ElementParameter;
using System;
using System.Collections.Generic;
using SphereCorridor.Corridor.Grid;
using static SphereCorridor.Corridor.Generation.SegmentLayoutProfile;

namespace SphereCorridor.Corridor.Generation
{
    public enum Crossing { Drive, Jump, Fire, Wait }
    public enum TraversalRejection { None, Occupied, Connector, Warning, Pressure, Route }

    public readonly struct TraversalResult
    {
        public Crossing Action { get; }
        public int Column { get; }
        public int Shots { get; }

        internal TraversalResult(Crossing action, int column, int shots)
        {
            Action = action;
            Column = column;
            Shots = shots;
        }
    }

    /// <summary>Reusable scratch space owned by a single composition cursor.</summary>
    internal sealed class TraversalSolver
    {
        private const int Centre = Lanes / 2 - 1;
        private const int Pairs = (1 << (Lanes - 1)) - 1;
        private readonly int[] free = new int[Columns];
        private readonly int[] reachable = new int[Columns];
        private readonly int[] shifted = new int[Columns];
        private readonly TraversalProfile profile;
        private readonly int tier;
        private readonly int entry;
        private readonly int duration;
        private int previousEnd;

        public TraversalSolver(TraversalProfile profile, int tier, int entry)
        {
            profile.Validate();
            this.profile = profile;
            this.tier = tier;
            this.entry = entry;
            duration = profile.ShiftColumns;
        }

        public void Begin(List<HazardPlacement> previous, bool afterArena)
        {
            previousEnd = 0;
            if (afterArena) return;
            foreach (var other in previous)
                if (other.Rule.Cost > 0) previousEnd = Math.Max(previousEnd, other.Footprint.xMax);
        }

        private float Approach(HazardPlacement hazard)
        {
            if (hazard.Rule.Exterior != null) return hazard.Rule.Stats[Stat.Detection];
            if (hazard.IsWallPair) return hazard.Rule.Stats.Walls.TriggerDistance;
            var item = hazard.Rule.Source as SegmentPlaceableDefinition;
            if (item == null) return 0;
            if (item.IsField) return profile.StopDistance;
            if (item.IsDevice && item.Device != Mechanism.Reflector && item.Device != Mechanism.Smoke)
                return profile.WarningDistance;
            if (item.Sentry != null) return item.Sentry.Specialist ? 0 : hazard.Rule.Stats[Stat.Detection];
            return item.Retracts ? profile.WarningDistance : 0;
        }

        private int Clearance(FloorTileDefinition tile, ElementStats stats) =>
            tile.Effect == FloorEffect.Slippery || tile.Effect == FloorEffect.Propulsion ||
            tile.Effect == FloorEffect.Brake || tile.Effect == FloorEffect.Launcher ?
                profile.RecoveryColumns(tile, stats) : 0;

        private bool RecoveryOverlap(HazardPlacement first, HazardPlacement second)
        {
            if (!(first.Rule.Source is FloorTileDefinition tile) || !tile.IsSpecial) return false;
            var a = first.Footprint;
            var b = second.Footprint;
            return b.xMax > a.xMax && b.xMin < a.xMax + Clearance(tile, first.Rule.Stats) &&
                a.yMin <= b.yMax && b.yMin <= a.yMax && Clearance(tile, first.Rule.Stats) > 0;
        }

        // Solids share one steering task. Timed gates and patrols add independent demands.
        public TraversalRejection CheckWindow(HazardPlacement candidate, List<HazardPlacement> placed, HazardRule group = null)
        {
            var rect = candidate.Footprint;
            if (candidate.Rule.Source is FloorTileDefinition tile && tile.IsSpecial)
            {
                if (rect.xMin * CellSize < profile.WarningDistance + profile.Extent)
                    return TraversalRejection.Warning;
                if (tile.Effect == FloorEffect.Fragile &&
                    candidate.Rule.Stats[Stat.Duration] < CellSize / profile.Cruise + profile.PhysicsStep)
                    return TraversalRejection.Warning;
                if (rect.xMax + Clearance(tile, candidate.Rule.Stats) > Columns) return TraversalRejection.Connector;
            }
            foreach (var other in placed)
                if (RecoveryOverlap(candidate, other) || RecoveryOverlap(other, candidate))
                    return TraversalRejection.Pressure;
            float buffer = profile.WarningDistance + 2 * profile.Extent;
            if (previousEnd > 0 && (Columns - previousEnd + rect.xMin) * CellSize < buffer)
                return TraversalRejection.Connector;

            var item = candidate.Rule.Source as SegmentPlaceableDefinition;
            float lead = Approach(candidate);
            if (candidate.Rule.Source is BoundaryTileDefinition boundary && boundary.ExposesEdge &&
                rect.xMin * CellSize < profile.WarningDistance + profile.Extent)
                return TraversalRejection.Warning;
            if (candidate.Rule.Exterior != null)
            {
                var rule = candidate.Rule;
                var frame = (BoundaryTileDefinition)rule.Source;
                if (lead < profile.StopDistance + 1 || lead > profile.VisibleDistance ||
                    rule.Stats[Stat.Warning] < profile.ReactionSeconds ||
                    !rule.Exterior.Fits(rule.Stats, rule.Weapon.ProjectilePrefab.CollisionRadius,
                        frame.Height, frame.Thickness, profile.PhysicsStep) ||
                    (rect.xMin - entry) * CellSize < lead || (Columns - rect.xMax) * CellSize < buffer)
                    return TraversalRejection.Warning;
                foreach (var other in placed)
                    if (other.Rule.Exterior != null) return TraversalRejection.Pressure;
            }
            if (item != null && item.IsDevice)
            {
                if (rect.xMin * CellSize < profile.WarningDistance + profile.Extent)
                    return TraversalRejection.Warning;
                if (item.Device != Mechanism.Reflector &&
                    candidate.Rule.Stats[Stat.Warning] < profile.ReactionSeconds + profile.PhysicsStep)
                    return TraversalRejection.Warning;
                if (item.IsField && ((rect.xMin - entry) * CellSize < profile.StopDistance ||
                    (Columns - rect.xMax) * CellSize < buffer ||
                    profile.StopDistance + .25f > profile.VisibleDistance ||
                    candidate.Rule.Stats[Stat.OpenTime] < profile.ReactionSeconds + (2 * profile.Extent + CellSize) / profile.Cruise))
                    return TraversalRejection.Warning;
            }
            if (candidate.IsWallPair)
            {
                var trap = candidate.Rule.Stats.Walls;
                if (!profile.CanStopBefore(trap) || (rect.xMin - entry) * CellSize < lead ||
                    (Columns - rect.xMax) * CellSize < buffer)
                    return TraversalRejection.Warning;
            }
            if (item != null && item.Sentry != null && !item.Sentry.Specialist)
            {
                var drone = item.Sentry;
                if (!profile.CanDodge(drone, candidate.Rule.Weapon, candidate.Rule.Stats) || candidate.Rule.Stats[Stat.Detection] < buffer ||
                    (rect.xMin - entry) * CellSize < candidate.Rule.Stats[Stat.Detection] ||
                    (Columns - rect.xMax) * CellSize < buffer)
                    return TraversalRejection.Warning;
            }
            if (item != null && item.Retracts && candidate.Rule.Stats[Stat.Warning] < profile.ReactionSeconds)
                return TraversalRejection.Warning;

            foreach (var other in placed)
            {
                // Only an explicitly coordinated pair can share a warning window. Each member
                // still reserves its full footprint and the solver must prove a continuous bypass.
                if (group?.Unit?.Specialist == true && other.Rule.Unit != null && candidate.Rule.Unit != null &&
                    group.Requires(other.Rule.Id) && (candidate.Rule == group ||
                    (group.Unit.Role == Enemies.SquadRole.Coordinator && group.Requires(candidate.Rule.Id) &&
                     !other.Rule.Unit.FixedMount && !candidate.Rule.Unit.FixedMount &&
                     !candidate.Rule.Unit.Specialist && !other.Rule.Unit.Specialist &&
                     other.Rule.Unit.HuntGraph != null && candidate.Rule.Unit.HuntGraph != null))) continue;
                float otherLead = Approach(other);
                if (lead == 0 && otherLead == 0) continue;
                var r = other.Footprint;
                if ((r.xMin - rect.xMax) * CellSize >= Math.Max(otherLead, profile.WarningDistance) ||
                    (rect.xMin - r.xMax) * CellSize >= Math.Max(lead, profile.WarningDistance)) continue;

                // Noise starts on entry to the tile. From that edge to the patrol zone
                // keep a full reaction window, even at top speed. The bypass still applies.
                if (candidate.Rule.Source is FloorTileDefinition alarm && alarm.Effect == FloorEffect.Alarm &&
                    other.Rule.Source is SegmentPlaceableDefinition listener &&
                    listener.Sentry != null && listener.Sentry.Style == Enemies.PatrolStyle.Hunt &&
                    (r.xMin - rect.xMin) * CellSize >= profile.WarningDistance + profile.Extent &&
                    (other.Column - candidate.Column) * CellSize > otherLead)
                    continue;

                // Only tier 3 can combine a closed gate and a passive solid on separate lanes.
                var second = other.Rule.Source as SegmentPlaceableDefinition;
                if (tier == 3 && item != null && second != null && item.Sentry == null &&
                    second.Sentry == null && item.Retracts != second.Retracts &&
                    (rect.yMax <= r.yMin || rect.yMin >= r.yMax)) continue;
                return TraversalRejection.Pressure;
            }
            return TraversalRejection.None;
        }

        // The extra footprint is provisional. No accepted placement is changed by a probe.
        public bool Solve(int[] occupied, List<HazardPlacement> placed, HazardPlacement? extra,
            int[] path, out TraversalResult result)
        {
            result = default;
            var rect = extra?.Footprint ?? default;
            int extraMask = extra?.LaneMask ?? 0;
            for (int x = 0; x < Columns; x++)
            {
                int blocked = occupied[x] | (x >= rect.xMin && x < rect.xMax ? extraMask : 0);
                free[x] = Pairs & ~(blocked | (blocked >> 1));
            }
            if (Trace(path)) return true;
            // A powered fence reserves the entire throat, including its switch.
            // Verify a clear straight braking run and the centred crossing separately.
            for (int i = 0; i < placed.Count + (extra.HasValue ? 1 : 0); ++i)
            {
                var h = i < placed.Count ? placed[i] : extra.Value;
                if (!(h.Rule.Source is SegmentPlaceableDefinition gate) || !gate.IsField) continue;
                var area = h.Footprint;
                int first = area.xMin - (int)Math.Ceiling(profile.StopDistance / CellSize);
                if (first < entry || area.xMax >= Columns) return false;
                for (int x = area.xMin; x < area.xMax; ++x) free[x] = 1 << Centre;
                bool safe = Trace(path, first, area.xMax);
                if (safe) result = new TraversalResult(Crossing.Wait, area.xMax - 1, 0);
                return safe;
            }
            // A press consumes the whole column. Only allow traversal AFTER a verified stop
            // and reopening. No jump, shot or lane change is required during the brake window.
            for (int i = 0; i < placed.Count + (extra.HasValue ? 1 : 0); i++)
            {
                var pair = i < placed.Count ? placed[i] : extra.Value;
                if (!pair.IsWallPair) continue;
                var trap = pair.Rule.Stats.Walls;
                int col = pair.Column;
                int lead = (int)Math.Ceiling(trap.TriggerDistance / CellSize);
                if (!profile.CanStopBefore(trap) || col - lead < entry || col + 1 >= Columns) return false;
                int saved = free[col];
                free[col] = 1 << Centre;
                bool canWait = Trace(path, col - lead, col + 1);
                free[col] = saved;
                if (canWait) result = new TraversalResult(Crossing.Wait, col, 0);
                return canWait;
            }
            if (tier == 0) return false;

            // At most one assisted crossing. Reserve a straight approach and clear landing.
            for (int i = 0; i < placed.Count + (extra.HasValue ? 1 : 0); i++)
            {
                var h = i < placed.Count ? placed[i] : extra.Value;
                var r = h.Footprint;
                int x = r.xMin;
                if (r.width != 1 || x < 1 || x >= Columns - 1) continue;
                int shots = 0;
                int before, after, targets;
                if (h.Rule.Source is FloorTileDefinition)
                {
                    if (((FloorTileDefinition)h.Rule.Source).IsSpecial || !profile.CanJump) continue;
                    before = (int)Math.Ceiling((profile.Cruise * profile.ReactionSeconds + profile.Extent +
                        profile.Cruise * profile.JumpWindow + CellSize / 2) / CellSize);
                    after = (int)Math.Ceiling(profile.Cruise * profile.FlightSeconds / CellSize);
                    targets = Pairs & ((1 << r.yMin) | ((1 << r.yMin) >> 1));
                }
                else
                {
                    if (!(h.Rule.Source is SegmentPlaceableDefinition obstacle) ||
                        h.QuarterTurns != 0 || r.height != 2) continue;
                    shots = profile.RequiredShots(obstacle, h.Rule.Stats);
                    before = (int)Math.Floor(profile.VisibleDistance / CellSize);
                    after = 1;
                    float face = before * CellSize + obstacle.LocalOffset.x - obstacle.LocalScale.x / 2;
                    if (!profile.CanShoot(shots, face)) continue;
                    targets = 1 << r.yMin;
                }
                if (x < before || x + after >= Columns || !Quiet(placed, extra, x - before, x + after))
                    continue;

                int blocked = (occupied[x] | (x >= rect.xMin && x < rect.xMax ? extraMask : 0))
                    & ~(((1 << r.height) - 1) << r.yMin);
                int old = free[x];
                free[x] = targets & ~(blocked | (blocked >> 1));
                bool valid = Trace(path, x - before, x + after);
                free[x] = old;
                if (!valid) continue;
                result = new TraversalResult(shots == 0 ? Crossing.Jump : Crossing.Fire, x, shots);
                return true;
            }
            return false;
        }

        private bool Quiet(List<HazardPlacement> placed, HazardPlacement? extra, int first, int last)
        {
            for (int i = 0; i < placed.Count + (extra.HasValue ? 1 : 0); i++)
            {
                var h = i < placed.Count ? placed[i] : extra.Value;
                float lead = Approach(h);
                if (lead > 0 && h.Footprint.xMin * CellSize - lead < (last + 1) * CellSize &&
                    h.Footprint.xMax >= first) return false;
            }
            return true;
        }

        // Each bit represents a strip two lanes wide. A shift reserves the whole swept
        // rectangle over k intervals, starting and ending at zero lateral velocity.
        private bool Trace(int[] path, int first = -1, int last = -1)
        {
            reachable[0] = free[0] & (1 << Centre);
            for (int x = 1; x < Columns; x++)
            {
                int straight = reachable[x - 1] & free[x];
                int changes = 0;
                if (x >= duration && (x <= first || x - duration >= last))
                {
                    int open = free[x];
                    for (int j = x - 1; j >= x - duration; j--) open &= free[j];
                    int from = reachable[x - duration] & open;
                    changes = ((from << 1) | (from >> 1)) & open;
                    shifted[x] = from;
                }
                reachable[x] = straight | changes;
            }
            if ((reachable[Columns - 1] & (1 << Centre)) == 0) return false;
            if (path == null) return true;
            int lane = Centre;
            for (int x = Columns - 1; x > 0;)
            {
                path[x] = lane;
                if ((reachable[x - 1] & (1 << lane)) != 0) { x--; continue; }
                int preferred = lane < Centre ? 1 : -1;
                if (lane + preferred < 0 || lane + preferred >= Lanes - 1 ||
                    (shifted[x] & (1 << (lane + preferred))) == 0) preferred = -preferred;
                lane += preferred;
                for (int j = 1; j < duration; j++) path[x - j] = lane;
                x -= duration;
            }
            path[0] = Centre;
            return true;
        }
    }
}

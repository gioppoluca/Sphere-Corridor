using System;
using System.Collections.Generic;
using SphereCorridor.Corridor.Grid;
using UnityEngine;
using static SphereCorridor.Corridor.Generation.SegmentLayoutProfile;

namespace SphereCorridor.Corridor.Generation
{
    public readonly struct HazardPlacement
    {
        public HazardDraw Draw { get; }
        public HazardRule Rule => Draw.Rule;
        public int Column { get; }
        public int Lane { get; }
        public int QuarterTurns { get; }
        public int PositionTicket { get; }
        public int PositionCount { get; }
        public bool IsWall => Rule.Source is BoundaryTileDefinition;
        public bool IsWallPair => Rule.Source is BoundaryTileDefinition wall && wall.IsClosingWall;
        // The envelope spans both sides for conflict checks. Traversal requires waiting for both sides to reopen.
        internal int LaneMask => IsWallPair
            ? Rule.Stats.Walls.SweptMask(Lanes)
            : ((1 << Footprint.height) - 1) << Footprint.yMin;
        public RectInt Footprint => IsWallPair ? new RectInt(Column, 0, 1, Lanes)
            : Rule.Source is SegmentPlaceableDefinition item
            ? new ContentGridCell(item, QuarterTurns).Footprint(Column, Lane)
            : new RectInt(Column, Lane, Rule.Length, 1);

        internal HazardPlacement(HazardDraw draw, int column, int lane, int turns, int ticket, int count)
        {
            Draw = draw;
            Column = column;
            Lane = lane;
            QuarterTurns = turns;
            PositionTicket = ticket;
            PositionCount = count;
        }
    }

    /// <summary>One immutable layout snapshot. No scene objects or persisted blueprints are needed.</summary>
    public sealed class ComposedSegment
    {
        public int Index { get; }
        public string SegmentId { get; }
        public RoadShape Shape { get; }
        public StationKind Station { get; }
        public float FlybySpeed { get; }
        public bool IsFlyby => FlybySpeed > 0f;
        public int CurveSkips { get; }
        public TraversalResult Traversal { get; }
        public int Budget { get; }
        public int Remaining { get; }
        public int Spent { get; }
        public int Overrun => Math.Max(0, Spent - Budget);
        public int EntryColumns { get; }
        public int ExitColumns { get; }
        public IReadOnlyList<HazardPlacement> Placements { get; }
        public IReadOnlyList<int> Passage { get; }
        private readonly FloorTileDefinition floor;
        private readonly BoundaryTileDefinition wall;

        public Progression.BonusRule Reward { get; }
        public int RewardIndex { get; } = -1;

        internal ComposedSegment(LevelBudgetPlan plan, SegmentLayoutProfile layout, int index, int budget, int remaining,
            HazardPlacement[] placements, int[] passage, TraversalResult traversal, string segmentId = null, RoadShape shape = null, int curveSkips = 0, float cruise = 0f)
        {
            Shape = shape;
            CurveSkips = curveSkips;
            Traversal = traversal;
            Index = index;
            SegmentId = segmentId ?? $"traversal_{index + 1:D3}";
            Budget = budget;
            Remaining = remaining;
            foreach (var part in placements) Spent = checked(Spent + part.Rule.Cost);
            if (Remaining != Math.Max(0, budget - Spent)) throw new InvalidOperationException("Inconsistent segment cost.");
            EntryColumns = layout.EntryColumns;
            ExitColumns = layout.ExitColumns;
            floor = layout.Floor;
            wall = layout.Wall;
            Placements = Array.AsReadOnly(placements);
            Passage = Array.AsReadOnly(passage);

            // The drone already reserves its aperture. Require a clear two-lane strip
            // for the capture, carriage and release without changing the hazard draw.
            if (shape == null)
            {
                foreach (var port in placements)
                {
                    if (port.Rule.Exterior == null) continue;
                    bool clear = true;
                    foreach (var other in placements)
                    {
                        if (other.Rule.Exterior != null) continue;
                        var r = other.Footprint;
                        if (r.xMax <= port.Column - 2 || r.xMin > port.Column + 1) continue;
                        if (other.IsWallPair || (port.Lane == 0 ? r.yMin < 2 : r.yMax > Lanes - 2))
                        { clear = false; break; }
                    }
                    if (clear)
                    {
                        var stationRoll = plan.Stream(unchecked(0x53000000 + index));
                        Station = port.Rule.Exterior.Stations.Select(plan.Level, stationRoll.Next(100));
                    }
                    var flight = port.Rule.Exterior;
                    var flybyRoll = plan.Stream(unchecked(0x46000000 + index));
                    if (Station != StationKind.Rail && cruise > 0f && flight.SelectFlyby(plan.Level, flybyRoll.Next(100)))
                    {
                        var stats = port.Rule.Stats;
                        FlybySpeed = Enemies.FlybyPass.PlanSpeed((port.Column + .5f) * CellSize,
                            Columns * CellSize, cruise, stats[ElementParameter.ShotSpeed],
                            stats[ElementParameter.PatrolSpeed], Lanes * CellSize * .5f);
                        Station = StationKind.None;
                    }
                }
            }

            // One opportunity per segment, on an independent stream after the geometry is frozen.
            var rng = plan.Stream(unchecked(0x41000000 + index));
            if (rng.Next(100) >= plan.Bonuses.AllowancePercent(plan.Level)) return;
            int candidates = 0;
            for (int i = 0; i < placements.Length; i++)
            {
                int chance = placements[i].Rule.DropPercent;
                if (chance <= 0 || rng.Next(100) >= chance) continue;
                // Reservoir sampling gives each eligible carrier equal odds regardless of order.
                candidates++;
                if (rng.Next(candidates) == 0) RewardIndex = i;
            }
            if (candidates > 0) Reward = plan.Rewards.Choose(ref rng);
            if (Reward == null) RewardIndex = -1;
        }

        /// <summary>Creates an unsaved recipe compatible with GridSegmentAssembler. Caller owns its lifetime.</summary>
        public SegmentBlueprintDefinition CreateBlueprint() => Build(SegmentId,
            floor, wall, EntryColumns, ExitColumns, Placements, RewardIndex, Reward, Station, FlybySpeed);

        internal static SegmentBlueprintDefinition CreateEmpty(SegmentLayoutProfile layout, string id) =>
            Build(id, layout.Floor, layout.Wall, layout.EntryColumns, layout.ExitColumns, Array.Empty<HazardPlacement>());

        private static SegmentBlueprintDefinition Build(string id, FloorTileDefinition floor, BoundaryTileDefinition wall,
            int entry, int exit, IReadOnlyList<HazardPlacement> placements,
            int rewardIndex = -1, Progression.BonusRule reward = null, StationKind station = StationKind.None, float flybySpeed = 0f)
        {
            var floors = new FloorGridCell[Columns * Lanes];
            var content = new ContentGridCell[floors.Length];
            var near = new BoundaryGridCell[Columns];
            var far = new BoundaryGridCell[Columns];
            for (int i = 0; i < floors.Length; i++) floors[i] = new FloorGridCell(floor);
            for (int x = 0; x < Columns; x++) near[x] = far[x] = new BoundaryGridCell(wall);

            for (int i = 0; i < placements.Count; i++)
            {
                var placement = placements[i];
                int index = placement.Column * Lanes + placement.Lane;
                switch (placement.Rule.Source)
                {
                    case SegmentPlaceableDefinition item:
                        content[index] = new ContentGridCell(item, placement.QuarterTurns, placement.Rule.Weapon,
                            i == rewardIndex ? reward : null, i == rewardIndex ? id + "/" + i : null, placement.Rule.Stats);
                        break;
                    case FloorTileDefinition tile:
                        floors[index] = new FloorGridCell(tile, stats: placement.Rule.Stats);
                        break;
                    case BoundaryTileDefinition panel:
                        if (panel.IsClosingWall)
                        {
                            near[placement.Column] = far[placement.Column] = new BoundaryGridCell(panel, placement.Rule.Stats);
                            break;
                        }
                        var side = placement.Lane == 0 ? near : far;
                        for (int x = placement.Footprint.xMin; x < placement.Footprint.xMax; ++x)
                            side[x] = new BoundaryGridCell(panel, placement.Rule.Stats,
                                placement.Rule.Exterior == null ? null : placement.Rule,
                                placement.Rule.Exterior == null ? StationKind.None : station,
                                placement.Rule.Exterior == null ? 0f : flybySpeed);
                        break;
                    default:
                        throw new InvalidOperationException("Missing definition in generated layout.");
                }
            }

            var blueprint = ScriptableObject.CreateInstance<SegmentBlueprintDefinition>();
            blueprint.Configure(id, Columns, Lanes, CellSize,
                entry, exit, 1, floors, content, near, far);
            return blueprint;
        }
    }
}

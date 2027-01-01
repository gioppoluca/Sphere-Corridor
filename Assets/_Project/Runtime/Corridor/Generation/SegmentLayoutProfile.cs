using System;
using SphereCorridor.Corridor.Grid;
using UnityEngine;

namespace SphereCorridor.Corridor.Generation
{
    /// <summary>Connector dimensions are shared with both bays. This asset contains no authored coordinates.</summary>
    [CreateAssetMenu(fileName = "SegmentLayout", menuName = "Sphere Corridor/Generation/Segment Layout")]
    public sealed class SegmentLayoutProfile : ScriptableObject
    {
        public const int Columns = 20;
        public const int Lanes = 6;
        public const float CellSize = 2f;

        [SerializeField, Min(1)] private int layoutVersion = 1;
        [SerializeField] private FloorTileDefinition floor;
        [SerializeField] private BoundaryTileDefinition wall;
        [SerializeField, Min(2)] private int entryColumns = 2;
        [SerializeField, Min(2)] private int exitColumns = 2;
        [Tooltip("Empty columns between footprints sharing a lane.")]
        [SerializeField, Min(0)] private int clearanceColumns = 1;
        [Tooltip("Only non-directional props with a second legal orientation.")]
        [SerializeField] private SegmentPlaceableDefinition[] quarterTurnAllowed = Array.Empty<SegmentPlaceableDefinition>();

        public int LayoutVersion => layoutVersion;
        public FloorTileDefinition Floor => floor;
        public BoundaryTileDefinition Wall => wall;
        public int EntryColumns => entryColumns;
        public int ExitColumns => exitColumns;
        public int ClearanceColumns => clearanceColumns;

        internal bool CanTurn(SegmentPlaceableDefinition item) =>
            Array.IndexOf(quarterTurnAllowed, item) >= 0;

        internal void Validate()
        {
            if (layoutVersion < 1 || entryColumns < 2 || exitColumns < 2 ||
                (long)entryColumns + exitColumns >= Columns || clearanceColumns < 0 || clearanceColumns >= Columns)
                throw new InvalidOperationException("Invalid grid version, protected columns or clearance.");
            if (floor == null || floor.IsSpecial || floor.TraversalKind != FloorTraversalKind.Walkable || floor.SurfaceElevation != 0f)
                throw new InvalidOperationException("The grid requires a walkable default floor at height zero.");
            if (!floor.IsValid(out string floorError)) throw new InvalidOperationException(floorError);
            if (wall == null || wall.Kind != BoundaryKind.Structural || !wall.BlocksActors || !wall.BlocksProjectiles)
                throw new InvalidOperationException("The grid requires a structural wall with cover.");
            if (!wall.IsValid(out string wallError)) throw new InvalidOperationException(wallError);
            if (quarterTurnAllowed == null) throw new InvalidOperationException("Missing rotation list.");
            foreach (var item in quarterTurnAllowed)
            {
                if (item == null || item.Sentry != null || item.Retracts)
                    throw new InvalidOperationException("Only non-directional props may turn. Check the rotation list.");
            }
        }
    }
}

using System;
using UnityEngine;

namespace SphereCorridor.Corridor.Grid
{
    /// <summary>Signed local geometry shared by live gates and offline tests.</summary>
    public static class OpeningGeometry
    {
        public static bool Inbound(float forward, int side) => forward * side < -0.00001f;

        public static bool CrossesEdge(float beforeX, float beforeOut, float afterX, float afterOut, float halfWidth)
        {
            if (beforeOut > 0f || afterOut <= 0f || halfWidth <= 0f) return false;
            float t = -beforeOut / (afterOut - beforeOut);
            return Math.Abs(beforeX + (afterX - beforeX) * t) < halfWidth;
        }
    }

    /// <summary>Describes how a floor cell participates in traversal and validation.</summary>
    public enum FloorTraversalKind
    {
        Walkable = 0,
        Gap = 1,
        Hazard = 2,
        Special = 3
    }

    /// <summary>Describes the gameplay role of a generated corridor boundary tile.</summary>
    public enum BoundaryKind
    {
        Structural = 0,
        Protective = 1,
        Breach = 2,
        Door = 3,
        Window = 4,
        Destructible = 5,
        ClosingWall = 6,
        Reflector = 7
    }

    /// <summary>
    /// Selects a zero-asset placeholder shape. A prefab override can replace it later
    /// without changing the blueprint or assembler contract.
    /// </summary>
    public enum GridPrimitiveShape
    {
        Cube = 0,
        Sphere = 1,
        Capsule = 2,
        Cylinder = 3
    }

    /// <summary>One authored floor cell in the flattened longitudinal/lateral matrix.</summary>
    [Serializable]
    public struct FloorGridCell
    {
        [SerializeField] private FloorTileDefinition definition;
        [SerializeField, Range(0, 3)] private int quarterTurns;

        public Generation.ElementStats Stats { get; }

        public FloorGridCell(FloorTileDefinition tileDefinition, int rotationQuarterTurns = 0, Generation.ElementStats stats = null)
        {
            Stats = stats;
            definition = tileDefinition;
            quarterTurns = Mathf.Abs(rotationQuarterTurns) % 4;
        }

        public FloorTileDefinition Definition => definition;
        public int QuarterTurns => quarterTurns;
    }

    /// <summary>One optional object anchor in the content matrix.</summary>
    [Serializable]
    public struct ContentGridCell
    {
        [SerializeField] private SegmentPlaceableDefinition definition;
        [SerializeField, Range(0, 3)] private int quarterTurns;

        public Generation.ElementStats Stats { get; }
        public Combat.WeaponDefinition Weapon { get; }
        public Progression.BonusRule Reward { get; }
        public string RewardId { get; }

        public ContentGridCell(SegmentPlaceableDefinition placeableDefinition, int rotationQuarterTurns = 0,
            Combat.WeaponDefinition weapon = null, Progression.BonusRule reward = null, string rewardId = null, Generation.ElementStats stats = null)
        {
            Stats = stats;
            definition = placeableDefinition;
            Weapon = weapon;
            Reward = reward;
            RewardId = rewardId;
            quarterTurns = Mathf.Abs(rotationQuarterTurns) % 4;
        }

        public SegmentPlaceableDefinition Definition => definition;

        /// <summary>World X and Z in grid cells. For even spans the extra cell is on the positive side.</summary>
        public RectInt Footprint(int x, int lane)
        {
            if (definition == null)
            {
                return new RectInt(x, lane, 0, 0);
            }

            int length = definition.FootprintLengthCells;
            int width = definition.FootprintWidthCells;
            if ((quarterTurns & 1) != 0)
            {
                (length, width) = (width, length);
            }

            return new RectInt(x - (length - 1) / 2, lane - (width - 1) / 2, length, width);
        }

        public int QuarterTurns => quarterTurns;
    }

    /// <summary>One entry in a near-wall or far-wall longitudinal strip.</summary>
    [Serializable]
    public struct BoundaryGridCell
    {
        [SerializeField] private BoundaryTileDefinition definition;

        public Generation.ElementStats Stats { get; }

        public float FlybySpeed { get; }
        public Generation.StationKind Station { get; }
        public Generation.HazardRule Exterior { get; }
        public BoundaryGridCell(BoundaryTileDefinition tileDefinition, Generation.ElementStats stats = null,
            Generation.HazardRule exterior = null, Generation.StationKind station = Generation.StationKind.None, float flybySpeed = 0f)
        {
            FlybySpeed = flybySpeed;
            Station = station;
            Exterior = exterior;
            Stats = stats;
            definition = tileDefinition;
        }

        public BoundaryTileDefinition Definition => definition;
    }
}

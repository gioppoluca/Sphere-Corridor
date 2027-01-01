using System;
using SphereCorridor.Corridor.Generation;
using UnityEngine;

namespace SphereCorridor.Corridor
{
    /// <summary>
    /// Immutable result of planning one run. It contains lightweight definition
    /// references rather than instantiated GameObjects, so a long plan is cheap to
    /// cache while the streamer keeps only nearby geometry alive.
    /// </summary>
    public sealed class CorridorRunPlan
    {
        private readonly CorridorSegmentDefinition[] segments;

        public GeneratedRoute Route { get; }

        internal CorridorRunPlan(GeneratedRoute route, CorridorSegmentDefinition start, CorridorSegmentDefinition finish)
        {
            Route = route;
            var plan = route.Level.Plan;
            Seed = plan.Seed;
            GeneratorVersion = (int)LevelBudgetPlan.GeneratorVersion;
            ContentVersion = route.Level.ContentVersion;
            DifficultyTier = plan.Tier;
            TravelDistance = route.TravelDistance;
            segments = new CorridorSegmentDefinition[route.Count];
            segments[0] = start;
            segments[route.Count - 1] = finish;
        }

        public string SegmentId(int index) => Route == null ? segments[index].SegmentId : Route.Id(index);

        internal bool IsGeneratedSlot(int index) => Route != null && index > 0 && index < SegmentCount - 1;

        // Only live interiors have temporary Unity objects. Never modify a shared catalog definition.
        internal CorridorSegmentDefinition CreateForStreaming(int index)
        {
            if (!IsGeneratedSlot(index)) return GetSegment(index);
            var grid = Route.CreateBlueprint(index);
            var definition = ScriptableObject.CreateInstance<CorridorSegmentDefinition>();
            definition.Configure(grid.StableId, grid.LengthMeters, segments[0].Prefab);
            definition.ConfigureBlueprint(grid, segments[0].Prefab);
            return definition;
        }

        public int Seed { get; }
        public int GeneratorVersion { get; }
        public int ContentVersion { get; }
        public int DifficultyTier { get; }
        public int SegmentCount => segments.Length;
        public bool HasEndpoints => SegmentCount >= 3 && segments[0].Role == CorridorSegmentRole.Start &&
            segments[SegmentCount - 1].Role == CorridorSegmentRole.Exit;

        // Both marked lines lie at the midpoint of their respective segments.
        public float TravelDistance { get; }

        public float FirstEdge(float spawnX)
        {
            return spawnX - (HasEndpoints ? segments[0].Length * 0.5f :
                segments[0].Length + segments[1].Length * 0.5f);
        }

        public bool CrossedFinish(float distance, float height, float lateral)
        {
            if (!HasEndpoints || distance < TravelDistance)
            {
                return false;
            }
            var entry = segments[SegmentCount - 1].EntryProfile;
            return height >= entry.FloorElevation && Math.Abs(lateral) <= entry.Width * 0.5f;
        }

        public float Progress(float distance)
        {
            return !HasEndpoints || TravelDistance <= 0f ? 0f : Math.Max(0f, Math.Min(1f, distance / TravelDistance));
        }

        /// <summary>
        /// Captures a completed selection as an immutable array owned by the plan.
        /// The planner passes a fresh array, preventing later catalog changes from
        /// altering a run already in progress.
        /// </summary>
        public CorridorRunPlan(
            int seed,
            int generatorVersion,
            int contentVersion,
            int difficultyTier,
            CorridorSegmentDefinition[] selectedSegments)
        {
            Seed = seed;
            GeneratorVersion = generatorVersion;
            ContentVersion = contentVersion;
            DifficultyTier = difficultyTier;
            segments = selectedSegments ?? throw new ArgumentNullException(nameof(selectedSegments));
            if (HasEndpoints)
            {
                for (int i = 0; i < SegmentCount; i++)
                {
                    TravelDistance += segments[i].Length * (i == 0 || i == SegmentCount - 1 ? 0.5f : 1f);
                }
            }
        }

        /// <summary>
        /// Returns the definition selected for one sequence position. Streaming code
        /// uses the index instead of making another random choice during gameplay.
        /// </summary>
        public CorridorSegmentDefinition GetSegment(int index)
        {
            if (IsGeneratedSlot(index))
                throw new InvalidOperationException("Generated interiors are owned by their live instances.");
            return segments[index];
        }
    }
}

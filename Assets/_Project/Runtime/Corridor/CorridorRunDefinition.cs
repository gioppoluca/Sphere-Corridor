using System;
using SphereCorridor.Corridor.Generation;
using UnityEngine;

namespace SphereCorridor.Corridor
{
    /// <summary>
    /// Stores the small, reproducible identity needed to build one finite corridor
    /// plan. Keeping these values in a ScriptableObject makes the development run
    /// editable in the Inspector without hard-coding tuning in the planner.
    /// </summary>
    [CreateAssetMenu(fileName = "CorridorRun", menuName = "Sphere Corridor/Corridor Run Definition")]
    public sealed class CorridorRunDefinition : ScriptableObject
    {
        [Header("Generated course")]
        [SerializeField] private bool useGeneratedCourse;
        [SerializeField, Min(1)] private int levelNumber = 1;
        [SerializeField] private LevelGenerationProfile levelProfile;
        [SerializeField] private SegmentLayoutProfile layout;
        [SerializeField] private TraversalProfile traversal;
        [Tooltip("Select a junction profile for branched levels. Leave empty for a linear course.")]
        [SerializeField] private JunctionProfile junctions;
        [SerializeField] private CampaignProfile campaign;
        public CampaignProfile Campaign => campaign;
        internal JunctionProfile Junctions => junctions;

        internal void ValidateConnector(JunctionTemplate template, int count)
        {
            if (template.decisionMetres <= (count > 2 ? 8f : splitGuideLength) ||
                template.decisionMetres > SplitJourney.Length - 16f || template.clearExitMetres > 17 ||
                splitGuideLength < 4f || splitGuideLength > 8f || splitLateralThreshold < 0f || splitLateralThreshold > 1f ||
                doorThreshold < 2f || doorThreshold > 4f || bridgeProjection == null || splitDeck == null ||
                splitFrame == null || splitGuide == null || splitWarning == null)
                throw new InvalidOperationException($"Raccordo incompatibile · {template.id}");
        }

        internal void WriteCampaignSettings(System.IO.BinaryWriter w)
        {
            w.Write(splitGuideLength); w.Write(splitLateralThreshold); w.Write(doorThreshold);
            w.Write(startingLives); w.Write(respawnProtectionSeconds); w.Write(jumpApproachDistance);
        }
        [SerializeField, UnityEngine.Range(4f, 8f)] private float splitGuideLength = 6f;
        [SerializeField, UnityEngine.Range(0f, 1f)] private float splitLateralThreshold = .25f;

        internal SplitJourney BeginSplit(GeneratedRoute route, float origin) =>
            new SplitJourney(route, origin, traversal.Extent, splitGuideLength, splitLateralThreshold, doorThreshold);

        [Tooltip("Distance from the centre toward the marked wall required to choose the door.")]
        [SerializeField, UnityEngine.Range(2f, 4f)] private float doorThreshold = 3f;

        [SerializeField] private Material splitDeck;
        [SerializeField] private Material splitFrame;
        [SerializeField] private Material splitGuide;
        [SerializeField] private Material splitWarning;
        [SerializeField] private Material bridgeProjection;
        internal Material[] SplitMaterials() => new[] { splitDeck, splitFrame, splitGuide, splitWarning, bridgeProjection };

        [Tooltip("Optional v1 course or verified v2 graph for the first launch.")]
        [SerializeField] private TextAsset recording;
        [SerializeField] private ArenaSettings arena = new ArenaSettings();
        public ArenaSettings Arena => arena;
        public bool UseGeneratedCourse => useGeneratedCourse;
        public int LevelNumber => levelNumber;
        public LevelGenerationProfile LevelProfile => levelProfile;
        public SegmentLayoutProfile Layout => layout;
        public TraversalProfile Traversal => traversal;

        public GeneratedRoute OpeningCourse()
        {
            if (!IsValid(out string issue) || !useGeneratedCourse)
                throw new InvalidOperationException(string.IsNullOrEmpty(issue) ? "Generated course disabled." : issue);
            if (recording == null) return GeneratePlayable(levelNumber, difficultyTier, seed);
            if (GraphRecording.Version(recording.text) >= 2)
            {
                var graph = GraphRecording.Load(recording.text, levelProfile, layout, traversal, junctions);
                return Playable(graph);
            }
            return new GeneratedRoute(GeneratedLevel.Load(recording.text, levelProfile, layout, traversal), layout);
        }

        public GeneratedRoute GeneratePlayable(int level, int tier, int runSeed)
        {
            if (junctions == null) return Generate(level, tier, runSeed);
            if (!useGeneratedCourse) throw new InvalidOperationException("Generated course disabled.");
            return Playable(GeneratedGraph.Generate(levelProfile, layout, traversal, junctions, level, tier, runSeed));
        }

        internal GeneratedRoute Playable(GeneratedGraph graph)
        {
            if (!graph.HasFork && graph.Main.Bend != null &&
                (splitDeck == null || splitFrame == null || splitGuide == null || splitWarning == null))
                throw new InvalidOperationException("Missing bend materials on the run definition.");
            if (!graph.HasFork) return new GeneratedRoute(graph.Main, layout);
            if (doorThreshold < 2f || doorThreshold > 4f || splitGuideLength < 4f || splitGuideLength > 8f || splitLateralThreshold < 0f || splitLateralThreshold > 1f ||
                graph.DecisionMetres <= splitGuideLength || graph.DecisionMetres > SplitJourney.Length - 16f)
                throw new InvalidOperationException("Check the split guide, decision point and steering threshold.");
            foreach (var region in graph.Regions)
                if (region.DecisionMetres <= (region.Branches.Count > 2 ? 8f : splitGuideLength) ||
                    region.DecisionMetres > SplitJourney.Length - 16f)
                    throw new InvalidOperationException($"Insufficient approach at {region.Fork.Id}.");
            if (bridgeProjection == null || splitDeck == null || splitFrame == null || splitGuide == null || splitWarning == null)
                throw new InvalidOperationException("Missing split materials on the run definition.");
            return new GeneratedRoute(graph, layout, 0);
        }

        // Linear reference for the v1 preview and compatibility tests.
        public GeneratedRoute Generate(int level, int tier, int runSeed)
        {
            if (!useGeneratedCourse || levelProfile == null || layout == null || traversal == null)
                throw new InvalidOperationException("Check the generated course profiles in StandardRun.");
            return new GeneratedRoute(GeneratedLevel.Generate(levelProfile, layout, traversal, level, tier, runSeed), layout);
        }

        [Header("Reproducibility")]
#if UNITY_EDITOR
        [SaintsField.ValidateInput(nameof(ValidationMessage), order = -1)]
#endif
        [SerializeField] private int seed = 2201;
        [SerializeField, Range(0, 3)] private int difficultyTier;
        [Header("Authored catalog only")]
        [SerializeField, Min(1)] private int generatorVersion = 1;
        [SerializeField, Min(1)] private int contentVersion = 1;

        [SerializeField, Min(3), Tooltip("Total including the start and exit segments.")] private int segmentCount = 12;

        internal const int DefaultLives = 3;
        internal const float DefaultProtection = 2f;
        internal const float DefaultApproach = 4f;

        [Header("Player recovery")]
        [SerializeField, Min(1)] private int startingLives = DefaultLives;
        [SerializeField, Min(0f)] private float respawnProtectionSeconds = DefaultProtection;
        [SerializeField, Min(0f)] private float jumpApproachDistance = DefaultApproach;

        public int StartingLives => Math.Max(1, startingLives);
        public float RespawnProtectionSeconds => Math.Max(0f, respawnProtectionSeconds);
        public float JumpApproachDistance => Math.Max(0f, jumpApproachDistance);

        [Header("Development playback")]
        [SerializeField, Tooltip("Only for a traversal-only test catalog. Leave off for a playable level.")]
        private bool repeatForDevelopment;

        [Header("Available content")]
        [SerializeField] private string[] unlockedContentIds = Array.Empty<string>();

        public int Seed => seed;
        public int GeneratorVersion => generatorVersion;
        public int ContentVersion => contentVersion;
        public int SegmentCount => segmentCount;
        public int DifficultyTier => difficultyTier;
        public bool RepeatForDevelopment => repeatForDevelopment;
        public string[] UnlockedContentIds => unlockedContentIds;

        /// <summary>
        /// Assigns the M2.2 laboratory identity in one operation so the automatic
        /// setup cannot save a partially configured run asset.
        /// </summary>
        public void Configure(
            int runSeed,
            int runGeneratorVersion,
            int runContentVersion,
            int plannedSegmentCount,
            int tier,
            bool repeatPlannedSequence = true,
            string[] unlockedIds = null)
        {
            seed = runSeed;
            generatorVersion = Mathf.Max(1, runGeneratorVersion);
            contentVersion = Mathf.Max(1, runContentVersion);
            segmentCount = Mathf.Max(3, plannedSegmentCount);
            difficultyTier = Mathf.Max(0, tier);
            repeatForDevelopment = repeatPlannedSequence;
            unlockedContentIds = unlockedIds ?? Array.Empty<string>();
        }

        /// <summary>
        /// Reports authoring errors before the planner allocates or selects anything.
        /// The three-segment minimum matches the streamer's previous/current/ahead
        /// visibility window.
        /// </summary>
        public bool IsValid(out string reason)
        {
            if (useGeneratedCourse)
            {
                bool valid = levelNumber > 0 && difficultyTier >= 0 && difficultyTier <= 3 &&
                    levelProfile != null && layout != null && traversal != null;
                reason = valid ? string.Empty : "Check the generated course level, tier and profiles.";
                return valid;
            }
            if (generatorVersion < 1 || contentVersion < 1)
            {
                reason = "Generator and content versions must be positive.";
                return false;
            }

            if (segmentCount < 3 || difficultyTier < 0)
            {
                reason = "A run needs at least three segments and a non-negative difficulty tier.";
                return false;
            }

            reason = string.Empty;
            return true;
        }

        /// <summary>
        /// Enforces the simple Inspector ranges immediately. Cross-asset rules remain
        /// in the planner because they require the complete segment catalog.
        /// </summary>
        private void OnValidate()
        {
            generatorVersion = Mathf.Max(1, generatorVersion);
            contentVersion = Mathf.Max(1, contentVersion);
            segmentCount = Mathf.Max(3, segmentCount);
            difficultyTier = Mathf.Max(0, difficultyTier);
            unlockedContentIds ??= Array.Empty<string>();
        }

#if UNITY_EDITOR
        private string ValidationMessage => IsValid(out string reason) ? string.Empty : reason;
#endif
    }
}

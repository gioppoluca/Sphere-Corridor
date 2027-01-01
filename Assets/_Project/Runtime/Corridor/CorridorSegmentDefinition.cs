using System;
using SphereCorridor.Corridor.Grid;
using UnityEngine;

namespace SphereCorridor.Corridor
{
    /// <summary>
    /// Describes one end of a corridor segment. Matching profiles prevent visible
    /// gaps and illegal transitions before runtime geometry is instantiated.
    /// </summary>
    [Serializable]
    public sealed class CorridorConnectorProfile
    {
        [SerializeField] private string profileId = "standard";
        [SerializeField, Min(0.1f)] private float width = 12f;
        [SerializeField] private float floorElevation;
        [SerializeField] private string[] permittedTransitionClasses = { "standard" };

        public string ProfileId => profileId;
        public float Width => width;
        public float FloorElevation => floorElevation;
        public string[] PermittedTransitionClasses => permittedTransitionClasses;

    }

    /// <summary>
    /// Keeps pressure dimensions independent so a generator does not collapse very
    /// different experiences into one misleading difficulty number.
    /// </summary>
    [Serializable]
    public struct SegmentChallengeVector
    {
        [SerializeField, Min(0f)] private float movement;
        [SerializeField, Min(0f)] private float combat;
        [SerializeField, Min(0f)] private float speed;
        [SerializeField, Min(0f)] private float environment;
        [SerializeField, Min(0f)] private float resource;

        public float Movement => movement;
        public float Combat => combat;
        public float Speed => speed;
        public float Environment => environment;
        public float Resource => resource;

        /// <summary>
        /// Creates the five independent pressure values used when a later generator
        /// compares a segment with a level beat. Keeping the values separate avoids
        /// treating, for example, a difficult jump and a difficult firefight as the
        /// same kind of challenge.
        /// </summary>
        public SegmentChallengeVector(
            float movementPressure,
            float combatPressure,
            float speedPressure,
            float environmentPressure,
            float resourcePressure)
        {
            movement = Mathf.Max(0f, movementPressure);
            combat = Mathf.Max(0f, combatPressure);
            speed = Mathf.Max(0f, speedPressure);
            environment = Mathf.Max(0f, environmentPressure);
            resource = Mathf.Max(0f, resourcePressure);
        }
    }

    /// <summary>
    /// Defines a typed local spawn point without coupling the generator to a prefab
    /// hierarchy name. Clearance and safety values are authoring-validation data.
    /// </summary>
    [Serializable]
    public struct CorridorSocketDescriptor
    {
        [SerializeField] private string socketId;
        [SerializeField] private string socketType;
        [SerializeField] private Vector3 localPosition;
        [SerializeField] private Vector3 localEulerAngles;
        [SerializeField, Min(0f)] private float clearanceRadius;
        [SerializeField, Min(0f)] private float connectorSafetyDistance;

        public string SocketId => socketId;
        public string SocketType => socketType;
        public Vector3 LocalPosition => localPosition;
        public Quaternion LocalRotation => Quaternion.Euler(localEulerAngles);
        public float ClearanceRadius => clearanceRadius;
        public float ConnectorSafetyDistance => connectorSafetyDistance;
    }

    public enum CorridorSegmentRole { Traversal, Start, Exit }

    /// <summary>
    /// Immutable authored metadata for one segment type. Runtime instances refer to
    /// this asset but never write run state back into it.
    /// </summary>
    [CreateAssetMenu(fileName = "CorridorSegment", menuName = "Sphere Corridor/Corridor Segment Definition")]
    public sealed class CorridorSegmentDefinition : ScriptableObject
    {
        [Header("Identity and geometry")]
#if UNITY_EDITOR
        [SaintsField.ValidateInput(nameof(ValidationMessage), order = -1)]
#endif
        [SerializeField] private string segmentId = string.Empty;
        [SerializeField] private CorridorSegmentRole role;
        [SerializeField] private GameObject endBulkhead;

        public CorridorSegmentRole Role => role;
        public GameObject EndBulkhead => endBulkhead;
        [SerializeField, Min(1f)] private float length = 40f;
        [SerializeField] private GameObject prefab;
        [SerializeField] private SegmentBlueprintDefinition blueprint;

        [Header("Connection")]
        [SerializeField] private CorridorConnectorProfile entryProfile = new CorridorConnectorProfile();
        [SerializeField] private CorridorConnectorProfile exitProfile = new CorridorConnectorProfile();

        [Header("Generation vocabulary")]
        [SerializeField] private SegmentChallengeVector challenge;
        [SerializeField] private string[] tags = { "movement", "combat" };
        [SerializeField] private CorridorSocketDescriptor[] sockets = Array.Empty<CorridorSocketDescriptor>();

        [Header("Eligibility")]
        [SerializeField, Min(0)] private int minimumTier;
        [SerializeField, Min(0)] private int maximumTier = 3;
        [SerializeField, Min(0.01f)] private float selectionWeight = 1f;
        [SerializeField] private string[] requiredUnlocks = Array.Empty<string>();

        [Header("Usage rules")]
        [SerializeField, Min(0)] private int minimumAppearances;
        [SerializeField, Min(0), Tooltip("Zero means no authored maximum.")]
        private int maximumAppearances;
        [SerializeField, Min(0)] private int cooldownSegments;

        [Header("Segment compatibility")]
        [SerializeField] private string[] allowedFollowingSegmentIds = Array.Empty<string>();
        [SerializeField] private string[] prohibitedFollowingSegmentIds = Array.Empty<string>();
        [SerializeField] private string[] adjacencyExclusions = Array.Empty<string>();

        public string SegmentId => segmentId;
        public float Length => length;
        public GameObject Prefab => prefab;
        public SegmentBlueprintDefinition Blueprint => blueprint;
        public CorridorConnectorProfile EntryProfile => entryProfile;
        public CorridorConnectorProfile ExitProfile => exitProfile;
        public SegmentChallengeVector Challenge => challenge;
        public string[] Tags => tags;
        public CorridorSocketDescriptor[] Sockets => sockets;
        public int MinimumTier => minimumTier;
        public int MaximumTier => maximumTier;
        public float SelectionWeight => selectionWeight;
        public string[] RequiredUnlocks => requiredUnlocks;
        public int MinimumAppearances => minimumAppearances;
        public int MaximumAppearances => maximumAppearances;
        public int CooldownSegments => cooldownSegments;
        public string[] AllowedFollowingSegmentIds => allowedFollowingSegmentIds;
        public string[] ProhibitedFollowingSegmentIds => prohibitedFollowingSegmentIds;
        public string[] AdjacencyExclusions => adjacencyExclusions;

        /// <summary>
        /// Assigns the identity, physical length, and visual prefab used by the
        /// corridor planner. Connector and selection settings remain authored data.
        /// </summary>
        public void Configure(string id, float segmentLength, GameObject segmentPrefab)
        {
            segmentId = id;
            length = segmentLength;
            prefab = segmentPrefab;
        }

        /// <summary>
        /// Connects this planner-facing definition to the recipe that builds its
        /// floor, walls, and content. Length comes from the grid so the streamer and
        /// assembler cannot disagree about where the next segment must begin.
        /// </summary>
        public void ConfigureBlueprint(SegmentBlueprintDefinition segmentBlueprint, GameObject segmentPrefab)
        {
            blueprint = segmentBlueprint;
            prefab = segmentPrefab;
            if (blueprint != null)
            {
                length = blueprint.LengthMeters;
            }
        }

        /// <summary>
        /// Assigns the current catalog rules used by the finite planner. The setup
        /// script writes the complete group together so an asset cannot accidentally
        /// retain a weight from one segment role and adjacency rules from another.
        /// Empty following/prohibited arrays mean "no restriction".
        /// </summary>
        public void ConfigureGenerationRules(
            SegmentChallengeVector challengeVector,
            string[] segmentTags,
            int firstEligibleTier,
            int lastEligibleTier,
            float authoredWeight,
            int requiredAppearances,
            int appearanceLimit,
            int repeatCooldown,
            string[] allowedNextIds = null,
            string[] prohibitedNextIds = null,
            string[] excludedNeighbourIds = null,
            string[] unlockIds = null)
        {
            challenge = challengeVector;
            tags = segmentTags ?? Array.Empty<string>();
            minimumTier = Mathf.Max(0, firstEligibleTier);
            maximumTier = Mathf.Max(minimumTier, lastEligibleTier);
            selectionWeight = Mathf.Max(0.01f, authoredWeight);
            minimumAppearances = Mathf.Max(0, requiredAppearances);
            maximumAppearances = Mathf.Max(0, appearanceLimit);
            cooldownSegments = Mathf.Max(0, repeatCooldown);
            allowedFollowingSegmentIds = allowedNextIds ?? Array.Empty<string>();
            prohibitedFollowingSegmentIds = prohibitedNextIds ?? Array.Empty<string>();
            adjacencyExclusions = excludedNeighbourIds ?? Array.Empty<string>();
            requiredUnlocks = unlockIds ?? Array.Empty<string>();
        }

        /// <summary>
        /// Rejects incomplete authoring before the planner or streamer uses this
        /// asset. Failing here produces one useful setup error instead of a later
        /// null reference while the game is running.
        /// </summary>
        public bool IsValid(out string reason)
        {
            if (string.IsNullOrWhiteSpace(segmentId))
            {
                reason = "Segment ID is empty.";
                return false;
            }

            if (length <= 0f || prefab == null)
            {
                reason = "Segment length must be positive and a prefab must be assigned.";
                return false;
            }

            if (entryProfile == null || exitProfile == null ||
                string.IsNullOrWhiteSpace(entryProfile.ProfileId) ||
                string.IsNullOrWhiteSpace(exitProfile.ProfileId))
            {
                reason = "Entry and exit connector profiles require stable IDs.";
                return false;
            }

            if (minimumTier > maximumTier || selectionWeight <= 0f)
            {
                reason = "Tier bounds or selection weight are invalid.";
                return false;
            }

            if (maximumAppearances > 0 && minimumAppearances > maximumAppearances)
            {
                reason = "Minimum appearances cannot exceed the non-zero maximum.";
                return false;
            }


            if (blueprint != null && !blueprint.IsValid(out reason))
            {
                reason = $"Grid blueprint is invalid: {reason}";
                return false;
            }

            reason = string.Empty;
            return true;
        }

        /// <summary>
        /// Keeps dependent Inspector values legal as they are edited. This is a
        /// current-data constraint, not a conversion of old project structures.
        /// </summary>
        private void OnValidate()
        {
            maximumTier = Mathf.Max(maximumTier, minimumTier);
            selectionWeight = Mathf.Max(0.01f, selectionWeight);
            minimumAppearances = Mathf.Max(0, minimumAppearances);
            maximumAppearances = Mathf.Max(0, maximumAppearances);
            cooldownSegments = Mathf.Max(0, cooldownSegments);
            tags ??= Array.Empty<string>();
            requiredUnlocks ??= Array.Empty<string>();
            allowedFollowingSegmentIds ??= Array.Empty<string>();
            prohibitedFollowingSegmentIds ??= Array.Empty<string>();
            adjacencyExclusions ??= Array.Empty<string>();
        }

#if UNITY_EDITOR
        private string ValidationMessage => IsValid(out string reason) ? string.Empty : reason;
#endif
    }
}

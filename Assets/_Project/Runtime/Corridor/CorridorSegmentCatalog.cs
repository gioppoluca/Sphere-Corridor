using System;
using System.Collections.Generic;
using UnityEngine;

namespace SphereCorridor.Corridor
{
    /// <summary>
    /// Owns the segment types available to one content version. The scene references
    /// this single asset instead of maintaining its own anonymous array, making the
    /// catalog easy to inspect, test, and replace without editing gameplay objects.
    /// </summary>
    [CreateAssetMenu(fileName = "CorridorSegmentCatalog", menuName = "Sphere Corridor/Segment Catalog")]
    public sealed class CorridorSegmentCatalog : ScriptableObject
    {
        [SerializeField] private CorridorSegmentDefinition[] definitions =
            Array.Empty<CorridorSegmentDefinition>();

        public int Count => definitions == null ? 0 : definitions.Length;

        /// <summary>
        /// Replaces the catalog and clones the supplied array. Cloning prevents setup
        /// code from changing the serialized catalog later through a shared array.
        /// </summary>
        public void Configure(CorridorSegmentDefinition[] segmentDefinitions)
        {
            definitions = segmentDefinitions == null
                ? Array.Empty<CorridorSegmentDefinition>()
                : (CorridorSegmentDefinition[])segmentDefinitions.Clone();
        }

        /// <summary>
        /// Gives the planner a private working array. Definitions themselves remain
        /// shared immutable assets, while callers cannot reorder the catalog asset.
        /// </summary>
        public CorridorSegmentDefinition[] CreatePlanningSnapshot()
        {
            return definitions == null
                ? Array.Empty<CorridorSegmentDefinition>()
                : (CorridorSegmentDefinition[])definitions.Clone();
        }

        /// <summary>
        /// Rejects missing entries and duplicate stable IDs before a level starts.
        /// Stable IDs are the vocabulary used by compatibility rules and debug logs,
        /// so duplicates would make a generated sequence ambiguous.
        /// </summary>
        public bool IsValid(out string reason)
        {
            if (definitions == null || definitions.Length == 0)
            {
                reason = "The segment catalog is empty.";
                return false;
            }

            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < definitions.Length; index++)
            {
                CorridorSegmentDefinition definition = definitions[index];
                if (definition == null)
                {
                    reason = $"Catalog entry {index} is missing.";
                    return false;
                }

                if (!definition.IsValid(out reason))
                {
                    reason = $"Segment '{definition.name}' is invalid: {reason}";
                    return false;
                }

                if (!ids.Add(definition.SegmentId))
                {
                    reason = $"Segment ID '{definition.SegmentId}' appears more than once.";
                    return false;
                }
            }

            // All references in this versioned catalog must resolve before selection.
            foreach (CorridorSegmentDefinition segment in definitions)
            {
                if (!CheckLinks(segment, segment.AllowedFollowingSegmentIds, ids, out reason) ||
                    !CheckLinks(segment, segment.ProhibitedFollowingSegmentIds, ids, out reason) ||
                    !CheckLinks(segment, segment.AdjacencyExclusions, ids, out reason))
                {
                    return false;
                }
            }

            reason = string.Empty;
            return true;
        }

        private static bool CheckLinks(CorridorSegmentDefinition source, string[] links,
            HashSet<string> ids, out string reason)
        {
            foreach (string id in links)
            {
                if (!ids.Contains(id))
                {
                    reason = $"Segment '{source.SegmentId}' refers to unknown segment '{id}'.";
                    return false;
                }
            }

            reason = string.Empty;
            return true;
        }
    }
}

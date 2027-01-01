using System;
using System.Collections.Generic;

namespace SphereCorridor.Corridor
{
    /// <summary>
    /// Plans a complete run before spawning. A finite catalog reserves the two endpoints
    /// and uses weighted legal choices for traversal. Invalid layouts never reach the scene.
    /// </summary>
    public static class CorridorRunPlanner
    {
        /// <summary>
        /// Validates the run and catalog, then selects exactly the requested number of
        /// definitions. Every choice respects tier, connector, adjacency, cooldown,
        /// minimum/maximum appearance, and authored weight metadata.
        /// </summary>
        public static bool TryCreatePlan(
            CorridorRunDefinition run,
            CorridorSegmentDefinition[] catalog,
            out CorridorRunPlan plan,
            out string reason)
        {
            plan = null;
            if (run == null)
            {
                reason = "Run definition is missing.";
                return false;
            }

            // Keep this separate from the null check: with a short-circuit OR, C#
            // cannot prove that the out parameter was assigned by IsValid.
            if (!run.IsValid(out reason))
            {
                return false;
            }

            if (!ValidateCatalog(run, catalog, out reason))
            {
                return false;
            }

            // A legal prefix can exhaust the last slot. Continue the same deterministic stream
            // for a bounded number of new candidates without changing the level identity.
            const int maximumAttempts = 8;
            var random = new StableRandom(DeriveRandomSeed(run));
            int attempts = run.RepeatForDevelopment ? 1 : maximumAttempts;
            for (int attempt = 0; attempt < attempts; attempt++)
            {
                if (TrySelect(run, catalog, ref random, out plan, out reason))
                {
                    return true;
                }
            }

            reason = $"No complete plan after {attempts} attempts. {reason}";
            return false;
        }

        private static bool TrySelect(CorridorRunDefinition run, CorridorSegmentDefinition[] catalog,
            ref StableRandom random, out CorridorRunPlan plan, out string reason)
        {
            plan = null;
            CorridorSegmentDefinition[] selected = new CorridorSegmentDefinition[run.SegmentCount];
            int[] appearanceCounts = new int[catalog.Length];
            // Zero means "not seen"; an occurrence stores sequence index + 1. This
            // avoids a sentinel subtraction overflow when checking cooldown distance.
            int[] lastAppearance = new int[catalog.Length];

            for (int sequenceIndex = 0; sequenceIndex < selected.Length; sequenceIndex++)
            {
                List<int> candidates = CollectCandidates(
                    run,
                    catalog,
                    selected,
                    appearanceCounts,
                    lastAppearance,
                    sequenceIndex);

                if (candidates.Count == 0)
                {
                    reason = $"No legal segment exists at plan position {sequenceIndex}.";
                    return false;
                }

                int selectedCatalogIndex = SelectWeighted(catalog, candidates, ref random);
                selected[sequenceIndex] = catalog[selectedCatalogIndex];
                appearanceCounts[selectedCatalogIndex]++;
                lastAppearance[selectedCatalogIndex] = sequenceIndex + 1;
            }

            if (!MinimumAppearancesSatisfied(catalog, appearanceCounts, out reason))
            {
                return false;
            }

            plan = new CorridorRunPlan(
                run.Seed,
                run.GeneratorVersion,
                run.ContentVersion,
                run.DifficultyTier,
                selected);
            reason = string.Empty;
            return true;
        }

        /// <summary>
        /// Rejects incomplete or ambiguous catalogs once, before selection. Stable IDs
        /// must be unique because logs and future save data identify types by that key.
        /// </summary>
        private static bool ValidateCatalog(
            CorridorRunDefinition run,
            CorridorSegmentDefinition[] catalog,
            out string reason)
        {
            if (catalog == null || catalog.Length == 0)
            {
                reason = "At least one segment definition is required.";
                return false;
            }

            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            int totalMinimumAppearances = 0;
            int starts = 0;
            int exits = 0;
            for (int index = 0; index < catalog.Length; index++)
            {
                CorridorSegmentDefinition definition = catalog[index];
                if (definition == null)
                {
                    reason = $"Segment catalog entry {index} is missing.";
                    return false;
                }

                // A separate branch guarantees that IsValid assigns reason before
                // its diagnostic text is included in the catalog-level message.
                if (!definition.IsValid(out reason))
                {
                    reason = $"Segment '{definition.name}' is invalid: {reason}";
                    return false;
                }

                if (!ids.Add(definition.SegmentId))
                {
                    reason = $"Segment ID '{definition.SegmentId}' occurs more than once.";
                    return false;
                }

                if (definition.MaximumAppearances > 0 &&
                    definition.MinimumAppearances > definition.MaximumAppearances)
                {
                    reason = $"Segment '{definition.SegmentId}' has a minimum above its maximum appearances.";
                    return false;
                }

                if (definition.Role != CorridorSegmentRole.Traversal)
                {
                    if (definition.MinimumAppearances != 1 || definition.MaximumAppearances != 1)
                    {
                        reason = "Each fixed endpoint must occur exactly once.";
                        return false;
                    }
                    if (definition.Role == CorridorSegmentRole.Start)
                    {
                        starts++;
                    }
                    else if (definition.Role == CorridorSegmentRole.Exit)
                    {
                        exits++;
                    }
                }
                totalMinimumAppearances += definition.MinimumAppearances;
            }

            int required = run.RepeatForDevelopment ? 0 : 1;
            if (starts != required || exits != required)
            {
                reason = "A finite catalog requires one start and one exit. A loop uses traversal segments only.";
                return false;
            }

            if (totalMinimumAppearances > run.SegmentCount)
            {
                reason = "Required minimum appearances exceed the planned segment count.";
                return false;
            }

            reason = string.Empty;
            return true;
        }

        /// <summary>
        /// Builds the legal candidate index list for one position. When the remaining
        /// slots exactly equal outstanding minimum appearances, optional candidates
        /// are excluded so required content cannot be starved by random selection.
        /// </summary>
        private static List<int> CollectCandidates(
            CorridorRunDefinition run,
            CorridorSegmentDefinition[] catalog,
            CorridorSegmentDefinition[] selected,
            int[] appearanceCounts,
            int[] lastAppearance,
            int sequenceIndex)
        {
            List<int> eligible = new List<int>(catalog.Length);
            CorridorSegmentRole role = CorridorSegmentRole.Traversal;
            if (!run.RepeatForDevelopment)
            {
                if (sequenceIndex == 0)
                {
                    role = CorridorSegmentRole.Start;
                }
                else if (sequenceIndex == selected.Length - 1)
                {
                    role = CorridorSegmentRole.Exit;
                }
            }

            int remainingSlots = selected.Length - sequenceIndex;
            var requiredExit = !run.RepeatForDevelopment && remainingSlots == 2
                ? Array.Find(catalog, item => item.Role == CorridorSegmentRole.Exit)
                : null;
            int outstandingMinimum = CountOutstandingMinimum(catalog, appearanceCounts);
            bool mustSelectRequiredType = remainingSlots <= outstandingMinimum;
            CorridorSegmentDefinition previous = sequenceIndex == 0 ? null : selected[sequenceIndex - 1];

            for (int catalogIndex = 0; catalogIndex < catalog.Length; catalogIndex++)
            {
                CorridorSegmentDefinition candidate = catalog[catalogIndex];
                if (candidate.Role != role || run.DifficultyTier < candidate.MinimumTier ||
                    run.DifficultyTier > candidate.MaximumTier)
                {
                    continue;
                }

                if (!HasRequiredUnlocks(candidate.RequiredUnlocks, run.UnlockedContentIds))
                {
                    continue;
                }

                if (candidate.MaximumAppearances > 0 &&
                    appearanceCounts[catalogIndex] >= candidate.MaximumAppearances)
                {
                    continue;
                }

                if (mustSelectRequiredType && appearanceCounts[catalogIndex] >= candidate.MinimumAppearances)
                {
                    continue;
                }

                int previousSequenceIndex = lastAppearance[catalogIndex] - 1;
                int distanceFromPreviousCopy = sequenceIndex - previousSequenceIndex;
                if (lastAppearance[catalogIndex] > 0 &&
                    distanceFromPreviousCopy <= candidate.CooldownSegments)
                {
                    continue;
                }

                if (previous != null && !CorridorSegmentCompatibility.CanFollow(previous, candidate, out _))
                {
                    continue;
                }

                if (requiredExit != null && !CorridorSegmentCompatibility.CanFollow(candidate, requiredExit, out _))
                {
                    continue;
                }
                eligible.Add(catalogIndex);
            }

            return eligible;
        }

        /// <summary>
        /// Requires every segment unlock key to exist in the run's enabled content
        /// set. Empty requirements make a segment available to a new player.
        /// </summary>
        private static bool HasRequiredUnlocks(string[] required, string[] available)
        {
            if (required == null || required.Length == 0)
            {
                return true;
            }

            for (int requiredIndex = 0; requiredIndex < required.Length; requiredIndex++)
            {
                bool found = false;
                for (int availableIndex = 0; available != null && availableIndex < available.Length; availableIndex++)
                {
                    if (string.Equals(required[requiredIndex], available[availableIndex], StringComparison.Ordinal))
                    {
                        found = true;
                        break;
                    }
                }

                if (!found)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Selects from the legal set using authored positive weights and the run's
        /// private deterministic random stream. UnityEngine.Random is intentionally
        /// avoided so unrelated visual randomness cannot reorder the corridor.
        /// </summary>
        private static int SelectWeighted(
            CorridorSegmentDefinition[] catalog,
            List<int> candidates,
            ref StableRandom random)
        {
            float totalWeight = 0f;
            for (int index = 0; index < candidates.Count; index++)
            {
                totalWeight += catalog[candidates[index]].SelectionWeight;
            }

            float cursor = random.NextUnitFloat() * totalWeight;
            for (int index = 0; index < candidates.Count; index++)
            {
                int catalogIndex = candidates[index];
                cursor -= catalog[catalogIndex].SelectionWeight;
                if (cursor <= 0f)
                {
                    return catalogIndex;
                }
            }

            // Floating-point rounding can leave a tiny positive remainder. The last
            // legal candidate is the deterministic and safe fallback.
            return candidates[candidates.Count - 1];
        }

        /// <summary>Counts the required occurrences not yet present in the partial plan.</summary>
        private static int CountOutstandingMinimum(
            CorridorSegmentDefinition[] catalog,
            int[] appearanceCounts)
        {
            int outstanding = 0;
            for (int index = 0; index < catalog.Length; index++)
            {
                outstanding += Math.Max(0, catalog[index].MinimumAppearances - appearanceCounts[index]);
            }

            return outstanding;
        }

        /// <summary>Verifies the finished plan rather than assuming candidate pressure succeeded.</summary>
        private static bool MinimumAppearancesSatisfied(
            CorridorSegmentDefinition[] catalog,
            int[] appearanceCounts,
            out string reason)
        {
            for (int index = 0; index < catalog.Length; index++)
            {
                if (appearanceCounts[index] < catalog[index].MinimumAppearances)
                {
                    reason = $"Segment '{catalog[index].SegmentId}' did not reach its required minimum appearances.";
                    return false;
                }
            }

            reason = string.Empty;
            return true;
        }

        /// <summary>
        /// Mixes every run-identity field into a non-zero 32-bit state. Changing the
        /// generator or content version therefore starts a new deterministic sequence
        /// even when the user-visible seed remains the same.
        /// </summary>
        private static uint DeriveRandomSeed(CorridorRunDefinition run)
        {
            unchecked
            {
                uint hash = 2166136261u;
                hash = (hash ^ (uint)run.Seed) * 16777619u;
                hash = (hash ^ (uint)run.GeneratorVersion) * 16777619u;
                hash = (hash ^ (uint)run.ContentVersion) * 16777619u;
                hash = (hash ^ (uint)run.DifficultyTier) * 16777619u;
                return hash == 0u ? 0x6D2B79F5u : hash;
            }
        }

        /// <summary>
        /// Small fixed-algorithm generator used only for plan selection. Its explicit
        /// arithmetic is stable across supported .NET runtimes, unlike relying on an
        /// implementation-specific System.Random sequence.
        /// </summary>
        private struct StableRandom
        {
            private uint state;

            public StableRandom(uint initialState)
            {
                state = initialState;
            }

            /// <summary>Returns a reproducible value in the half-open range [0, 1).</summary>
            public float NextUnitFloat()
            {
                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;
                return (state & 0x00FFFFFFu) / 16777216f;
            }
        }
    }
}

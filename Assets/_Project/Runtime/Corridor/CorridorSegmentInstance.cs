using UnityEngine;
using SphereCorridor.Corridor.Grid;

namespace SphereCorridor.Corridor
{
    /// <summary>
    /// Identifies one live prefab instance and exposes its world-space boundaries.
    /// Instance state is separate from the reusable segment definition asset.
    /// </summary>
    public sealed class CorridorSegmentInstance : MonoBehaviour
    {
        [SerializeField] private CorridorSegmentDefinition definition;
        [SerializeField] private int sequenceNumber;

        /// <summary>Gets the immutable type data used to create this occurrence.</summary>
        public CorridorSegmentDefinition Definition => definition;

        /// <summary>Gets this occurrence's order in the current run.</summary>
        public int SequenceNumber => sequenceNumber;

        /// <summary>Gets the world-space entry edge along the travel axis.</summary>
        public float StartX => transform.position.x - definition.Length * 0.5f;

        /// <summary>Gets the world-space exit edge along the travel axis.</summary>
        public float EndX => transform.position.x + definition.Length * 0.5f;

        private CorridorSegmentDefinition ownedDefinition;

        internal void OwnGeneratedDefinition(CorridorSegmentDefinition generated)
        {
            ownedDefinition = generated;
        }

        private void OnDestroy()
        {
            if (ownedDefinition == null) return;
            if (ownedDefinition.Blueprint != null) Destroy(ownedDefinition.Blueprint);
            Destroy(ownedDefinition);
        }

        internal bool ConfigureJunction(CorridorSegmentDefinition segment, int sequence,
            Generation.SplitJourney split, bool join, int choice, Material[] materials, Generation.RoadShape bend)
        {
            definition = segment;
            sequenceNumber = sequence;
            RefreshName();
            return TryGetComponent(out GridSegmentAssembler assembler) &&
                assembler.ConfigureJunction(segment.Blueprint, split, join, choice, materials, bend);
        }

        public void RefreshName()
        {
            name = $"Segment {sequenceNumber:000} — {definition.SegmentId}";
        }

        /// <summary>
        /// Associates a newly instantiated prefab with its selected definition and run order.
        /// </summary>
        public bool Configure(CorridorSegmentDefinition segmentDefinition, int sequence)
        {
            definition = segmentDefinition;
            sequenceNumber = sequence;
            RefreshName();

            if (definition.Role != CorridorSegmentRole.Traversal && definition.EndBulkhead != null)
            {
                bool start = definition.Role == CorridorSegmentRole.Start;
                var bulkhead = Instantiate(definition.EndBulkhead, transform, false);
                bulkhead.name = "Terminal Bulkhead";
                bulkhead.transform.localPosition = Vector3.right * ((start ? -1f : 1f) * definition.Length * 0.5f);
                bulkhead.transform.localRotation = Quaternion.Euler(0f, start ? 180f : 0f, 0f);

                // On an ultrawide display the camera margin can extend behind the launch deck.
                // Keep the shell and ring inside even when braking all the way into reverse.
                var panel = bulkhead.GetComponentInChildren<MeshFilter>();
                if (panel != null && panel.sharedMesh != null && bulkhead.GetComponentInChildren<Collider>() == null)
                {
                    Bounds bounds = panel.sharedMesh.bounds;
                    var stop = panel.gameObject.AddComponent<BoxCollider>();
                    stop.center = bounds.center;
                    stop.size = bounds.size;
                }
            }

            if (definition.Blueprint == null)
            {
                return true;
            }

            return TryGetComponent(out GridSegmentAssembler assembler) &&
                   assembler.ConfigureAndBuild(definition.Blueprint);
        }
    }
}

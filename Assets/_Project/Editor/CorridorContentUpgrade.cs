using System;
using System.Collections.Generic;
using System.Linq;
using SphereCorridor.Corridor;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SphereCorridor.Editor
{
    /// <summary>One-time revision 7 upgrade. Preserve prefab links, matrices, tuning and GUIDs.</summary>
    internal static class CorridorContentUpgrade
    {
        private const string Definitions = "Assets/_Project/Definitions/";
        private const string Segments = Definitions + "Segments/";
        private const string Generation = Definitions + "Generation/";

        private static string CanonicalId(string id) => id switch
        {
            "training_neutral" => "clear_straight",
            "training_slalom" => "block_slalom",
            "training_targets" => "target_gallery",
            "training_combat" => "combat_gap",
            "movement_training" => "combat_gap",
            _ => id
        };

        // This is an explicit conversion of the four supplied definitions only.
        // Leave unrecognised author content untouched and report conflicts up front.
        private static readonly (string OldFile, string OldGrid, string OriginalGridId, string Name, string Id)[] Layouts =
        {
            (Segments + "TrainingNeutralSegment", "TrainingNeutralGrid", "training_neutral_grid", "ClearStraight", "clear_straight"),
            (Segments + "TrainingSlalomSegment", "TrainingSlalomGrid", "training_slalom_grid", "BlockSlalom", "block_slalom"),
            (Segments + "TrainingTargetGallerySegment", "TrainingTargetGalleryGrid", "training_target_gallery_grid", "TargetGallery", "target_gallery"),
            (Definitions + "BasicMovementSegment", "TrainingCombatGrid", "training_combat_grid", "CombatGap", "combat_gap")
        };

        internal static void Apply(CorridorSegmentStreamer streamer)
        {
            if (streamer == null || streamer.SegmentCatalog == null || streamer.RunDefinition == null)
            {
                throw new InvalidOperationException("Gameplay is missing the corridor, catalog or run.");
            }

            var moves = new List<(string Source, string Destination)>();
            CheckAsset(streamer.RunDefinition, Generation + "TrainingFiniteRun", Generation + "StandardRun", moves);
            CheckAsset(streamer.SegmentCatalog, Generation + "TrainingSegmentCatalog", Generation + "CorridorCatalog", moves);
            CorridorSegmentDefinition[] definitions = streamer.SegmentCatalog.CreatePlanningSnapshot();
            if (definitions.Length != Layouts.Length)
            {
                throw new InvalidOperationException("Unexpected catalog size. No assets moved.");
            }

            foreach (var layout in Layouts)
            {
                CorridorSegmentDefinition segment = definitions.Single(s => s != null && CanonicalId(s.SegmentId) == layout.Id);
                CheckAsset(segment, layout.OldFile, Segments + layout.Name + "Segment", moves);
                CheckAsset(segment.Blueprint, Segments + layout.OldGrid, Segments + layout.Name + "Grid", moves);
                string gridId = segment.Blueprint.StableId;
                if (gridId != layout.Id + "_grid" && gridId != layout.OriginalGridId)
                {
                    throw new InvalidOperationException($"Unexpected grid ID '{gridId}'. No assets moved.");
                }
            }

            const string materials = "Assets/_Project/Art/Materials/";
            foreach ((string oldName, string newName) in new[]
            {
                ("M1_Floor", "CorridorFloor"),
                ("M1_Wall", "CorridorWall"),
                ("M1_Player", "SphereShell"),
                ("M1_Obstacle", "JumpBarrier"),
                ("M2_PlasmaImmune", "PlasmaResistantBlock"),
                ("M2_PlasmaVulnerable", "DestructibleTarget"),
                ("M2_Plasma", "PlasmaProjectile"),
            })
            {
                Material material = AssetDatabase.LoadAssetAtPath<Material>(materials + oldName + ".mat");
                if (material != null)
                {
                    CheckAsset(material, materials + oldName, materials + newName, moves, ".mat");
                }
            }

            // Test the complete converted data before touching persistent objects.
            var copies = new List<CorridorSegmentDefinition>();
            CorridorSegmentCatalog trial = ScriptableObject.CreateInstance<CorridorSegmentCatalog>();
            try
            {
                foreach (CorridorSegmentDefinition source in definitions)
                {
                    CorridorSegmentDefinition copy = Object.Instantiate(source);
                    copies.Add(copy);
                    ConvertLinks(copy);
                }

                trial.Configure(copies.ToArray());
                if (!trial.IsValid(out string reason) ||
                    !CorridorRunPlanner.TryCreatePlan(streamer.RunDefinition, trial.CreatePlanningSnapshot(), out _, out reason))
                {
                    throw new InvalidOperationException($"Cannot upgrade catalog. {reason}");
                }
            }
            finally
            {
                foreach (CorridorSegmentDefinition copy in copies)
                {
                    Object.DestroyImmediate(copy);
                }
                Object.DestroyImmediate(trial);
            }

            // Each step accepts its final path on retry after an interrupted import.
            foreach (var move in moves)
            {
                string error = AssetDatabase.MoveAsset(move.Source, move.Destination);
                if (!string.IsNullOrEmpty(error))
                {
                    throw new InvalidOperationException(error);
                }
            }

            foreach (CorridorSegmentDefinition segment in streamer.SegmentCatalog.CreatePlanningSnapshot())
            {
                ConvertLinks(segment);
                var grid = new SerializedObject(segment.Blueprint);
                grid.FindProperty("stableId").stringValue = segment.SegmentId + "_grid";
                grid.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssetIfDirty(segment.Blueprint);
                AssetDatabase.SaveAssetIfDirty(segment);
            }
        }

        private static void CheckAsset(Object asset, string original, string target,
            List<(string Source, string Destination)> moves, string extension = ".asset")
        {
            if (asset == null || EditorUtility.IsDirty(asset))
            {
                throw new InvalidOperationException($"Missing or unsaved asset '{original}'. Save changes then retry.");
            }

            string path = AssetDatabase.GetAssetPath(asset);
            string destination = target + extension;
            if (path == destination)
            {
                return;
            }

            if (path != original + extension ||
                !string.IsNullOrEmpty(AssetDatabase.ValidateMoveAsset(path, destination)))
            {
                throw new InvalidOperationException($"Cannot safely move '{path}' to '{destination}'.");
            }
            moves.Add((path, destination));
        }

        private static void ConvertLinks(CorridorSegmentDefinition segment)
        {
            var data = new SerializedObject(segment);
            SerializedProperty id = data.FindProperty("segmentId");
            id.stringValue = CanonicalId(id.stringValue);
            foreach (string field in new[] { "allowedFollowingSegmentIds", "prohibitedFollowingSegmentIds", "adjacencyExclusions" })
            {
                SerializedProperty links = data.FindProperty(field);
                for (int i = 0; i < links.arraySize; i++)
                {
                    SerializedProperty item = links.GetArrayElementAtIndex(i);
                    item.stringValue = CanonicalId(item.stringValue);
                }
            }
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

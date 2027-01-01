using System;
using SphereCorridor.Corridor.Grid;
using UnityEditor;
using UnityEngine;

namespace SphereCorridor.Editor
{
    /// <summary>Validate the entire kit before filling only vacant visual slots.</summary>
    internal static class ModularObstacleSetup
    {
        private const string Root = "Assets/_Project/Definitions/Segments/";

        [MenuItem("Tools/Sphere Corridor/Gameplay/Install Modular Obstacles")]
        private static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            var block = Definition("PlasmaImmuneBlock", "plasma_immune_block");
            var target = Definition("PlasmaVulnerableTarget", "plasma_vulnerable_target");
            var crate = Definition("FreightCase", "freight_case");
            var rail = Definition("BreakawayRail", "breakaway_rail");
            var gate = Definition("RetractingGate", "retracting_gate");
            var gap = AssetDatabase.LoadAssetAtPath<FloorTileDefinition>(Root + "GapFloor.asset");
            var range = AssetDatabase.LoadAssetAtPath<SegmentBlueprintDefinition>(Root + "ObstacleRangeGrid.asset");
            if (gap == null || gap.IsWalkable || !gap.IsValid(out _) || !gate.Retracts ||
                crate.ImpactDamageType == null || range == null || !range.IsValid(out _))
            {
                throw new InvalidOperationException("Check GapFloor, FreightCase, RetractingGate and ObstacleRangeGrid.");
            }

            var machine = EnvironmentModel.Load("MachineBlock");
            var canister = EnvironmentModel.Load("PulseCanister");
            var freight = EnvironmentModel.Load("FreightCase");
            var barrier = EnvironmentModel.Load("BreakawayRail");
            var shutter = EnvironmentModel.Load("RetractingGate");
            var sill = EnvironmentModel.Load("GateSill");
            var signal = EnvironmentModel.Load("GateSignal");
            var trim = EnvironmentModel.Load("GapLiner");

            int count = Bind(block, machine) + Bind(target, canister) + Bind(crate, freight) +
                Bind(rail, barrier) + Bind(gate, shutter) + Bind(gate, sill, "gateSill") +
                Bind(gate, signal, "gateSignal") + Bind(gap, trim, "gapLiner");
            Selection.activeObject = range;
            Debug.Log($"Modular obstacles ready. Assigned {count} empty slots. " +
                "Use Place Obstacle Range Ahead during Play.", range);
        }

        private static SegmentPlaceableDefinition Definition(string file, string id)
        {
            var item = AssetDatabase.LoadAssetAtPath<SegmentPlaceableDefinition>(Root + file + ".asset");
            if (item == null || item.StableId != id || item.PrefabOverride != null || !item.IsValid(out _))
            {
                throw new InvalidOperationException($"Check {file} before installing obstacle models.");
            }
            return item;
        }

        private static int Bind(ScriptableObject target, GameObject model, string slot = "visualModel")
        {
            using (var serialized = new SerializedObject(target))
            {
                var property = serialized.FindProperty(slot);
                if (property.objectReferenceValue != null)
                {
                    return 0;
                }
                property.objectReferenceValue = model;
                serialized.ApplyModifiedProperties();
            }
            AssetDatabase.SaveAssetIfDirty(target);
            return 1;
        }
    }
}

using SphereCorridor.Corridor.Grid;
using UnityEditor;
using UnityEngine;

namespace SphereCorridor.Editor
{
    /// <summary>
    /// Presents the flattened serialized arrays as a readable matrix when a blueprint
    /// asset is selected. Raw arrays remain available for precise advanced editing.
    /// </summary>
    [CustomEditor(typeof(SegmentBlueprintDefinition))]
    public sealed class SegmentBlueprintDefinitionEditor : UnityEditor.Editor
    {
        private bool showRawMatrices;

        /// <summary>Draws dimensions first, then a compact longitudinal/lateral preview.</summary>
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawPropertiesExcluding(
                serializedObject,
                "m_Script",
                "floorCells",
                "contentCells",
                "nearBoundary",
                "farBoundary");
            serializedObject.ApplyModifiedProperties();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Grid Preview", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Rows progress along world X. Columns cross the corridor on world Z. " +
                ". = floor, G = gap, I = immune, V = vulnerable, + = footprint. " +
                "C = impact case, R = retracting gate, E = enemy, D = damageable, O = other. " +
                "Near / Far edges: S = solid, W = window, F = flush, L = latch.",
                MessageType.Info);
            DrawMatrixPreview((SegmentBlueprintDefinition)target);

            EditorGUILayout.Space();
            showRawMatrices = EditorGUILayout.Foldout(showRawMatrices, "Raw Serialized Matrices", true);
            if (showRawMatrices)
            {
                serializedObject.Update();
                EditorGUILayout.PropertyField(serializedObject.FindProperty("floorCells"), true);
                EditorGUILayout.PropertyField(serializedObject.FindProperty("contentCells"), true);
                EditorGUILayout.PropertyField(serializedObject.FindProperty("nearBoundary"), true);
                EditorGUILayout.PropertyField(serializedObject.FindProperty("farBoundary"), true);
                serializedObject.ApplyModifiedProperties();
            }
        }

        /// <summary>Renders a non-editable cell map without relying on color alone.</summary>
        private static void DrawMatrixPreview(SegmentBlueprintDefinition blueprint)
        {
            if (blueprint == null || blueprint.FloorCellCount != blueprint.LengthCells * blueprint.WidthCells ||
                blueprint.ContentCellCount != blueprint.LengthCells * blueprint.WidthCells)
            {
                EditorGUILayout.LabelField("Matrix data is incomplete; run validation for details.");
                return;
            }

            float risk = blueprint.GetContentRisk(out int tier);
            EditorGUILayout.LabelField($"Content only | Risk {risk:0.##} | Minimum tier {tier}");
            bool hasWalls = blueprint.NearBoundaryCount == blueprint.LengthCells &&
                blueprint.FarBoundaryCount == blueprint.LengthCells;
            var reserved = new bool[blueprint.FloorCellCount];
            for (int x = 0; x < blueprint.LengthCells; x++)
            {
                for (int lane = 0; lane < blueprint.WidthCells; lane++)
                {
                    var area = blueprint.GetContentCell(x, lane).Footprint(x, lane);
                    for (int row = Mathf.Max(0, area.xMin); row < Mathf.Min(area.xMax, blueprint.LengthCells); row++)
                    {
                        for (int col = Mathf.Max(0, area.yMin); col < Mathf.Min(area.yMax, blueprint.WidthCells); col++)
                        {
                            reserved[blueprint.GetIndex(row, col)] = true;
                        }
                    }
                }
            }

            EditorGUI.BeginDisabledGroup(true);
            for (int lengthIndex = 0; lengthIndex < blueprint.LengthCells; lengthIndex++)
            {
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label($"{lengthIndex:00}", GUILayout.Width(24f));
                if (hasWalls)
                {
                    GUILayout.Label(WallSymbol(blueprint.GetNearBoundary(lengthIndex).Definition), GUILayout.Width(18f));
                }
                for (int widthIndex = 0; widthIndex < blueprint.WidthCells; widthIndex++)
                {
                    string symbol = GetCellSymbol(blueprint, lengthIndex, widthIndex);
                    if (symbol == "." && reserved[blueprint.GetIndex(lengthIndex, widthIndex)])
                    {
                        symbol = "+";
                    }
                    GUILayout.Button(symbol, GUILayout.Width(28f), GUILayout.Height(20f));
                }
                if (hasWalls)
                {
                    GUILayout.Label(WallSymbol(blueprint.GetFarBoundary(lengthIndex).Definition), GUILayout.Width(18f));
                }
                EditorGUILayout.EndHorizontal();
            }
            EditorGUI.EndDisabledGroup();
        }

        private static string WallSymbol(BoundaryTileDefinition tile)
        {
            if (tile == null)
            {
                return "-";
            }
            switch (tile.Kind)
            {
                case BoundaryKind.Structural: return "S";
                case BoundaryKind.Window: return "W";
                case BoundaryKind.Destructible: return tile.LatchDepth > 0f ? "L" : "F";
                default: return "?";
            }
        }

        /// <summary>Chooses an accessible text symbol for one composed cell.</summary>
        private static string GetCellSymbol(
            SegmentBlueprintDefinition blueprint,
            int lengthIndex,
            int widthIndex)
        {
            SegmentPlaceableDefinition content =
                blueprint.GetContentCell(lengthIndex, widthIndex).Definition;
            if (content != null)
            {
                if (content.Sentry != null)
                {
                    return "E";
                }

                if (content.Retracts)
                {
                    return "R";
                }

                if (content.ImpactDamageType != null)
                {
                    return "C";
                }

                if (content.StableId.Contains("immune"))
                {
                    return "I";
                }

                if (content.StableId.Contains("vulnerable"))
                {
                    return "V";
                }

                return content.HealthDefinition != null ? "D" : "O";
            }

            FloorTileDefinition floor = blueprint.GetFloorCell(lengthIndex, widthIndex).Definition;
            return floor == null || floor.TraversalKind == FloorTraversalKind.Gap ? "G" : ".";
        }
    }
}

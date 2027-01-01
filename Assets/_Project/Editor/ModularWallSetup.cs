using System;
using SphereCorridor.Corridor.Grid;
using UnityEditor;
using UnityEngine;

namespace SphereCorridor.Editor
{
    /// <summary>Bind the actual imported FBX roots without assuming any Unity file IDs.</summary>
    internal static class ModularWallSetup
    {
        private const string Root = "Assets/_Project/";

        [MenuItem("Tools/Sphere Corridor/Gameplay/Install Modular Walls")]
        private static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            var wall = Tile("StructuralWall", "structural_wall", BoundaryKind.Structural);
            var window = Tile("FiringWindow", "firing_window", BoundaryKind.Window);
            var panel = Tile("BreakawayPanel", "breakaway_panel", BoundaryKind.Destructible);
            var flush = Tile("FlushPanel", "flush_panel", BoundaryKind.Destructible);
            if (flush.LatchDepth != 0f)
            {
                throw new InvalidOperationException("FlushPanel requires Latch Depth = 0.");
            }

            var hull = EnvironmentModel.Load("HullPanel");
            var frame = EnvironmentModel.Load("PortFrame");
            var plate = EnvironmentModel.Load("FrangiblePlate");
            var latch = EnvironmentModel.Load("ReleaseLatch");
            int changes = Bind(wall, hull) + Bind(window, frame) + Bind(panel, frame, plate, latch) +
                Bind(flush, frame, plate);
            Selection.activeObject = wall;
            Debug.Log($"Modular walls ready. Updated {changes} definitions, preserving existing models. " +
                "Use Place Wall Range Ahead during Play to check both panel variants.", wall);
        }

        private static BoundaryTileDefinition Tile(string file, string id, BoundaryKind kind)
        {
            var tile = AssetDatabase.LoadAssetAtPath<BoundaryTileDefinition>(Root + "Definitions/Segments/" + file + ".asset");
            if (tile == null || tile.StableId != id || tile.Kind != kind || tile.PrefabOverride != null || !tile.IsValid(out _))
            {
                throw new InvalidOperationException($"Check {file} before installing wall models.");
            }
            return tile;
        }

        private static int Bind(BoundaryTileDefinition tile, GameObject surface,
            GameObject insert = null, GameObject latch = null)
        {
            using (var serialized = new SerializedObject(tile))
            {
                if (tile.SurfaceModel == null)
                {
                    serialized.FindProperty("surfaceModel").objectReferenceValue = surface;
                }
                if (insert != null && tile.InsertModel == null)
                {
                    serialized.FindProperty("insertModel").objectReferenceValue = insert;
                }
                if (latch != null && tile.LatchModel == null)
                {
                    serialized.FindProperty("latchModel").objectReferenceValue = latch;
                }
                if (!serialized.ApplyModifiedProperties())
                {
                    return 0;
                }
            }

            AssetDatabase.SaveAssetIfDirty(tile);
            return 1;
        }
    }
}

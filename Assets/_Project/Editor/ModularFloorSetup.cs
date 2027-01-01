using System;
using SphereCorridor.Corridor.Grid;
using UnityEditor;
using UnityEngine;

namespace SphereCorridor.Editor
{
    /// <summary>Bind the imported models through Unity so no generated FBX sub-asset ID is guessed.</summary>
    public static class ModularFloorSetup
    {
        private const string Root = "Assets/_Project/";
        private const string Action = "Install Modular Floor";

        [MenuItem("Tools/Sphere Corridor/Gameplay/" + Action)]
        private static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            var floor = AssetDatabase.LoadAssetAtPath<FloorTileDefinition>(
                Root + "Definitions/Segments/StandardFloor.asset");
            var deck = Model("SatinDeck");
            var approach = Model("ServiceDeck");
            if (floor == null || floor.StableId != "standard_floor" || !floor.IsWalkable || floor.PrefabOverride != null)
            {
                throw new InvalidOperationException("Check the original StandardFloor definition before installation.");
            }

            if (floor.SurfaceModel != null || floor.GapApproachModel != null)
            {
                Selection.activeObject = floor;
                Debug.Log("StandardFloor already has a surface assignment. Keeping current choices.", floor);
                return;
            }

            using (var serialized = new SerializedObject(floor))
            {
                serialized.FindProperty("surfaceModel").objectReferenceValue = deck;
                serialized.FindProperty("gapApproachModel").objectReferenceValue = approach;
                serialized.ApplyModifiedProperties();
            }

            EditorUtility.SetDirty(floor);
            AssetDatabase.SaveAssetIfDirty(floor);
            Selection.activeObject = floor;
            Debug.Log("Modular floor installed. Press Play to rebuild the initial floor and stream the same tiles.", floor);
        }

        private static GameObject Model(string name)
        {
            string path = Root + "Art/Models/Environment/" + name + ".fbx";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var expected = AssetDatabase.LoadAssetAtPath<Material>(Root + "Art/Materials/Surfaces/" + name + ".mat");
            if (model == null || expected == null || model.GetComponentsInChildren<Collider>(true).Length != 0 ||
                model.GetComponentsInChildren<Rigidbody>(true).Length != 0 ||
                model.GetComponentsInChildren<MeshRenderer>(true).Length != 1 ||
                model.GetComponentInChildren<MeshRenderer>(true).sharedMaterial != expected)
            {
                throw new InvalidOperationException("Check the imported mesh and external material for " + path);
            }

            return model;
        }
    }
}

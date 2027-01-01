using System;
using UnityEditor;
using UnityEngine;

namespace SphereCorridor.Editor
{
    internal static class EnvironmentModel
    {
        private const string Root = "Assets/_Project/";

        internal static GameObject Load(string name, string folder = "Environment")
        {
            string path = Root + "Art/Models/" + folder + "/" + name + ".fbx";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null || asset.GetComponentInChildren<Collider>(true) != null ||
                asset.GetComponentInChildren<Rigidbody>(true) != null ||
                asset.GetComponentsInChildren<MeshRenderer>(true).Length != 1)
            {
                throw new InvalidOperationException("Check environment model at " + path);
            }

            foreach (Material material in asset.GetComponentInChildren<MeshRenderer>(true).sharedMaterials)
            {
                if (material == null || !AssetDatabase.GetAssetPath(material).EndsWith(".mat", StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException("Check external material assignments at " + path);
                }
            }
            return asset;
        }
    }
}

using UnityEngine;

namespace SphereCorridor.Enemies
{
    /// <summary>Rendering bounds only. Occlusion, attack margins and editor cameras do not retire enemies.</summary>
    internal sealed class EnemyViewBounds
    {
        private readonly Renderer[] renderers;
        private readonly Transform root;
        private readonly Plane[] planes = new Plane[6];

        internal EnemyViewBounds(Transform model)
        {
            root = model;
            renderers = model.GetComponentsInChildren<Renderer>(true);
        }

        internal bool Outside(Camera camera)
        {
            if (camera == null || !camera.isActiveAndEnabled || root == null) return false;
            var bounds = new Bounds(root.position, Vector3.zero);
            foreach (var renderer in renderers)
                if (renderer != null) bounds.Encapsulate(renderer.bounds);
            bounds.Expand(.4f);
            GeometryUtility.CalculateFrustumPlanes(camera, planes);
            return !GeometryUtility.TestPlanesAABB(planes, bounds);
        }
    }
}

using UnityEngine;

namespace SphereCorridor.Enemies
{
    /// <summary>The model identifies the role. The line shows the current recipient.</summary>
    internal sealed class SpecialistSignal
    {
        private readonly LineRenderer link;
        private readonly Transform owner;

        public SpecialistSignal(Transform owner, Material material)
        {
            this.owner = owner;
            var child = new GameObject("Squad connection");
            child.transform.SetParent(owner, false);
            link = child.AddComponent<LineRenderer>();
            link.sharedMaterial = material;
            link.startWidth = link.endWidth = .055f;
            link.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            link.positionCount = 2;
            link.useWorldSpace = true;
            link.enabled = false;
        }

        public void Show(SentryController ally)
        {
            if (link == null) return;
            link.enabled = ally != null;
            if (ally == null) return;
            link.SetPosition(0, owner.position + Vector3.up * .32f);
            link.SetPosition(1, ally.transform.position + Vector3.up * .32f);
        }
    }
}

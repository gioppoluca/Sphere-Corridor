using UnityEngine;

namespace SphereCorridor.Enemies
{
    /// <summary>Only the model turns. The grid footprint and the physics body stay fixed.</summary>
    public sealed class CorridorTurret : SentryController
    {
        public string WeaponId => Gun.StableId;

        private Quaternion rest;
        private bool aligned;

        protected override void Face(Vector3 direction)
        {
            if (Hull == null) return;
            if (!aligned)
            {
                rest = Hull.rotation;
                aligned = true;
            }
            Hull.rotation = Quaternion.FromToRotation(Vector3.left, direction) * rest;
        }
    }
}

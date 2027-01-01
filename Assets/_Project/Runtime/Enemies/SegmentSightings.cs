using UnityEngine;

namespace SphereCorridor.Enemies
{
    /// <summary>One short-lived observation owned by a single live segment. No player reference or forwarding.</summary>
    public sealed class SegmentSightings
    {
        private object source;
        private Vector3 point;
        private float expires;

        public void Confirm(object observer, Vector3 position, float now)
        {
            source = observer;
            point = position;
            expires = now + 1.2f;
        }

        public bool Read(object listener, float now, out Vector3 position)
        {
            bool valid = source != null && !ReferenceEquals(listener, source) && now < expires;
            position = valid ? point : default;
            return valid;
        }

        public void Clear() => source = null;
    }
}

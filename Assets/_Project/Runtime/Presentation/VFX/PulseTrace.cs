using SphereCorridor.Combat;
using UnityEngine;

namespace SphereCorridor.Presentation.VFX
{
    // One cached rig per borrowed projectile. Local lengths are metres, even on a scaled prefab.
    internal sealed class PulseTrace
    {
        private readonly Transform root;
        private readonly LineRenderer[] rings = new LineRenderer[3];
        private readonly LineRenderer[] tail = new LineRenderer[3];
        private Pulse shot;

        public PulseTrace(Transform parent)
        {
            root = new GameObject("Pulse trace").transform;
            root.SetParent(parent, false);
            var s = parent.lossyScale;
            root.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z);
        }

        public void Clear()
        {
            root.gameObject.SetActive(false);
            shot = default;
        }

        private LineRenderer Stroke(ref LineRenderer line, string name, float width)
        {
            line ??= ShotTrace.Stroke(root, name);
            line.sharedMaterial = shot.Light;
            line.startWidth = line.endWidth = width;
            line.startColor = line.endColor = shot.Tint;
            return line;
        }

        public void Show(in Pulse pulse)
        {
            shot = pulse;
            root.gameObject.SetActive(true);
            for (int i = 0; i < rings.Length; i++)
            {
                if (i >= shot.Rings)
                {
                    if (rings[i] != null) rings[i].enabled = false;
                    continue;
                }
                var ring = Stroke(ref rings[i], "Wavefront", shot.Tier.width);
                ring.loop = true;
                ring.positionCount = 32;
                // Slight rake keeps the opening legible from the side camera.
                ring.transform.localRotation = Quaternion.Euler(0, 21, 0);
                ring.transform.localPosition = Vector3.back * (i * shot.Spacing);
                float radius = shot.Radius * (1f - .09f * i);
                for (int j = 0; j < ring.positionCount; ++j)
                {
                    float angle = 2 * Mathf.PI * j / ring.positionCount;
                    ring.SetPosition(j, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * radius);
                }
            }

            for (int i = 0; i < tail.Length; ++i)
            {
                float factor = shot.Rings > 0 ? .52f : 1f - .26f * i;
                var line = Stroke(ref tail[i], "Ion streak", factor * shot.Tier.width);
                line.positionCount = 2;
                line.endWidth *= .43f;
                Color end = shot.Tint;
                end.a *= .24f;
                line.endColor = end;
            }
            Travel(.001f);
        }

        // Grow from the muzzle. No trail sample may predate the shot.
        public void Travel(float metres)
        {
            for (int i = 0; i < shot.Rings; ++i)
                rings[i].enabled = metres >= i * shot.Spacing;
            float length = shot.Tier.length;
            if (shot.Rings > 0)
            {
                float offset = (shot.Rings - 1) * shot.Spacing + .08f;
                Segment(0, metres, offset, length, .02f);
                Segment(1, metres, offset + .12f, length * .82f, .14f);
                Segment(2, metres, offset + .06f, length * .92f, -.13f);
            }
            else
            {
                Segment(0, metres, 0, .55f * length, 0);
                Segment(1, metres, .62f * length, .8f * length, 0);
                Segment(2, metres, .87f * length, length, 0);
            }
        }

        private void Segment(int index, float travel, float start, float end, float height)
        {
            var line = tail[index];
            float stop = Mathf.Min(travel, end);
            line.enabled = stop > start;
            if (!line.enabled) return;
            line.SetPosition(0, new Vector3(0, height, -start));
            line.SetPosition(1, new Vector3(0, height, -stop));
        }
    }
}

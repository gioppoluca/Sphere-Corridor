using SphereCorridor.Combat;
using UnityEngine;

namespace SphereCorridor.Presentation
{
    // Geometry is local to a unit-scale child, so it travels with the pooled shot.
    internal sealed class ShotTrace
    {
        private readonly Transform root;
        private readonly LineRenderer[] strokes = new LineRenderer[3];
        private LineRenderer laser;

        internal static LineRenderer Stroke(Transform owner, string label)
        {
            var line = new GameObject(label).AddComponent<LineRenderer>();
            line.transform.SetParent(owner, false);
            line.useWorldSpace = false;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;
            return line;
        }

        public ShotTrace(Transform parent)
        {
            root = new GameObject("Shot signature").transform;
            root.SetParent(parent, false);
            Vector3 s = parent.lossyScale;
            root.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z);
        }

        private LineRenderer Draw(int index, Material light, float width, int count)
        {
            var line = strokes[index] ??= Stroke(root, "Ion trace");
            line.sharedMaterial = light;
            line.positionCount = count;
            line.startWidth = line.endWidth = width;
            line.enabled = true;
            return line;
        }

        public void Clear()
        {
            foreach (var line in strokes) if (line != null) line.enabled = false;
            laser = null;
        }

        public void Fade(float fraction)
        {
            if (laser == null) return;
            laser.startWidth = laser.endWidth = .085f * fraction;
            strokes[0].startWidth = strokes[0].endWidth = .035f * fraction;
        }

        public void Show(WeaponDefinition gun, LineRenderer beam)
        {
            var light = gun.Tracer;
            if (gun.IsBeam)
            {
                laser = beam;
                var core = Draw(0, light, .035f, 2);
                core.SetPosition(0, Vector3.up * .01f);
                core.SetPosition(1, root.InverseTransformPoint(beam.GetPosition(1)) + Vector3.up * .01f);
                Fade(1f);
                return;
            }
            if (gun.Pattern == ShotPattern.Wave)
            {
                for (int i = 0; i < 2; ++i)
                {
                    var arc = Draw(i, light, i == 0 ? .072f : .024f, 17);
                    for (int j = 0; j <= 16; ++j)
                    {
                        float t = (j - 8) / 8f;
                        arc.SetPosition(j, new Vector3(t * gun.WaveWidth * .5f, 0, .12f - .16f*t*t - i*.1f));
                    }
                }
                return;
            }
            bool seeker = gun.Pattern == ShotPattern.Seeker;
            var tail = Draw(0, light, seeker ? .14f : .11f, 2);
            tail.SetPosition(0, Vector3.forward * (seeker ? .21f : .06f));
            tail.SetPosition(1, Vector3.back * (seeker ? .5f : .67f));
            tail.endWidth = .006f;
            if (seeker)
            {
                var fins = Draw(1, light, .043f, 3);
                fins.SetPosition(0, new Vector3(-.18f, 0, -.2f));
                fins.SetPosition(1, Vector3.forward * .11f);
                fins.SetPosition(2, new Vector3(.18f, 0, -.2f));
            }
            else
            {
                var halo = Draw(1, light, .021f, 17);
                for (int i = 0; i <= 16; i++)
                {
                    float t = Mathf.PI * i / 8f;
                    halo.SetPosition(i, new Vector3(.183f * Mathf.Cos(t), .183f * Mathf.Sin(t), -.04f));
                }
            }
        }
    }

    internal sealed class ImpactRings
    {
        private readonly Transform owner;
        private readonly LineRenderer[] rings = new LineRenderer[16];
        private readonly float[] ends = new float[16], sizes = new float[16];
        private int cursor;
        public ImpactRings(Transform owner) => this.owner = owner;
        public void Play(Vector3 point, Material light, bool large)
        {
            int i = cursor++ % rings.Length;
            if (rings[i] == null)
            {
                var ring = rings[i] = ShotTrace.Stroke(owner, "Impact");
                ring.positionCount = 25;
                for (int j = 0; j <= 24; ++j)
                {
                    float a = Mathf.PI * j / 12;
                    ring.SetPosition(j, new Vector3(Mathf.Cos(a), .04f, Mathf.Sin(a)));
                }
            }
            rings[i].transform.position = point;
            rings[i].sharedMaterial = light;
            rings[i].enabled = true;
            ends[i] = Time.time + .14f;
            sizes[i] = large ? .61f : .32f;
        }

        public void Tick()
        {
            for (int i = 0; i < rings.Length; ++i)
            {
                var line = rings[i];
                if (line == null || !line.enabled) continue;
                float t = (ends[i] - Time.time) / .14f;
                if (t <= 0f) { line.enabled = false; continue; }
                line.transform.localScale = Vector3.one * ((1 - t) * sizes[i] + .05f);
                line.startWidth = line.endWidth = .045f * t;
            }
        }
    }
}

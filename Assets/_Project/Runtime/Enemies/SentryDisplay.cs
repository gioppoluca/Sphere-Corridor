using UnityEngine;

namespace SphereCorridor.Enemies
{
    /// <summary>Show a fixed line of fire, recoil and collapse without moving the physics proxy.</summary>
    public sealed class SentryDisplay : MonoBehaviour
    {
        private LineRenderer[] radial;
        private float beamLength;
        private LineRenderer destination;
        private LineRenderer secondEdge;
        private Vector3 ramHalf;
        private Transform hull;
        private LineRenderer sight;
        private Vector3 initialScale;
        private float recoil;
        private bool anchored;
        private bool laser;
        private float collapse = -1f;

        public void Configure(Transform model, Material signal, bool fixedMount = false, bool beam = false)
        {
            anchored = fixedMount;
            laser = beam;
            hull = model;
            if (hull != null)
            {
                initialScale = hull.localScale;
                // The sensor projects farther from the origin than the engine. FBX may mirror X.
                var filter = hull.GetComponentInChildren<MeshFilter>();
                if (filter != null && hull.InverseTransformPoint(
                    filter.transform.TransformPoint(filter.sharedMesh.bounds.center)).x > 0f)
                {
                    hull.localRotation = Quaternion.Euler(0f, 180f, 0f);
                }
            }

            var guide = new GameObject("Firing Line");
            guide.transform.SetParent(transform, false);
            sight = guide.AddComponent<LineRenderer>();
            sight.enabled = false;
            sight.useWorldSpace = true;
            sight.positionCount = 2;
            sight.sharedMaterial = signal;
            sight.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            sight.receiveShadows = false;
        }

        public void ConfigureRam(Vector3 half)
        {
            secondEdge = Instantiate(sight, transform);
            secondEdge.name = "Charge Edge";
            ramHalf = half;
        }

        public void RamLane(float progress, Vector3 start, Vector3 end)
        {
            Vector3 normal = Vector3.Cross(Vector3.up, end - start).normalized;
            Vector3 side = normal * (Mathf.Abs(normal.x) * ramHalf.x + Mathf.Abs(normal.z) * ramHalf.z);
            Aim(true, progress, start - side, end - side);
            secondEdge.enabled = true;
            secondEdge.startWidth = sight.startWidth;
            secondEdge.endWidth = sight.endWidth;
            secondEdge.SetPosition(0, start + side);
            secondEdge.SetPosition(1, end + side);
        }

        public void ConfigureRadial(Material material, int count, float range)
        {
            beamLength = range;
            radial = new LineRenderer[count];
            for (int i = 0; i < count; ++i)
            {
                radial[i] = Instantiate(sight, transform);
                radial[i].sharedMaterial = material;
            }
            destination = Instantiate(sight, transform);
            destination.loop = true;
            destination.positionCount = 12;
            destination.startWidth = destination.endWidth = .085f;
        }

        public void Destination(Vector3 point)
        {
            destination.enabled = true;
            for (int i = 0; i < destination.positionCount; ++i)
                destination.SetPosition(i, point + SentryController.RayDirection(i, destination.positionCount) * .81f);
        }

        public void HideDestination()
        {
            if (destination != null) destination.enabled = false;
        }

        public void Aim(bool charging, float progress, Vector3 start, Vector3 end)
        {
            if (radial != null)
            {
                for (int i = 0; i < radial.Length; ++i)
                {
                    var line = radial[i];
                    line.enabled = charging;
                    if (!charging) continue;
                    Vector3 origin = transform.position;
                    Vector3 axis = SentryController.RayDirection(i, radial.Length);
                    float length = Physics.Raycast(origin, axis, out var hit, beamLength,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.distance : beamLength;
                    line.startWidth = line.endWidth = .03f + .07f * progress;
                    line.SetPosition(0, origin);
                    line.SetPosition(1, origin + axis * length);
                }
                return;
            }
            if (secondEdge != null) secondEdge.enabled = false;
            sight.enabled = charging;
            if (charging)
            {
                sight.startWidth = 0.035f + progress * 0.105f;
                sight.endWidth = 0.025f + progress * 0.045f;
                // The beam sight converges onto the locked line while it charges.
                if (laser) sight.startWidth = sight.endWidth = .32f - progress * .23f;
                sight.SetPosition(0, start);
                sight.SetPosition(1, end);
            }
        }

        public void Recoil() => recoil = 0.13f;

        public void Collapse()
        {
            HideDestination();
            Aim(false, 0f, default, default);
            collapse = 0f;
        }

        private void Update()
        {
            if (hull == null)
            {
                return;
            }

            recoil = Mathf.Max(0f, recoil - Time.deltaTime);
            if (!anchored)
                hull.localPosition = Vector3.right * recoil + Vector3.up * (0.035f * Mathf.Sin(Time.time * 4f));
            if (collapse >= 0f)
            {
                collapse += Time.deltaTime;
                hull.localScale = initialScale * Mathf.Clamp01(1f - collapse / 0.2f);
            }
        }
    }
}

using UnityEngine;

namespace SphereCorridor.Corridor.Grid
{
    // Visuals are built once. No auxiliary collider may participate in combat or motion.
    internal sealed class MechanismView
    {
        private readonly Transform root, moving, track, status;
        private readonly Transform[] smoke;
        private readonly LineRenderer[] arcs;
        private readonly SegmentPlaceableDefinition asset;
        private readonly Material light;
        private readonly Vector3 scale;
        private readonly float x;

        public MechanismView(Transform owner, SegmentPlaceableDefinition item)
        {
            root = owner;
            asset = item;
            light = item.HazardSignal;
            x = item.FootprintLengthCells - 1;
            moving = Model();
            if (item.Device == Mechanism.Reflector) return;
            float width = item.FootprintWidthCells * 2f;
            Material accent = item.Device == Mechanism.Smoke ? item.Material : light;
            for (int i = -1; i <= 1; i += 2)
                Bar("Danger perimeter", new Vector3(x + i*.935f,.035f,0), new Vector3(.064f,.045f,width-.06f),accent);
            scale = new Vector3(.115f,.055f,width-.22f);
            status = Bar("Warning timer", new Vector3(x-.79f,.045f,0), scale, accent);
            switch (item.Device)
            {
                case Mechanism.HingedPlate:
                    track = new GameObject("Hinge").transform;
                    track.SetParent(root, false);
                    track.localPosition = Vector3.up * .21f;
                    moving.SetParent(track, false);
                    moving.localPosition = new Vector3(0, -.16f, -1);
                    for (int i = -1; i <= 1; i += 2)
                        Bar("Crush zone", new Vector3(0,.044f,1),new Vector3(.105f,.056f,2),light)
                            .localRotation = Quaternion.Euler(0, i*45,0);
                    break;
                case Mechanism.SlidingSaw:
                case Mechanism.Roller:
                    Bar("Rail", Vector3.up*.034f, new Vector3(.31f,.056f,5.78f), item.Material);
                    for (int i = -2; i <= 2; i++)
                        Bar("Track marker", new Vector3(0,.075f,i),new Vector3(.19f,.021f,.1f),light);
                    break;
                case Mechanism.RisingSaw:
                    Bar("Blade slot", Vector3.up*.03f, new Vector3(1.73f,.056f,.28f), item.Material);
                    break;
                case Mechanism.Spikes:
                    Bar("Spike plate", Vector3.up*.022f, new Vector3(1.59f,.04f,1.59f), item.Material);
                    break;
                case Mechanism.SwitchFence:
                case Mechanism.PulseFence:
                    moving.localPosition = new Vector3(x,0,-5.84f);
                    Model().localPosition = new Vector3(x,0,5.84f);
                    arcs = new LineRenderer[5];
                    for (int i = 0; i < arcs.Length; i++)
                    {
                        arcs[i] = Presentation.ShotTrace.Stroke(root, "Discharge");
                        arcs[i].positionCount = 25;
                        arcs[i].sharedMaterial = light;
                        arcs[i].startWidth = arcs[i].endWidth = .064f;
                    }
                    if (item.Device == Mechanism.SwitchFence)
                    {
                        track = Bar("Pressure switch", new Vector3(-2,.041f,0), new Vector3(1.98f,.078f,1.98f),item.Material);
                        for (int i = -1; i <= 1; i+=2)
                            Bar("Switch contact", new Vector3(-2,.091f,.4f*i),new Vector3(1.64f,.026f,.12f),light);
                        Bar("Circuit", new Vector3(0,.083f,0),new Vector3(3.92f,.021f,.087f),light);
                    }
                    break;
                case Mechanism.Smoke:
                    moving.localPosition = Vector3.back;
                    Model().localPosition = Vector3.forward;
                    smoke = new Transform[18];
                    for (int i=0; i<smoke.Length; i++) smoke[i] = Primitive(PrimitiveType.Sphere, "Vapour", light);
                    break;
            }
        }

        private Transform Model() => Object.Instantiate(asset.VisualModel, root, false).transform;

        private Transform Primitive(PrimitiveType shape, string name, Material material)
        {
            var obj = GameObject.CreatePrimitive(shape);
            obj.name = name;
            obj.transform.SetParent(root, false);
            var collider = obj.GetComponent<Collider>();
            collider.enabled = false;
            if (Application.isPlaying) Object.Destroy(collider);
            else Object.DestroyImmediate(collider);
            var mesh = obj.GetComponent<MeshRenderer>();
            mesh.sharedMaterial = material;
            mesh.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mesh.receiveShadows = false;
            return obj.transform;
        }

        private Transform Bar(string name, Vector3 point, Vector3 size, Material material)
        {
            var t = Primitive(PrimitiveType.Cube, name, material);
            t.localPosition = point;
            t.localScale = size;
            return t;
        }

        internal void Draw(MechanismCycle cycle, float age, bool charged, bool switched, bool animated, bool started)
        {
            if (asset.Device == Mechanism.Reflector) return;
            // The small resting mark and shrinking warning follow the original H1 cycle.
            if (asset.Device != Mechanism.SwitchFence)
                status.gameObject.SetActive(animated || (started && cycle.Warning));
            status.localScale = scale * (animated && !cycle.Warning ? .32f :
                animated && started ? 1f - .85f * cycle.Progress : 1f);
            switch (asset.Device)
            {
                case Mechanism.Spikes:
                    moving.localPosition = Vector3.up * (1.14f * cycle.Lift - 1.14f);
                    break;
                case Mechanism.HingedPlate:
                    track.localRotation = Quaternion.Euler(180f * Mathf.SmoothStep(0,1,cycle.Lift),0,0);
                    break;
                case Mechanism.RisingSaw:
                    moving.localPosition = Vector3.up * cycle.SawHeight;
                    moving.localRotation = Quaternion.Euler(90,0,0) * Quaternion.Euler(0,age*420,0);
                    break;
                case Mechanism.SlidingSaw:
                    moving.localPosition = new Vector3(0,.54f,cycle.TrackPosition);
                    moving.localRotation = Quaternion.Euler(0,age*380,0);
                    moving.gameObject.SetActive(cycle.Active);
                    break;
                case Mechanism.Roller:
                    moving.localPosition = new Vector3(0,.86f,cycle.TrackPosition);
                    moving.localRotation = Quaternion.Euler(cycle.TrackPosition/.86f*Mathf.Rad2Deg,0,0);
                    break;
                case Mechanism.PulseFence:
                case Mechanism.SwitchFence:
                    if (track != null)
                    {
                        status.gameObject.SetActive(!switched);
                        status.localScale = scale;
                        if (switched) track.localScale = new Vector3(.92f,.015f,.92f);
                    }
                    for (int i=0; i<arcs.Length; i++)
                    {
                        var arc = arcs[i];
                        arc.enabled = charged;
                        if (!charged) continue;
                        for (int j=0; j<25; ++j)
                            arc.SetPosition(j, new Vector3(x,.26f+i*.645f+.112f*Mathf.Sin(21*age+i+j*4.86f), (j-12)*.48f));
                    }
                    break;
                case Mechanism.Smoke:
                    for (int i=0; i<smoke.Length; ++i)
                    {
                        float t = Mathf.Repeat(age*.48f+i*.618f,1);
                        smoke[i].gameObject.SetActive(cycle.Active);
                        if (!cycle.Active) continue;
                        float size = (1.16f+.79f*t)*Mathf.Min(1,cycle.Lift*1.6f)*Mathf.Min(1,5*(1-t));
                        smoke[i].localScale = new Vector3(size,size*.89f,size);
                        smoke[i].localPosition = new Vector3(.38f*Mathf.Sin(i+age*1.6f),.28f+2.94f*t,
                            (i%5-2)*.632f+.18f*Mathf.Sin(age+i));
                    }
                    break;
            }
        }
    }
}

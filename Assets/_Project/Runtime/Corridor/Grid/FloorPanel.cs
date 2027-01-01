using Stat = SphereCorridor.Corridor.Generation.ElementParameter;
using SphereCorridor.Corridor.Generation;
using SphereCorridor.Presentation;
using UnityEngine;

namespace SphereCorridor.Corridor.Grid
{
    /// <summary>One instance per active cell. Never change the shared tile asset.</summary>
    public sealed class FloorPanel : MonoBehaviour
    {
        internal HazardIndicators Indicators { get; set; }
        private Collider support;
        private Mesh ownedMesh;
        private RoadShape shape;
        private float station;

        internal bool Contains(Vector3 local)
        {
            if (shape != null)
                local.z -= shape.Sample(station + local.x).Z - shape.Sample(station).Z;
            var size = support is BoxCollider box ? box.size : new Vector3(2f, 0f, 2f);
            return local.x >= -.5f * size.x && local.x < .5f * size.x &&
                local.z >= -.5f * size.z && local.z < .5f * size.z;
        }

        private void OnDestroy()
        {
            if (ownedMesh != null) Destroy(ownedMesh);
        }

        private AudioSource speaker;
        private Transform deck;
        private Transform symbol;
        private float activated;
        public FloorTileDefinition Tile { get; private set; }
        public ElementStats Stats { get; private set; }
        public float Duration => Stats?.Read(Stat.Duration, Tile.Seconds) ?? Tile.Seconds;
        public float Grip => Stats?.Read(Stat.Grip, Tile.Grip) ?? Tile.Grip;
        public float Damage => Stats?.Read(Stat.Damage, Tile.Damage) ?? Tile.Damage;
        public float SpeedFactor => Stats?.Read(Stat.SpeedFactor, Tile.SpeedFactor) ?? Tile.SpeedFactor;
        public float LaunchSpeed => Stats?.Read(Stat.LaunchSpeed, Tile.LaunchSpeed) ?? Tile.LaunchSpeed;
        public float SpeedGain => Stats?.Read(Stat.SpeedGain, Tile.SpeedGain) ?? Tile.SpeedGain;
        public float SoundRadius => Stats?.Read(Stat.SoundRadius, Tile.SoundRadius) ?? Tile.SoundRadius;
        public bool Armed { get; private set; }
        public bool Collapsed { get; private set; }

        internal void Build(FloorTileDefinition tile, Collider collider, Transform model, ElementStats stats = null,
            RoadShape curve = null, float at = 0f)
        {
            Tile = tile;
            Stats = stats;
            support = collider;
            deck = model;
            shape = curve;
            if (curve != null && collider is MeshCollider mesh) ownedMesh = mesh.sharedMesh;
            station = at;
            symbol = FloorMarking.Create(transform, tile, curve, at);
            if (tile.Cue != null)
            {
                speaker = gameObject.AddComponent<AudioSource>();
                speaker.playOnAwake = false;
                speaker.spatialBlend = 0f;
                speaker.volume = tile.CueVolume;
                speaker.clip = tile.Cue;
            }
            enabled = false;
        }

        private Transform player;
        internal void Bind(Combat.Health actor)
        {
            player = actor == null ? null : actor.transform;
            if (Tile.Effect == FloorEffect.Phase) enabled = player != null;
        }

        internal void RecoverPhase()
        {
            if (Tile.Effect != FloorEffect.Phase) return;
            Armed = Collapsed = false;
            support.enabled = true;
            deck.gameObject.SetActive(true);
            symbol.localScale = Vector3.one;
        }

        private MechanismCycle phase;
        public string Clock
        {
            get
            {
                if (!Armed) return null;
                if (Tile.Effect == FloorEffect.Fragile)
                    return Collapsed ? null : $"Cedimento fra {Mathf.Max(0, Duration - (Time.fixedTime - activated)):0.0} s";
                if (Tile.Effect != FloorEffect.Phase) return null;
                if (Collapsed) return phase.Active ? $"Ritorno fra {phase.Remaining:0.0} s" : "Ritorno sospeso";
                return $"Scomparsa fra {phase.Remaining + (phase.Warning ? 0f : Duration):0.0} s";
            }
        }

        private void StepPhase()
        {
            if (player == null) return;
            if (!Armed)
            {
                float distance = transform.position.x - player.position.x;
                if (distance > Tile.ActivationDistance || distance < -1f) return;
                Armed = true;
                activated = Time.fixedTime;
            }
            phase = new MechanismCycle(Time.fixedTime - activated, Duration, Tile.GapSeconds, Tile.SupportSeconds);
            bool gap = phase.Active;
            // Do not re-enable a solid slab through a falling vehicle.
            if (Collapsed && !gap)
            {
                var local = transform.InverseTransformPoint(player.position);
                if (local.y < .57f && local.y > -1.65f && Mathf.Abs(local.x) < 1.7f && Mathf.Abs(local.z) < 1.7f)
                    gap = true;
            }
            if (gap != Collapsed)
            {
                Collapsed = gap;
                support.enabled = !gap;
                deck.gameObject.SetActive(!gap);
            }
            symbol.localScale = Vector3.one * (gap ? .32f : phase.Warning ? (Indicators?.Animations != false ? 1f - .62f * phase.Progress : .7f) : 1f);
        }

        internal void Signal()
        {
            if (speaker != null) speaker.Play();
        }

        internal void Arm()
        {
            if (Armed || Tile.Effect != FloorEffect.Fragile) return;
            Armed = true;
            activated = Time.fixedTime;
            enabled = true;
        }

        private void FixedUpdate()
        {
            if (Tile.Effect == FloorEffect.Phase) { StepPhase(); return; }
            float elapsed = Time.fixedTime - activated;
            if (elapsed < Duration)
            {
                // A shrinking frame communicates time without flashing.
                symbol.localScale = Vector3.one * (Indicators?.Animations != false ? Mathf.Lerp(1f, .52f, elapsed / Duration) : .7f);
                return;
            }
            if (!Collapsed)
            {
                Collapsed = true;
                support.enabled = false;
                symbol.gameObject.SetActive(false);
            }
            float fall = elapsed - Duration;
            deck.localPosition = Vector3.down * (15f * fall * fall);
            if (fall < .6f) return;
            deck.gameObject.SetActive(false);
            enabled = false;
        }
    }
}

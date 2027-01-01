using SphereCorridor.Combat;
using SphereCorridor.Corridor.Generation;
using UnityEngine;
using Stat = SphereCorridor.Corridor.Generation.ElementParameter;

namespace SphereCorridor.Corridor.Grid
{
    /// <summary>A device is owned by a segment. Only the bound player can be a victim.</summary>
    public sealed class DeckMechanism : MonoBehaviour
    {
        internal HazardIndicators Indicators { get; set; }
        private Health player;
        private SphereCollider shell;
        private SegmentPlaceableDefinition definition;
        private MechanismView view;
        private float start, warning, active, rest, damage;
        private bool started, hit, delayClosure;
        private BoxCollider fence;
        private MechanismCycle phase;
        private float FieldX => HalfLength - 1f;
        public float HalfLength => definition.FootprintLengthCells;
        public float HalfWidth => definition.FootprintWidthCells;
        public bool IsField => definition.IsField;
        public bool Disabled { get; private set; }
        public string Id => definition.StableId;
        public Mechanism Kind => definition.Device;
        public bool Live => !Disabled && (IsField ? fence.enabled : phase.Active);

        public string Clock
        {
            get
            {
                if (!started || Disabled || !definition.TriggeredCycle || delayClosure) return null;
                if (phase.Warning) return $"Attivazione fra {phase.Remaining:0.0} s";
                if (phase.Active) return $"Fine fase attiva fra {phase.Remaining:0.0} s";
                return $"Attivazione fra {phase.Remaining + warning:0.0} s";
            }
        }

        public string Cue => Kind switch
        {
            Mechanism.Reflector => "RIFLETTORE   /   Interrompi il fuoco o spostati",
            Mechanism.Spikes => "PUNTE   /   Salta o cambia corsia",
            Mechanism.HingedPlate => "PIASTRA A LIBRO   /   Lascia entrambe le caselle",
            Mechanism.SwitchFence => "CAMPO ATTIVO   /   Passa sulla piastra al centro",
            Mechanism.PulseFence when !started => "CAMPO A TEMPO   /   Controlla gli emettitori",
            Mechanism.PulseFence when delayClosure => "CAMPO APERTO   /   Completa il passaggio",
            Mechanism.PulseFence => Live ? "CAMPO ATTIVO   /   Frena" :
                phase.Warning ? "CAMPO IN CHIUSURA   /   Frena" : "CAMPO APERTO",
            Mechanism.RisingSaw => "LAMA VERTICALE   /   Cambia corsia",
            Mechanism.SlidingSaw => "LAMA TRASVERSALE   /   Salta o aggira la guida",
            Mechanism.Roller => "RULLO   /   Libera la zona segnata",
            _ => "FUMO   /   Attenzione ai nemici dietro la nube"
        };

        internal void Bind(Health actor)
        {
            player = actor;
            shell = actor == null ? null : actor.GetComponent<SphereCollider>();
            enabled = shell != null && !Disabled && Kind != Mechanism.Reflector;
        }

        internal void Build(SegmentPlaceableDefinition item, ElementStats stats, Health actor)
        {
            definition = item;
            warning = stats?.Read(Stat.Warning, item.WarningSeconds) ?? item.WarningSeconds;
            active = stats?.Read(Stat.ClosedTime, item.ClosedSeconds) ?? item.ClosedSeconds;
            rest = stats?.Read(Stat.OpenTime, item.OpenSeconds) ?? item.OpenSeconds;
            damage = stats?.Read(Stat.Damage, item.HazardDamage) ?? item.HazardDamage;
            view = new MechanismView(transform, item);
            if (Kind == Mechanism.Reflector)
            {
                var box = gameObject.AddComponent<BoxCollider>();
                box.size = new Vector3(1.43f, 1.31f, 1.78f);
                box.center = Vector3.up * .655f;
                gameObject.AddComponent<ReturnSurface>().Configure(item.HazardSignal, item.ReturnShot);
            }
            if (IsField)
            {
                fence = gameObject.AddComponent<BoxCollider>();
                fence.size = new Vector3(.16f, 4f, HalfWidth * 2f);
                fence.center = new Vector3(FieldX, 2f, 0);
                fence.enabled = Kind == Mechanism.SwitchFence;
            }
            phase = new MechanismCycle(0, warning, active, rest);
            view.Draw(phase, 0, IsField && fence.enabled, false, Indicators?.Animations != false, started);
            Bind(actor);
        }

        internal void Recover(Vector3 position)
        {
            if (Disabled || Kind == Mechanism.Reflector || Mathf.Abs(position.x - transform.position.x) > HalfLength + 2f) return;
            started = hit = delayClosure = false;
            if (Kind == Mechanism.PulseFence) fence.enabled = false;
            phase = new MechanismCycle(0, warning, active, rest);
            view.Draw(phase, 0, IsField && fence.enabled, Disabled, Indicators?.Animations != false, started);
        }

        private void FixedUpdate()
        {
            if (player == null || player.IsDead || shell == null || !shell.enabled) return;
            Vector3 p = transform.InverseTransformPoint(shell.bounds.center);
            if (!started)
            {
                if (p.x < -definition.ActivationDistance || p.x > HalfLength + 1f) return;
                start = Time.fixedTime;
                started = true;
            }
            float age = Time.fixedTime - start;
            phase = new MechanismCycle(age, warning, active, rest);
            float radius = shell.bounds.extents.x;
            if (Kind == Mechanism.SwitchFence)
            {
                if (Mathf.Abs(p.x - FieldX) > 1.15f) hit = false;
            }
            else if (!phase.Active) hit = false;
            if (IsField) DriveField(p, radius);
            view.Draw(phase, age, IsField && fence.enabled, Disabled, Indicators?.Animations != false, started);
            if (Disabled || hit || player.HasSpawnProtection || Mathf.Abs(p.x) > HalfLength + radius + .2f) return;
            bool fatal = false;
            bool overlap;
            if (IsField)
            {
                overlap = fence.enabled && Mathf.Abs(p.x - FieldX) <= .93f;
            }
            else
            {
                if (!phase.Active || p.y < 0f) return;
                overlap = Touches(p, radius, out fatal);
            }
            if (!overlap) return;
            hit = true;
            if (fatal) player.ForceDeath(gameObject, CombatFaction.Environment, definition.HazardType);
            else player.ApplyDamage(new DamagePacket(damage, gameObject, CombatFaction.Environment,
                shell.bounds.center, Vector3.up, definition.HazardType, definition.HazardExtras));
        }

        private void DriveField(Vector3 p, float radius)
        {
            if (Kind == Mechanism.SwitchFence)
            {
                // Both centre lanes share a single recessed floor switch. Latch open until unload.
                if (Mathf.Abs(p.z) <= 1f && Mathf.Abs(p.x + 2f) <= 1f &&
                    p.y > 0 && p.y <= radius + .08f)
                {
                    Disabled = true;
                    fence.enabled = false;
                    enabled = false;
                }
                return;
            }
            if (!phase.Active) delayClosure = false;
            else if (!fence.enabled && Mathf.Abs(p.x - FieldX) < 1f) delayClosure = true;
            fence.enabled = phase.Active && !delayClosure;
        }

        private bool Touches(Vector3 p, float r, out bool fatal)
        {
            fatal = false;
            float z = phase.TrackPosition;
            switch (Kind)
            {
                case Mechanism.Spikes:
                    return phase.Lift > .1f && Mathf.Abs(p.x) < .7f + r && Mathf.Abs(p.z) < .7f + r &&
                        p.y - r < 1.13f * phase.Lift;
                case Mechanism.HingedPlate:
                    // The rear half is the hinge leaf. The landing half is crushed only on closing.
                    fatal = true;
                    return phase.Lift >= 1f && p.z >= 0f && p.z <= 2f &&
                        Mathf.Abs(p.x) <= .98f + r && p.y - r <= .35f;
                case Mechanism.RisingSaw:
                    return phase.Lift > .06f && Mathf.Abs(p.z) <= .1f + r &&
                        InDisc(p.x, p.y - phase.SawHeight, .77f + r);
                case Mechanism.SlidingSaw:
                    return Mathf.Abs(p.y - .54f) <= .1f + r && InDisc(p.x, p.z - z, .77f + r);
                case Mechanism.Roller:
                    fatal = true;
                    return (p - new Vector3(0, .86f, z)).sqrMagnitude <= (.86f + r) * (.86f + r);
                default: return false;
            }
        }

        private static bool InDisc(float u, float v, float radius) => u*u + v*v <= radius*radius;
    }
}

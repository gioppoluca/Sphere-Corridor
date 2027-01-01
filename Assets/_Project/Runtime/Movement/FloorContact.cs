using SphereCorridor.Combat;
using SphereCorridor.Corridor.Grid;
using UnityEngine;

namespace SphereCorridor.Movement
{
    /// <summary>Local to one motor. No trigger volumes, layer changes or shared timers.</summary>
    internal sealed class FloorContact
    {
        private readonly Health health;
        private FloorPanel current;
        private FloorPanel launchedFrom;
        private float brakeUntil;
        private float brakeFactor;
        private float noticeUntil;
        private float webStart, tighten, hold, nextWeb;
        public float LaunchImpulse { get; private set; }
        public float ForwardFactor => Time.time < brakeUntil ? brakeFactor : 1f;
        public float WebFactor => WebRestraint.Factor(Time.time - webStart, tighten, hold);

        public void Entangle(float seconds, float lockSeconds)
        {
            if (Time.time < nextWeb || seconds <= 0f || lockSeconds <= 0f) return;
            webStart = Time.time;
            tighten = seconds;
            hold = lockSeconds;
            // Do not refresh a restraint. Allow a full additional recovery window.
            nextWeb = webStart + tighten + 2f * hold;
        }

        public void CheckPadExit(Vector3 position)
        {
            if (launchedFrom != null && !launchedFrom.Contains(launchedFrom.transform.InverseTransformPoint(position)))
                launchedFrom = null;
        }
        private string notice;
        private float noiseUntil, noiseRadius;
        private Vector3 origin;

        public FloorContact(Health owner) => health = owner;
        public float Grip => current != null && current.Tile.Effect == FloorEffect.Slippery ? current.Grip : 1f;
        public float AlarmSeconds => Mathf.Max(0, noiseUntil - Time.time);
        public string Message => WebFactor <= 0f ? "RETE · BLOCCO" :
            WebFactor < 1f ? "RETE · RALLENTAMENTO" : Time.time < brakeUntil ? "FRENO MAGNETICO" :
            current != null && current.Tile.Effect == FloorEffect.Slippery ?
            "ADERENZA RIDOTTA" : Time.time < noticeUntil ? notice : string.Empty;
        public string Surface => current == null ? "standard / air" : current.Tile.StableId;

        public bool HeardAt(Vector3 position, out Vector3 source)
        {
            source = origin;
            Vector3 offset = position - source;
            return noiseUntil > Time.time && offset.x * offset.x + offset.z * offset.z <= noiseRadius * noiseRadius;
        }

        public void Reset()
        {
            current = launchedFrom = null;
            brakeUntil = nextWeb = tighten = hold = LaunchImpulse = 0f;
            noiseUntil = noticeUntil = 0f;
        }

        public void Step(FloorPanel panel, ref float speed, float maximum)
        {
            LaunchImpulse = 0f;
            if (panel == current) return;
            current = panel;
            if (current == null || health == null || health.IsDead) return;
            current.Signal();
            var tile = current.Tile;
            noticeUntil = Time.time + 1.15f;
            switch (tile.Effect)
            {
                case FloorEffect.Brake:
                    brakeFactor = current.SpeedFactor;
                    if (Time.time >= brakeUntil) speed *= brakeFactor;
                    brakeUntil = Time.time + current.Duration;
                    notice = string.Empty;
                    break;
                case FloorEffect.Launcher:
                    if (launchedFrom != current)
                    {
                        launchedFrom = current;
                        LaunchImpulse = current.LaunchSpeed;
                        notice = "LANCIO VERTICALE";
                    }
                    break;
                case FloorEffect.Electric:
                    var result = health.ApplyDamage(new DamagePacket(current.Damage, current.gameObject,
                        CombatFaction.Environment, current.transform.position, Vector3.up, tile.DamageType));
                    notice = result.Accepted ? "SCARICA ELETTRICA" : "SCARICA BLOCCATA";
                    break;
                case FloorEffect.Slippery:
                    notice = string.Empty;
                    break;
                case FloorEffect.Propulsion:
                    speed = Mathf.Min(maximum, Mathf.Max(0f, speed) + current.SpeedGain);
                    notice = "SPINTA IN AVANTI";
                    break;
                case FloorEffect.Phase:
                    notice = "PIATTAFORMA A TEMPO";
                    break;
                case FloorEffect.Fragile:
                    current.Arm();
                    notice = "PAVIMENTO IN CEDIMENTO";
                    break;
                case FloorEffect.Disruptor:
                    health.SuppressShield(current.Duration);
                    notice = string.Empty;
                    break;
                case FloorEffect.Alarm:
                    origin = current.transform.position;
                    noiseRadius = current.SoundRadius;
                    noiseUntil = Time.time + current.Duration;
                    notice = string.Empty;
                    break;
            }
        }
    }
}

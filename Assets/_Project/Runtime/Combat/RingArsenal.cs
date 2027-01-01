using System;
using UnityEngine;

namespace SphereCorridor.Combat
{
    // Clockwise in the XZ plane, starting at +X and turning towards +Z.
    public enum RingSocket { Front, FrontPort, Port, RearPort, Rear, RearStarboard, Starboard, FrontStarboard }
    public enum RingWeapon { Empty, Plasma, Laser, Wave, Missile }

    [Serializable]
    public struct RingEquipment
    {
        public RingWeapon front, frontPort, port, rearPort, rear, rearStarboard, starboard, frontStarboard;

        public RingWeapon At(RingSocket slot) => slot switch
        {
            RingSocket.Front => front, RingSocket.FrontPort => frontPort, RingSocket.Port => port,
            RingSocket.RearPort => rearPort, RingSocket.Rear => rear, RingSocket.RearStarboard => rearStarboard,
            RingSocket.Starboard => starboard, RingSocket.FrontStarboard => frontStarboard,
            _ => throw new ArgumentOutOfRangeException(nameof(slot))
        };
    }

    [CreateAssetMenu(menuName = "Sphere Corridor/Combat/Ring arsenal")]
    public sealed class RingArsenal : ScriptableObject
    {
        public const int Count = 8;
        [SerializeField] private WeaponDefinition plasma, laser, wave, missile;
        [SerializeField] private GameObject plasmaModule, laserModule, waveModule, missileModule;
        [SerializeField] private RingEquipment initial, demonstration;

        [SerializeField] private PulseLibrary pulses;
        public PulseLibrary Pulses => pulses;

        public RingEquipment Preset(bool demo) => demo ? demonstration : initial;
        public WeaponDefinition Gun(RingWeapon kind) => kind switch
        {
            RingWeapon.Plasma => plasma, RingWeapon.Laser => laser,
            RingWeapon.Wave => wave, RingWeapon.Missile => missile, _ => null
        };
        public GameObject Module(RingWeapon kind) => kind switch
        {
            RingWeapon.Plasma => plasmaModule, RingWeapon.Laser => laserModule,
            RingWeapon.Wave => waveModule, RingWeapon.Missile => missileModule, _ => null
        };

        private bool Allowed(RingWeapon kind) => kind == RingWeapon.Empty || Gun(kind) != null;

        public bool IsValid()
        {
            for (int i = 1; i <= 4; ++i)
            {
                var kind = (RingWeapon)i;
                var gun = Gun(kind);
                if (gun == null || !gun.IsValid(out _) || Module(kind) == null || gun.Tracer == null) return false;
            }
            for (int i = 0; i < Count; ++i)
            {
                var socket = (RingSocket)i;
                if (!Allowed(initial.At(socket)) || !Allowed(demonstration.At(socket))) return false;
            }
            return plasma.Pattern == ShotPattern.Direct && !plasma.IsBeam && laser.IsBeam &&
                wave.Pattern == ShotPattern.Wave && missile.Pattern == ShotPattern.Seeker &&
                missile.AcquisitionRange > 0 && missile.AcquisitionRange < float.PositiveInfinity &&
                missile.AcquisitionAngle > 0 &&
                missile.AcquisitionAngle < 90 && Gun(initial.front) != null && Gun(demonstration.front) != null;
        }
    }

    // One clock per physical port. Swapping hardware cannot bypass the previous cooldown.
    public struct RingTrigger
    {
        private float next, nextInBurst;
        private int remaining;
        private WeaponDefinition current;
        public void Cancel() { remaining = 0; current = null; }
        public bool Ready(WeaponDefinition gun, float time, bool pressed, bool held)
        {
            if (current != gun) { Cancel(); current = gun; }
            if (gun == null) return false;
            if (remaining > 0) return time >= nextInBurst;
            if (time < next || !(gun.FireMode == WeaponFireMode.Automatic ? held : pressed)) return false;
            if (gun.FireMode == WeaponFireMode.Burst) remaining = gun.BurstShotCount;
            return true;
        }

        public void Fired(WeaponDefinition gun, float time)
        {
            next = time + gun.FireInterval;
            if (remaining > 0 && --remaining > 0) nextInBurst = time + gun.BurstShotInterval;
        }
    }
}

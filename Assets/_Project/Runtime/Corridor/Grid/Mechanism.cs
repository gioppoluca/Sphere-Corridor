using System;

namespace SphereCorridor.Corridor.Grid
{
    [Serializable]
    public struct ReturnSettings
    {
        public float warning, speed, range;
        public bool Valid => warning >= .8f && warning <= 5 && speed >= 2 && speed <= 24 && range >= 2 && range <= 48;
        internal void Write(System.IO.BinaryWriter w) { w.Write(warning); w.Write(speed); w.Write(range); }
    }

    public enum Mechanism
    {
        None, Reflector, Spikes, HingedPlate, PulseFence, SwitchFence,
        RisingSaw, SlidingSaw, Roller, Smoke
    }

    // t=0 starts the warning. Only the active stroke can hit. A fence is live
    // through the active phase and opens for the whole rest interval.
    public readonly struct MechanismCycle
    {
        public readonly bool Warning, Active;
        public readonly float Progress, Remaining;
        public MechanismCycle(float age, float warning, float active, float rest)
        {
            if (!(warning > 0 && active > 0 && rest > 0)) throw new ArgumentOutOfRangeException();
            float t = Math.Max(0f, age) % (warning + active + rest);
            Warning = t < warning;
            Active = !Warning && t < warning + active;
            Progress = Warning ? t / warning : Active ? (t - warning) / active : (t - warning - active) / rest;
            Remaining = (1 - Progress) * (Warning ? warning : Active ? active : rest);
        }

        public float Lift => Active ? Math.Min(1f, 4f * Math.Min(Progress, 1f - Progress)) : 0f;
        public float Sweep => Active ? 1f - Math.Abs(2f * Progress - 1f) : 0f;
        public float TrackPosition => -2.04f + 4.08f * Sweep;
        public float SawHeight => -.8f + 1.53f * Lift;

        public static bool IsFence(Mechanism kind) => kind == Mechanism.PulseFence || kind == Mechanism.SwitchFence;
        public static int Lanes(Mechanism kind) => kind switch
        {
            Mechanism.HingedPlate or Mechanism.Smoke => 2,
            Mechanism.SlidingSaw or Mechanism.Roller => 3,
            Mechanism.PulseFence or Mechanism.SwitchFence => 6,
            _ => 1
        };
        public static int Columns(Mechanism kind) => kind == Mechanism.SwitchFence ? 3 : 1;
    }
}

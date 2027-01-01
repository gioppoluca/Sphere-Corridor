using System;

namespace SphereCorridor.Corridor
{
    public enum ArenaPhase { Approach, Locked, Cleared, Departed }

    /// <summary>Per-attempt bounds in world metres. The forward weapon always has room to fire.</summary>
    public sealed class ArenaState
    {
        public ArenaPhase Phase { get; private set; }
        public float EnterX { get; }
        public float EndX { get; }
        public float GuardianX => EndX - 4f;
        public float LimitX => GuardianX - 5f;
        public float Speed { get; }
        public bool InArena => Phase == ArenaPhase.Locked || Phase == ArenaPhase.Cleared;

        public ArenaState(float start, float end, float speed)
        {
            EnterX = start + 2f;
            EndX = end;
            Speed = speed;
            if (EnterX >= LimitX) throw new ArgumentOutOfRangeException(nameof(end));
            if (speed <= 0f) throw new ArgumentOutOfRangeException(nameof(speed));
        }

        public ArenaPhase Advance(float x, bool defeated)
        {
            if (Phase == ArenaPhase.Approach && x >= EnterX) Phase = ArenaPhase.Locked;
            else if (Phase == ArenaPhase.Locked && defeated) Phase = ArenaPhase.Cleared;
            else if (Phase == ArenaPhase.Cleared && x >= EndX) Phase = ArenaPhase.Departed;
            return Phase;
        }

        public float Target(float input, float deadZone)
        {
            if (deadZone >= 1f) return 0f;
            float magnitude = Math.Max(0f, Math.Min(1f, Math.Abs(input)) - deadZone);
            return Math.Sign(input) * Speed * magnitude / (1f - deadZone);
        }

        public float ClampX(float x) => !InArena ? x :
            Math.Max(EnterX, Phase == ArenaPhase.Locked ? Math.Min(LimitX, x) : x);

        public float LimitSpeed(float x, float speed, float dt)
        {
            if (!InArena || dt <= 0f) return speed;
            float next = x + speed * dt;
            float allowed = ClampX(next);
            return next == allowed ? speed : (allowed - x) / dt;
        }
    }
}

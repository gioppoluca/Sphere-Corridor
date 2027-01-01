using System;

namespace SphereCorridor.Enemies
{
    /// <summary>A new lock always starts a full warning. Cooldown survives loss of sight.</summary>
    public sealed class SentryCycle
    {
        private readonly float warning;
        private readonly float interval;
        private readonly int count;
        private readonly float spacing;
        private float remaining;
        private float elapsed;
        private float nextShot;

        public SentryCycle(float warningSeconds, float fireInterval, int shots = 1, float shotSpacing = 0f)
        {
            if (shots < 1) throw new ArgumentOutOfRangeException(nameof(shots));
            if (shots > 1 && shotSpacing <= 0f) throw new ArgumentOutOfRangeException(nameof(shotSpacing));
            warning = warningSeconds;
            interval = fireInterval;
            count = shots;
            spacing = shotSpacing;
        }

        public bool Charging { get; private set; }
        public int PendingShots { get; private set; }
        public bool Locked => Charging || PendingShots > 0;
        public float Progress => PendingShots > 0 ? 1f : Math.Min(1f, elapsed / warning);
        public bool CoolingDown => remaining > warning;

        public bool Step(float delta, bool canTarget)
        {
            remaining = Math.Max(0f, remaining - delta);
            // The interval is measured from the last emitted bolt, including an interrupted salvo.
            if (PendingShots > 0 && canTarget)
            {
                nextShot -= delta;
                if (nextShot > .000001f) return false;
                PendingShots--;
                nextShot = spacing;
                remaining = interval;
                return true;
            }

            if (!canTarget || CoolingDown)
            {
                PendingShots = 0;
                Charging = false;
                elapsed = 0f;
                return false;
            }

            if (!Charging)
            {
                Charging = true;
                return false;
            }

            elapsed += delta;
            if (elapsed < warning || remaining > 0f)
            {
                return false;
            }

            PendingShots = count - 1;
            nextShot = spacing;
            remaining = interval;
            Charging = false;
            elapsed = 0f;
            return true;
        }
    }
}

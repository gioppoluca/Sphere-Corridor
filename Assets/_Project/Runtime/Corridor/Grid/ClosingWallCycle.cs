using System;

namespace SphereCorridor.Corridor.Grid
{
    public enum ClosingWallPhase { Ready, Warning, Closing, Holding, Opening, Spent }

    /// <summary>One clock for both moving walls. Each encounter is armed only once.</summary>
    public sealed class ClosingWallCycle
    {
        private readonly ClosingWallSettings settings;
        private float time;
        private float returnFrom;

        public ClosingWallCycle(ClosingWallSettings settings)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public ClosingWallPhase Phase { get; private set; }
        public float WarningLeft => Phase == ClosingWallPhase.Warning ? settings.WarningSeconds - time : 0f;
        public float Remaining => Phase switch
        {
            ClosingWallPhase.Warning => WarningLeft,
            ClosingWallPhase.Closing => settings.TravelSeconds - time,
            ClosingWallPhase.Holding => settings.HoldSeconds - time,
            ClosingWallPhase.Opening => returnFrom * settings.TravelSeconds - time,
            _ => 0
        };
        public float Extension { get; private set; }
        public bool Hit { get; private set; }
        public bool Dangerous => Phase == ClosingWallPhase.Closing || Phase == ClosingWallPhase.Holding;

        public void Step(float delta, bool approaching)
        {
            if (delta <= 0f || Phase == ClosingWallPhase.Spent) return;
            if (Phase == ClosingWallPhase.Ready)
            {
                if (approaching) Phase = ClosingWallPhase.Warning;
                return;
            }

            time += delta;
            switch (Phase)
            {
                case ClosingWallPhase.Warning:
                    if (time >= settings.WarningSeconds) Enter(ClosingWallPhase.Closing);
                    break;
                case ClosingWallPhase.Closing:
                    Extension = Math.Min(1f, time / settings.TravelSeconds);
                    if (Extension >= 1f) CompleteStroke();
                    break;
                case ClosingWallPhase.Holding:
                    if (time >= settings.HoldSeconds) Release();
                    break;
                case ClosingWallPhase.Opening:
                    Extension = Math.Max(0f, returnFrom - time / settings.TravelSeconds);
                    if (Extension <= 0f) Enter(ClosingWallPhase.Spent);
                    break;
            }
        }

        public bool TryImpact()
        {
            if (Hit || Phase != ClosingWallPhase.Closing || Extension <= 0f) return false;
            Hit = true;
            return true;
        }

        // Detect entrapment before the physics solver can eject the body. The ring
        // alone cannot cause a crush. A sphere in front of a closed face can safely wait.
        public bool TrapsSphere(float longitudinal, float height, float lateral, float radius,
            float halfLength, float wallHeight, float halfSpan)
        {
            if (!Dangerous || radius <= 0f || halfSpan < 0f || Math.Abs(longitudinal) > halfLength ||
                height < 0f || height > wallHeight) return false;
            return halfSpan <= radius && Math.Abs(lateral) <= radius;
        }

        internal void CompleteStroke()
        {
            if (Phase != ClosingWallPhase.Closing) return;
            Extension = 1f;
            Enter(ClosingWallPhase.Holding);
        }

        public void Release()
        {
            if (!Dangerous && Phase != ClosingWallPhase.Warning) return;
            returnFrom = Extension;
            Enter(returnFrom > 0f ? ClosingWallPhase.Opening : ClosingWallPhase.Spent);
        }

        private void Enter(ClosingWallPhase next)
        {
            Phase = next;
            time = 0f;
        }
    }
}

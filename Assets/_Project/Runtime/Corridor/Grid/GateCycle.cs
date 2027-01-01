using System;

namespace SphereCorridor.Corridor.Grid
{
    /// <summary>One clock per gate. A blocked passage always gets a fresh warning before closure.</summary>
    public sealed class GateCycle
    {
        private readonly float closed;
        private readonly float travel;
        private readonly float warnAt;
        private readonly float riseAt;
        private float time;

        public GateCycle(float closedSeconds, float travelSeconds, float openSeconds, float warningSeconds)
        {
            closed = closedSeconds;
            travel = travelSeconds;
            warnAt = closed + travel + openSeconds;
            riseAt = warnAt + warningSeconds;
        }

        public bool Warning => time >= warnAt && time < riseAt;
        public bool Closing => time >= riseAt;
        public bool Opening => time >= closed && time < closed + travel;
        public bool Closed => time < closed;
        public float Remaining => Closed ? closed - time : Opening ? closed + travel - time :
            Closing ? riseAt + travel - time : riseAt - time;

        public bool CheckPassage => time >= warnAt;
        public float OpenFraction => time <= closed ? 0f :
            time < closed + travel ? (time - closed) / travel :
            time <= riseAt ? 1f : Math.Max(0f, 1f - (time - riseAt) / travel);

        public int SignalCount => time < closed ? 3 :
            time < closed + travel ? 3 - (int)(OpenFraction * 3f) :
            time < warnAt ? 0 :
            time < riseAt ? Math.Min(3, 1 + (int)(3f * (time - warnAt) / (riseAt - warnAt))) : 3;

        public void Step(float delta, bool occupied)
        {
            if (occupied && CheckPassage)
            {
                if (time <= riseAt)
                {
                    time = warnAt;
                    return;
                }

                // Reverse from the current height when an actor enters during the rise.
                time = closed + travel * OpenFraction;
            }

            time += delta;
            if (time >= riseAt + travel)
            {
                time = 0f;
            }
        }
    }
}

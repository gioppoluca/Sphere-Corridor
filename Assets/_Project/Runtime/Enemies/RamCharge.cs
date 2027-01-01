using UnityEngine;

namespace SphereCorridor.Enemies
{
    /// <summary>Attempt budget belongs to the individual unit. A cancelled warning costs nothing.</summary>
    public sealed class RamCharge
    {
        private readonly float warning, speed, recovery;
        private float time;
        public int Limit { get; }
        public int Used { get; private set; }
        public float RecoveryLeft { get; private set; }
        public bool Ready => !Active && RecoveryLeft <= 0f && Used < Limit;
        public bool Active { get; private set; }
        public bool Moving { get; private set; }
        public Vector3 End { get; private set; }
        public float Progress => Mathf.Clamp01(1f - time / warning);

        public RamCharge(float warning, float speed, int attempts, float recovery)
        {
            this.warning = warning;
            this.speed = speed;
            Limit = attempts;
            this.recovery = recovery;
        }

        public void Begin(Vector3 end)
        {
            if (!Ready) return;
            End = end;
            Active = true;
            time = warning;
        }

        public Vector3 Step(Vector3 from, float dt)
        {
            if (!Active || dt <= 0f) return from;
            if (!Moving)
            {
                time = Mathf.Max(0f, time - dt);
                if (time > 0f) return from;
                Moving = true;
                Used++;
                return from;
            }
            return Vector3.MoveTowards(from, End, speed * dt);
        }

        public void Recover(float dt) => RecoveryLeft = Mathf.Max(0f, RecoveryLeft - dt);

        public void Cancel()
        {
            if (Moving) RecoveryLeft = recovery;
            Active = Moving = false;
            time = 0f;
        }
    }
}

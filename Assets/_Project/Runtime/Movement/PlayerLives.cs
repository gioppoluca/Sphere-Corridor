using System;

namespace SphereCorridor.Movement
{
    /// <summary>The active life is included. Only a successful recovery re-arms loss.</summary>
    public sealed class PlayerLives
    {
        public int Remaining { get; private set; }
        public bool Pending { get; private set; }
        public bool Defeated => Remaining == 0;

        public PlayerLives(int count)
        {
            if (count < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(count));
            }
            Remaining = count;
        }

        public bool TryAdd(int count)
        {
            if (Pending || Defeated || count < 1 || count > int.MaxValue - Remaining) return false;
            Remaining += count;
            return true;
        }

        public bool TryLose()
        {
            if (Pending || Defeated)
            {
                return false;
            }
            Remaining--;
            Pending = Remaining > 0;
            return true;
        }

        public void CompleteRespawn() => Pending = false;
    }
}

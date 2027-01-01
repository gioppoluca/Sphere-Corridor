using UnityEngine;

namespace SphereCorridor.Enemies
{
    [Unity.Behavior.BlackboardEnum]
    public enum HuntPhase { Patrol, Investigate, Alert, Pursue, Search, Return, Pending, Charge, Recover, InspectReport }

    /// <summary>Perception only. Priority and decision belong to the Behavior graph.</summary>
    public sealed class HunterCycle
    {
        private readonly float alert, memory;
        private float seenFor;
        public float Recall { get; private set; }
        public bool Confirmed { get; private set; }
        public Vector3 LastSeen { get; private set; }
        public HunterCycle(float alert, float memory)
        {
            this.alert = alert;
            this.memory = memory;
        }

        public void Reset()
        {
            seenFor = Recall = 0f;
            Confirmed = false;
            LastSeen = default;
        }

        public void Observe(float dt, bool visible, Vector3 position)
        {
            seenFor = visible ? seenFor + dt : 0f;
            Confirmed = visible && seenFor >= alert;
            Recall = visible ? memory : Mathf.Max(0f, Recall - dt);
            if (visible) LastSeen = position;
        }
    }
}

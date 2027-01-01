using System;
using Unity.Behavior;
using UnityEngine;

namespace SphereCorridor.Enemies
{
    /// <summary>Shared sentry and Tracker senses. The graph selects one intention per physics sample.</summary>
    public sealed class TrackerBrain
    {
        private readonly BehaviorGraphAgent agent;
        private readonly BehaviorGraph template;
        private readonly HunterCycle senses;
        private BehaviorGraph graph;
        private BlackboardVariable<bool> resting, returning, confirmed, sight, remembered, alarm;
        private BlackboardVariable<HuntPhase> decision;
        private BlackboardVariable<bool> ram, recovering, report;
        public HuntPhase Phase { get; private set; }
        public Vector3 Target { get; private set; }
        public float Remaining => senses.Recall;
        public bool CanAim => Phase == HuntPhase.Pursue && confirmed.Value && !returning.Value;

        public TrackerBrain(GameObject owner, SentryDefinition definition, float alert, float memory)
        {
            senses = new HunterCycle(alert, memory);
            template = definition.HuntGraph;
            if (template == null) throw new InvalidOperationException("TrackerPatrol requires TrackerBehavior.");
            // Assign before Awake, including when a pooled segment is currently inactive.
            var host = new GameObject(definition.Style == PatrolStyle.Hunt ? "Tracker Decisions" : "Sentry Decisions");
            host.SetActive(false);
            host.transform.SetParent(owner.transform, false);
            agent = host.AddComponent<BehaviorGraphAgent>();
            agent.enabled = false; // No automatic per-render Update in addition to the physics step.
            agent.Graph = template;
            host.SetActive(true);
        }

        private BlackboardVariable<T> Bind<T>(string name)
        {
            if (agent.GetVariable<T>(name, out var variable)) return variable;
            throw new InvalidOperationException($"TrackerBehavior requires {name} ({typeof(T).Name}).");
        }

        private void Connect()
        {
            if (agent.Graph == template) agent.Init();
            if (agent.Graph == null || agent.Graph == template)
                throw new InvalidOperationException("TrackerBehavior was not instantiated. Validate the graph in Unity.");
            resting = Bind<bool>("AtRest");
            returning = Bind<bool>("ReturnRequired");
            recovering = Bind<bool>("Recovering");
            report = Bind<bool>("AllyReport");
            ram = Bind<bool>("RamReady");
            confirmed = Bind<bool>("Confirmed");
            sight = Bind<bool>("Visible");
            remembered = Bind<bool>("LastSeen");
            alarm = Bind<bool>("Alarm");
            decision = Bind<HuntPhase>("Decision");
            graph = agent.Graph;
        }

        public void Reset()
        {
            senses.Reset();
            Phase = HuntPhase.Patrol;
            Target = default;
            if (graph == null) return;
            graph.End();
            resting.Value = true;
            returning.Value = recovering.Value = report.Value = ram.Value = confirmed.Value = sight.Value = remembered.Value = alarm.Value = false;
            decision.Value = Phase;
        }

        public void Step(float dt, bool visible, Vector3 player, bool heard, Vector3 sound, bool home,
            bool canRam = false, bool pause = false, bool reported = false, Vector3 contact = default)
        {
            if (graph == null) Connect();
            senses.Observe(dt, visible, player);
            // Returning units may reacquire. The segment owns the lifetime of a live pursuit.
            recovering.Value = pause;
            report.Value = reported;
            bool quiet = !visible && !heard && !reported && senses.Recall <= 0f;
            resting.Value = quiet && (home || Phase == HuntPhase.Patrol);
            returning.Value = quiet && !resting.Value;
            confirmed.Value = senses.Confirmed;
            ram.Value = canRam && senses.Confirmed;
            sight.Value = visible;
            remembered.Value = senses.Recall > 0f;
            alarm.Value = heard;
            decision.Value = HuntPhase.Pending;

            // Immediate leaves only. A failed selector branch can require another Tick.
            // Never advance clocks twice or leave a stale firing decision in force.
            graph.Restart();
            for (int i = 0; i < 10 && decision.Value == HuntPhase.Pending && graph.IsRunning; ++i)
                graph.Tick();
            if (decision.Value == HuntPhase.Pending)
                throw new InvalidOperationException("TrackerBehavior did not select a response. Check Try In Order.");

            Phase = decision.Value;
            if (Phase == HuntPhase.Patrol || Phase == HuntPhase.Return || Phase == HuntPhase.Recover) Target = default;
            else if (Phase == HuntPhase.InspectReport) Target = contact;
            else if (Phase == HuntPhase.Investigate) Target = sound;
            else Target = senses.LastSeen;
        }
    }
}

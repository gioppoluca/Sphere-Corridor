using System.Collections.Generic;
using IngameDebugConsole;
using SphereCorridor.Combat;
using SphereCorridor.Corridor;
using SphereCorridor.Movement;
using UnityEngine;

namespace SphereCorridor.Diagnostics
{
    /// <summary>References supplied on the processed scene copy, never found globally at runtime.</summary>
    public sealed class ConsoleScene : MonoBehaviour
    {
        [SerializeField] private CorridorSegmentStreamer corridor;
        [SerializeField] private PlayerMovementMotor player;
        [SerializeField] private Behaviour[] pauseTargets;

        private readonly List<Behaviour> toRestore = new List<Behaviour>();
        private DevelopmentConsole owner;
        private bool suspended;
        private bool resumeInput;

        public CorridorSegmentStreamer Corridor => corridor;
        public PlayerMovementMotor Player => player;
        public PlayerInputReader Input { get; private set; }
        public PlayerWeaponController Weapon { get; private set; }
        public Health Health { get; private set; }

        public void Configure(PlayerMovementMotor motor, CorridorSegmentStreamer streamer, params Behaviour[] targets)
        {
            player = motor;
            corridor = streamer;
            pauseTargets = targets;
        }

        private void Start()
        {
            if (player != null)
            {
                Input = player.GetComponent<PlayerInputReader>();
                Weapon = player.GetComponent<PlayerWeaponController>();
                Health = player.GetComponent<Health>();
            }

            DebugLogManager manager = DebugLogManager.Instance;
            if (manager != null && manager.TryGetComponent(out owner))
            {
                owner.Attach(this);
            }
        }

        private void OnDestroy()
        {
            if (owner != null)
            {
                owner.Detach(this);
            }
        }

        internal bool StreamingEnabled => corridor != null &&
            (corridor.isActiveAndEnabled || toRestore.Contains(corridor));

        internal void Suspend()
        {
            if (suspended)
            {
                return;
            }
            suspended = true;
            resumeInput = Input != null && !Input.IsSuspended;
            if (resumeInput)
            {
                Input.SetSuspended(true);
            }
            if (player != null)
            {
                player.ClearBufferedJump();
            }

            // IMGUI, automatic weapons and camera smoothing still run with timeScale zero.
            foreach (Behaviour target in pauseTargets)
            {
                if (target != null && target.enabled)
                {
                    toRestore.Add(target);
                    target.enabled = false;
                }
            }
        }

        internal void Resume()
        {
            if (!suspended)
            {
                return;
            }
            suspended = false;
            foreach (Behaviour target in toRestore)
            {
                if (target != null)
                {
                    target.enabled = true;
                }
            }
            toRestore.Clear();
            if (resumeInput && Input != null)
            {
                Input.SetSuspended(false);
            }
        }
    }
}

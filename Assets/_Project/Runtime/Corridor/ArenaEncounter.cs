using Stat = SphereCorridor.Corridor.Generation.ElementParameter;
using SphereCorridor.CameraSystem;
using SphereCorridor.Combat;
using SphereCorridor.Corridor.Generation;
using SphereCorridor.Enemies;
using SphereCorridor.Movement;
using UnityEngine;

namespace SphereCorridor.Corridor
{
    /// <summary>A streamed segment owns the whole encounter. The session owns only the active reference.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class ArenaEncounter : MonoBehaviour
    {
        private ArenaSettings settings;
        private CorridorSegmentStreamer course;
        private OverheadFollowCamera view;
        private PlayerMovementMotor motor;
        private MovementLabRespawner recovery;
        private PlayerRearBoundary rear;
        private Rigidbody body;
        private Health player;
        private Health guardian;
        private SentryDrone drone;
        private GameObject front;
        private GameObject marker;
        private bool defeated;

        public ArenaState State { get; private set; }
        public bool Final { get; private set; }
        public int Sequence { get; private set; }
        public float Integrity => defeated || guardian == null ? 0f : guardian.CurrentHealth;
        private GuardianPlan guardianPlan;
        public ElementStats Stats => guardianPlan.Stats;
        public float Maximum => Stats[Stat.Integrity];
        public string EnemyCue => drone == null ? null : drone.Cue;
        public bool Charging => drone != null && drone.Charging;
        public bool SecondPhase => drone != null && drone.SecondPhase;
        public string Title => (Final ? "FINAL GUARDIAN" : "MID GUARDIAN") +
            (guardianPlan == null ? "" : " · " + guardianPlan.Hull.StableId.ToUpperInvariant()) + (SecondPhase ? " · II" : "");

        internal void Bind(CorridorSegmentStreamer stream, CorridorSegmentInstance slot,
            Transform target, OverheadFollowCamera cameraController)
        {
            course = stream;
            settings = stream.RunDefinition.Arena;
            Sequence = slot.SequenceNumber;
            Final = stream.Route.NodeAt(Sequence).Kind == LevelNodeKind.FinalArena;
            guardianPlan = Final ? stream.FinalGuardian : stream.MidGuardian;
            State = new ArenaState(slot.StartX, slot.EndX, settings.MovementSpeed);
            view = cameraController;
            motor = target.GetComponent<PlayerMovementMotor>();
            rear = target.GetComponent<PlayerRearBoundary>();
            recovery = target.GetComponent<MovementLabRespawner>();
            player = target.GetComponent<Health>();
            body = target.GetComponent<Rigidbody>();
            marker = Stripe("Arena Threshold", slot.StartX, false);
        }

        private void FixedUpdate()
        {
            if (State == null || recovery.ShowingResult || player.IsDead) return;
            ArenaPhase before = State.Phase;
            ArenaPhase now = State.Advance(body.position.x, defeated);
            if (before == now) return;

            if (now == ArenaPhase.Locked)
            {
                recovery.ClearEncounterShots();
                course.ActiveArena = this;
                rear.ArenaActive = true;
                motor.Arena = State;
                view.FrameArena(transform.position.x);
                marker.SetActive(false);
                Stripe("Entry Lock", State.EnterX - 1.7f, true);
                front = Stripe("Exit Lock", State.EndX - .3f, true);
                marker = Stripe("Guardian Perimeter", State.LimitX, false);
                SpawnGuardian();
            }
            else if (now == ArenaPhase.Cleared)
            {
                // Wait until the killing projectile has returned to its pool.
                recovery.ClearEncounterShots();
                front.SetActive(false);
                marker.SetActive(false);
                view.LeaveArena();
            }
            else if (now == ArenaPhase.Departed)
            {
                motor.Arena = null;
                rear.ArenaActive = false;
                course.ActiveArena = null;
                enabled = false;
            }
        }

        // The entire deck is reserved. Keep the death location where possible and leave room for the ring.
        internal Vector3 RecoveryPoint(Vector3 from, float height) =>
            new Vector3(State.ClampX(Mathf.Min(from.x, State.EndX - 1.5f)),
                height, Mathf.Clamp(from.z, -4.5f, 4.5f));

        private void SpawnGuardian()
        {
            var root = new GameObject(Final ? "Final Guardian" : "Mid Guardian");
            root.transform.SetParent(transform, false);
            root.transform.position = new Vector3(State.GuardianX, .88f, 0f);
            var shape = root.AddComponent<BoxCollider>();
            shape.size = guardianPlan.Hull.LocalScale * settings.ModelScale;
            var hull = Instantiate(guardianPlan.Hull.VisualModel, root.transform, false).transform;
            hull.localScale *= settings.ModelScale;
            guardian = root.AddComponent<Health>();
            guardian.Configure(settings.Guardian(Final), maximum: Maximum);
            drone = root.AddComponent<SentryDrone>();
            drone.Configure(guardianPlan.Patrol, guardian, hull, State.EnterX - .5f, shape.size.x * .5f + .05f,
                reward: guardianPlan.Reward, rewardId: Stats.Id, stats: Stats);
            drone.Bind(player, view.GetComponent<Camera>());
            guardian.Died += OnDefeated;
        }

        private void OnDefeated(DamagePacket hit) => defeated = true;

        private GameObject Stripe(string label, float x, bool gate)
        {
            var root = new GameObject(label);
            root.transform.SetParent(transform, false);
            root.transform.position = new Vector3(x, .05f, 0f);
            if (gate)
            {
                // Solid to outside fire as well as the vehicle, even during jumps.
                var barrier = root.AddComponent<BoxCollider>();
                barrier.center = Vector3.up * 3f;
                barrier.size = new Vector3(.16f, 8f, 12.5f);
            }
            var line = root.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.sharedMaterial = settings.Patrol.WarningMaterial;
            line.startWidth = line.endWidth = .12f;
            line.positionCount = gate ? 4 : 2;
            line.SetPosition(0, Vector3.back * 5.85f);
            line.SetPosition(1, Vector3.forward * 5.85f);
            if (gate)
            {
                line.SetPosition(2, new Vector3(0f, 2.5f, 5.85f));
                line.SetPosition(3, new Vector3(0f, 2.5f, -5.85f));
                line.loop = true;
            }
            return root;
        }
    }
}

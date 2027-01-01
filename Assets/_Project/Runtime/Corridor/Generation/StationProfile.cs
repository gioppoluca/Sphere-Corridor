using System;
using SphereCorridor.Combat;
using UnityEngine;

namespace SphereCorridor.Corridor.Generation
{
    public enum StationKind { None, Fixed, Rail }
    public enum StationState { Ready, Aligning, Covered, Exposed, Releasing, Closed }
    public enum StationExit { None, Disengaged, EndOfTravel, Neutralised, Escaped, Interrupted }

    [Serializable]
    public sealed class StationProfile
    {
        [SerializeField, Min(1)] private int fixedFrom = 18;
        [SerializeField, Min(1)] private int railFrom = 24;
        [SerializeField, Range(0, 100)] private int railPercent = 50;
        [SerializeField, Range(0f, 1f)] private float approachWarning = .62f;
        public float ApproachWarning => approachWarning;
        [SerializeField, Min(1)] private float holdSeconds = 4.4f;
        [SerializeField, Min(1)] private float travelSeconds = 3.8f;
        [SerializeField, Range(0f, 1f)] private float exitProtection = .45f;
        [SerializeField] private GameObject fixedModel;
        [SerializeField] private GameObject railModel;
        [SerializeField] private GameObject emitter;
        [SerializeField] private WeaponDefinition weapon;

        public GameObject Base(StationKind kind) => kind == StationKind.Rail ? railModel : fixedModel;
        public GameObject Emitter => emitter;
        public WeaponDefinition Weapon => weapon;
        public float Grace => exitProtection;
        public float Duration(StationKind kind) => kind == StationKind.Rail ? travelSeconds : holdSeconds;
        public StationKind Select(int level, int roll) => level < fixedFrom ? StationKind.None :
            level >= railFrom && roll < railPercent ? StationKind.Rail : StationKind.Fixed;

        private static bool Visual(GameObject model) => model != null &&
            model.GetComponentInChildren<Collider>(true) == null && model.GetComponentInChildren<Rigidbody>(true) == null;
        public bool IsValid => fixedFrom > 0 && railFrom >= fixedFrom && railPercent >= 0 && railPercent <= 100 &&
            approachWarning >= 0 && approachWarning <= 1 && holdSeconds >= 1 && travelSeconds >= 1 && exitProtection >= 0 && exitProtection <= 1 &&
            Visual(fixedModel) && Visual(railModel) && Visual(emitter) && weapon != null && weapon.IsValid(out _) &&
            weapon.IsBeam && weapon.FireMode == WeaponFireMode.Automatic && weapon.BeamRange >= 14f;

        internal void Write(System.IO.BinaryWriter w)
        {
            w.Write(fixedFrom); w.Write(railFrom); w.Write(railPercent);
            w.Write(approachWarning); w.Write(holdSeconds); w.Write(travelSeconds); w.Write(exitProtection);
            LevelFingerprint.Weapon(w, weapon);
        }
    }

    /// <summary>One opportunity per port. Time starts when alignment completes.</summary>
    public sealed class StationCycle
    {
        public const float RailLength = 1.2f;
        public StationState State { get; private set; }
        public StationExit Result { get; private set; }
        public StationKind Kind { get; }
        public float Duration { get; }
        public float Left { get; private set; }
        public bool Attached => State != StationState.Ready && State != StationState.Closed;
        public bool CanShoot => State == StationState.Exposed;
        public float Offset => Kind == StationKind.Fixed ? 0f : RailLength * (.5f - Left / Duration);
        public float MetresLeft => Kind == StationKind.Rail ? RailLength * Left / Duration : 0f;

        public StationCycle(StationKind kind, StationProfile profile)
        {
            if (kind == StationKind.None) throw new ArgumentOutOfRangeException(nameof(kind));
            Kind = kind;
            Duration = Left = profile.Duration(kind);
        }

        public static bool InSocket(float x, float inward, bool grounded) =>
            grounded && x >= -3f && x <= .65f && inward >= .45f && inward <= 2.45f;

        public bool Attach()
        {
            if (State != StationState.Ready) return false;
            State = StationState.Aligning;
            return true;
        }

        public void Step(float dt, bool aligned, bool fire, bool release, bool dead, bool departed)
        {
            if (!Attached || State == StationState.Releasing) return;
            if (dead || departed || release)
            {
                Result = dead ? StationExit.Neutralised : departed ? StationExit.Escaped : StationExit.Disengaged;
                State = StationState.Releasing;
                return;
            }
            if (State == StationState.Aligning)
            {
                if (!aligned) return;
            }
            else Left = Mathf.Max(0, Left - dt);
            if (Left <= 0f)
            {
                Result = StationExit.EndOfTravel;
                State = StationState.Releasing;
            }
            else State = fire ? StationState.Exposed : StationState.Covered;
        }

        public void Missed(bool destroyed)
        {
            if (State != StationState.Ready) return;
            Result = destroyed ? StationExit.Neutralised : StationExit.Escaped;
            State = StationState.Closed;
        }

        public void Close()
        {
            if (Result == StationExit.None) Result = StationExit.Interrupted;
            State = StationState.Closed;
        }
    }
}

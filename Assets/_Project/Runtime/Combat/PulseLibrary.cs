using System;
using UnityEngine;

namespace SphereCorridor.Combat
{
    public enum PulseKind { None, Sonic, Bolt }

    [Serializable]
    public struct PulseTier
    {
        [Range(.03f, .5f)] public float width;
        [Range(.4f, 5f)] public float length;
        [Range(1, 24)] public int sparks;
        public bool Valid => width >= .03f && width <= .5f && length >= .4f && length <= 5f &&
            sparks >= 1 && sparks <= 24;
    }

    // Value copy at launch. Tuning the next shot cannot change one already in flight.
    public readonly struct Pulse
    {
        public readonly PulseKind Kind;
        public readonly int Power;
        public readonly float Speed, Radius, Spacing;
        public readonly PulseTier Tier;
        public readonly Material Light;
        public readonly Color Tint;

        public bool Active => Kind != PulseKind.None;
        public int Rings => Kind == PulseKind.Sonic ? Power : 0;
        public float FlightTime(float speed, float time) => Active ? speed * time / Speed : time;

        internal Pulse(PulseKind kind, int power, float speed, float radius, float spacing,
            PulseTier tier, Material light, Color tint)
        {
            Kind = kind;
            Power = power;
            Speed = speed;
            Radius = radius;
            Spacing = spacing;
            Tier = tier;
            Light = light;
            Tint = tint;
        }
    }

    [CreateAssetMenu(menuName = "Sphere Corridor/Combat/Pulse library")]
    public sealed class PulseLibrary : ScriptableObject
    {
        [Serializable]
        private sealed class Profile
        {
            [Range(8, 80)] public float speed = 32f;
            public Color tint = Color.white;
            [Tooltip("Index 0 to 2 corresponds to power 1 to 3.")]
            public PulseTier[] tiers = new PulseTier[3];
        }

        [SerializeField] private Material lightRibbon;
        [SerializeField] private Profile sonic = new Profile(), bolt = new Profile();
        [SerializeField, Range(.1f, .6f)] private float ringRadius = .29f;
        [SerializeField, Range(.25f, .9f)] private float ringSpacing = .52f;

        public bool TryResolve(PulseKind kind, int power, float speedOverride, out Pulse result)
        {
            result = default;
            var profile = kind == PulseKind.Sonic ? sonic : kind == PulseKind.Bolt ? bolt : null;
            if (lightRibbon == null || profile?.tiers == null || profile.tiers.Length != 3 ||
                power < 1 || power > 3 || !profile.tiers[power - 1].Valid) return false;
            float speed = speedOverride == 0 ? profile.speed : speedOverride;
            if (!(speed >= 8f && speed <= 80f)) return false;
            if (kind == PulseKind.Sonic && !(ringRadius >= .1f && ringRadius <= .6f &&
                ringSpacing >= .25f && ringSpacing <= .9f && profile.tiers[power-1].width < ringRadius)) return false;
            result = new Pulse(kind, power, speed, ringRadius, ringSpacing,
                profile.tiers[power - 1], lightRibbon, profile.tint);
            return true;
        }
    }
}

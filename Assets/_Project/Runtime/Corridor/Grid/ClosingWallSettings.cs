using Stat = SphereCorridor.Corridor.Generation.ElementParameter;
using SphereCorridor.Corridor.Generation;
using System;
using SphereCorridor.Combat;
using UnityEngine;

namespace SphereCorridor.Corridor.Grid
{
    [Serializable]
    public sealed class ClosingWallSettings
    {
        [SerializeField, Min(1f)] private float triggerDistance = 13f;
        [SerializeField, Min(.75f)] private float warningSeconds = 1.05f;
        [SerializeField, Min(.1f)] private float travelSeconds = .55f;
        [SerializeField, Min(.1f)] private float holdSeconds = 1.2f;
        [SerializeField, Min(0f)] private float damage = 1f;
        [SerializeField] private DamageTypeDefinition damageType;
        [SerializeField] private DamageExtras extras;

        public float TriggerDistance => triggerDistance;
        public float WarningSeconds => warningSeconds;
        public float TravelSeconds => travelSeconds;
        public float HoldSeconds => holdSeconds;
        public float Damage => damage;
        public DamageTypeDefinition DamageType => damageType;
        public DamageExtras Extras => extras;
        public bool IsValid => triggerDistance >= 1f && triggerDistance < float.PositiveInfinity &&
            warningSeconds >= .75f && warningSeconds <= 10f && travelSeconds >= .1f && travelSeconds <= 10f &&
            holdSeconds >= .1f && holdSeconds <= 10f && damage >= 0f && damage < float.PositiveInfinity &&
            damageType != null && !string.IsNullOrWhiteSpace(damageType.StableId);

        internal ClosingWallSettings Resolve(ElementStats stats)
        {
            var value = (ClosingWallSettings)MemberwiseClone();
            value.triggerDistance = stats[Stat.Detection];
            value.warningSeconds = stats[Stat.Warning];
            value.travelSeconds = stats[Stat.TravelTime];
            value.holdSeconds = stats[Stat.HoldTime];
            value.damage = stats[Stat.Damage];
            return value;
        }

        // Both pistons meet on the centreline. Width comes from the actual deck.
        public bool Fits(int lanes) => lanes >= 2 && lanes <= 30 && lanes % 2 == 0;

        public int SweptMask(int lanes)
        {
            if (!Fits(lanes)) throw new ArgumentOutOfRangeException(nameof(lanes));
            return (1 << lanes) - 1;
        }

        // Leave a small seam at the two adjoining columns.
        public static float HalfLength(float cellSize) => .45f * cellSize;
    }
}

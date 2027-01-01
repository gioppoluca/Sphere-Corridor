using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SphereCorridor.Corridor.Generation
{
    public enum ForkKind { Split, Drop, RaisedDeck, WallDoor }
    public enum DoorPassage { Open, Transfer }
    public enum ForkAction { Straight, Diagonal, JumpAcross, Descend, JumpUp, ThroughDoor, Transfer }
    public enum JoinAction { Straight, Merge, Climb, Descend, ReturnDoor }

    // One authored pair of connectors. All dimensions use whole metres except the lip.
    [Serializable]
    public sealed class JunctionTemplate
    {
        public string id;
        public ForkKind kind;
        public DoorPassage door;
        [Min(1)] public int minimumLevel = 1;
        [Min(0)] public int weight = 1;
        [Min(1)] public int decisionMetres = 20;
        [Min(1)] public int clearExitMetres = 14;
        [Min(0)] public int lipMillimetres;
        [Min(0)] public int forkBase;
        [Min(0)] public int joinBase;
        [Tooltip("Zero keeps both costs constant. Otherwise add one point every N eligible levels.")]
        [Min(0)] public int levelsPerPoint;
        [Min(0)] public int maximumRisk;

        internal int Cost(int start, int level)
        {
            long gain = levelsPerPoint == 0 ? 0 : (level - minimumLevel) / levelsPerPoint;
            return (int)Math.Min(maximumRisk, start + gain);
        }

        internal void Validate()
        {
            if (string.IsNullOrWhiteSpace(id) || id.Trim() != id || !Enum.IsDefined(typeof(ForkKind), kind) ||
                !Enum.IsDefined(typeof(DoorPassage), door) || minimumLevel < 1 || weight < 0 ||
                decisionMetres < 1 || clearExitMetres < 1 || decisionMetres + (long)clearExitMetres > 36 ||
                lipMillimetres < 0 || (kind == ForkKind.RaisedDeck) != (lipMillimetres > 0) ||
                forkBase < 0 || joinBase < 0 || levelsPerPoint < 0 || maximumRisk < 0)
                throw new InvalidOperationException($"Invalid junction template: {id}.");
        }

        internal bool CanUse(TraversalProfile movement)
        {
            if (movement.StopDistance > clearExitMetres || movement.StopDistance > decisionMetres ||
                movement.Extent * 2 >= 3 * SegmentLayoutProfile.CellSize) return false;
            if (kind == ForkKind.Drop) return movement.CanJump;
            if (kind == ForkKind.RaisedDeck) return movement.CanReachLip(lipMillimetres * .001f);
            return movement.ReactionSeconds * movement.Cruise + movement.Extent +
                2 * movement.ShiftColumns * SegmentLayoutProfile.CellSize <= decisionMetres;
        }

        internal void Write(BinaryWriter w)
        {
            w.Write(id); w.Write((int)kind); w.Write((int)door); w.Write(minimumLevel); w.Write(weight);
            w.Write(decisionMetres); w.Write(clearExitMetres); w.Write(lipMillimetres);
            w.Write(forkBase); w.Write(joinBase); w.Write(levelsPerPoint); w.Write(maximumRisk);
        }
    }

    [CreateAssetMenu(fileName = "Junctions", menuName = "Sphere Corridor/Generation/Junctions")]
    public sealed class JunctionProfile : ScriptableObject
    {
        [SerializeField, Min(1)] private int version = 1;
        [SerializeField, Min(1)] private int unlockLevel = 6;
        [SerializeField, UnityEngine.Range(0, 100)] private int chancePercent = 100;
        [SerializeField, Min(1)] private int mainLength = 4;
        [SerializeField] private int[] alternativeDeltas = { -3, -2, -1, 1, 2, 3 };
        [SerializeField] private JunctionTemplate[] templates = Array.Empty<JunctionTemplate>();

        [SerializeField, Min(1)] private int sequenceFromLevel = 15;
        [SerializeField, Min(1)] private int levelsPerRegion = 10;
        [SerializeField, Min(1)] private int maximumRegions = 4;
        [SerializeField, Min(1)] private int wideSplitFromLevel = 15;
        [SerializeField, UnityEngine.Range(2, 6)] private int maximumExits = 6;

        [SerializeField, Min(1)] private int bendFromLevel = 15;
        [SerializeField, UnityEngine.Range(0, 100)] private int bendChancePercent = 65;
        [SerializeField, UnityEngine.Range(1000, 3000)] private int bendOffsetMm = 2500;

        [SerializeField, Min(1)] private int linearFromLevel = 15;
        [SerializeField, UnityEngine.Range(0, 100)] private int linearChancePercent = 20;
        internal bool SkipForks(LevelBudgetPlan plan) => plan.Level >= linearFromLevel &&
            plan.Stream(18003).Next(100) < linearChancePercent;

        internal RoadShape PickBend(LevelBudgetPlan plan)
        {
            if (plan.Level < bendFromLevel || plan.Stream(18001).Next(100) >= bendChancePercent) return null;
            return RoadShape.Bend(plan.Stream(18002).Next(2) == 1, bendOffsetMm, bendFromLevel, bendChancePercent);
        }

        internal int RegionLimit(int level) => level < sequenceFromLevel ? 1 :
            (int)Math.Min(maximumRegions, 2L + (level - sequenceFromLevel) / levelsPerRegion);

        internal int ExitCount(LevelBudgetPlan plan, int channel) => plan.Level < wideSplitFromLevel ?
            2 : 2 + plan.Stream(channel).Next(maximumExits - 1);

        internal int MainLength => mainLength;
        internal IReadOnlyList<int> Deltas => alternativeDeltas;

        internal string Fingerprint()
        {
            if (linearFromLevel < 1 || linearChancePercent < 0 || linearChancePercent > 100 || bendFromLevel < 1 || bendChancePercent < 0 || bendChancePercent > 100 ||
                bendOffsetMm < 1000 || bendOffsetMm > 3000 || sequenceFromLevel < 1 || levelsPerRegion < 1 || maximumRegions < 1 || maximumRegions > 64 ||
                wideSplitFromLevel < 1 || maximumExits < 2 || maximumExits > 6 || version < 1 || unlockLevel < 1 || chancePercent < 0 || chancePercent > 100 ||
                mainLength < 1 || mainLength > 4096 || alternativeDeltas == null ||
                alternativeDeltas.Length < 1 || alternativeDeltas.Length > 128 ||
                templates == null || templates.Length < 1 || templates.Length > 128)
                throw new InvalidOperationException("Invalid junction profile.");
            var ids = new HashSet<string>(StringComparer.Ordinal);
            long total = 0;
            foreach (var template in templates)
            {
                if (template == null || !ids.Add(template.id))
                    throw new InvalidOperationException("Missing or duplicate junction ID.");
                template.Validate();
                total += template.weight;
            }
            if (total > int.MaxValue) throw new InvalidOperationException("Junction weight overflow.");
            foreach (int d in alternativeDeltas)
                if (d < -4096 || d > 4096) throw new InvalidOperationException("Invalid branch delta.");
            return LevelFingerprint.Hash(w =>
            {
                w.Write("SC/sequence/2"); w.Write(sequenceFromLevel); w.Write(levelsPerRegion);
                w.Write(RoadShape.ShapeVersion); w.Write(bendFromLevel); w.Write(bendChancePercent); w.Write(bendOffsetMm);
                w.Write(linearFromLevel); w.Write(linearChancePercent);
                w.Write(maximumRegions); w.Write(wideSplitFromLevel); w.Write(maximumExits);
                w.Write("SC/junctions/1"); w.Write(version); w.Write(unlockLevel); w.Write(chancePercent);
                w.Write(mainLength); w.Write(alternativeDeltas.Length);
                foreach (int delta in alternativeDeltas) w.Write(delta);
                w.Write(templates.Length);
                foreach (var template in templates) template.Write(w);
            });
        }

        internal JunctionTemplate Pick(LevelBudgetPlan plan, TraversalProfile movement, int channel = 0)
        {
            if (plan.Level < unlockLevel || plan.Stream(10000).Next(100) >= chancePercent) return null;
            var valid = new List<JunctionTemplate>();
            int sum = 0;
            foreach (var item in templates)
            {
                if (item.weight == 0 || item.minimumLevel > plan.Level || !item.CanUse(movement)) continue;
                valid.Add(item);
                sum += item.weight;
            }
            if (sum == 0) throw new InvalidOperationException("No eligible junction. Check weights, jump and braking.");
            int ticket = plan.Stream(10004 + channel).Next(sum);
            foreach (var item in valid)
            {
                ticket -= item.weight;
                if (ticket < 0) return item;
            }
            throw new InvalidOperationException("Invalid junction weights.");
        }
    }
}

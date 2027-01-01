using System;
using System.Collections.Generic;
using static SphereCorridor.Corridor.Generation.SegmentLayoutProfile;

namespace SphereCorridor.Corridor.Generation
{
    /// <summary>Local cross section in millimetres. Used for planning, never a physics collider.</summary>
    public readonly struct DeckSection
    {
        public int X { get; }
        public int Y { get; }
        public int Z { get; }
        public int Width { get; }

        internal DeckSection(int x, int y, int z, int width)
        {
            X = x;
            Y = y;
            Z = z;
            Width = width;
        }
    }

    /// <summary>Connector keys on the travel axis, shared by the road mesh, guide and camera.</summary>
    public sealed class JunctionGeometry
    {
        private const int End = (int)(Columns * CellSize * 1000);
        private const int Full = (int)(Lanes * CellSize * 1000);
        public const int Revision = 2;
        public IReadOnlyList<DeckSection> Fork { get; }
        public IReadOnlyList<DeckSection> Join { get; }
        public int DividerMillimetres { get; }
        public int JumpGapMillimetres { get; }
        public bool OneWayLanding { get; }
        public bool ClosedOtherEntrance => true;
        public RoadShape ReturnShape { get; }

        internal JunctionGeometry(ForkRegion plan, JoinVariant recipe)
        {
            int commit = plan.DecisionMetres * 1000;
            int settle = End - recipe.ClearExitMetres * 1000;
            int height = 0, lateral = 0, width = Full, centre = 0;
            bool second = recipe.Enter != ForkAction.Straight && recipe.Enter != ForkAction.JumpAcross;
            int count = plan.Branches.Count;
            int side = plan.Kind == ForkKind.Drop ? -1 : plan.Side == 0 ? 1 : plan.Side;
            int pitch = count == 2 ? 6200 : 4400;
            int lane = (2 * recipe.Option - count + 1) * side;
            int merge = lane * pitch / 2;
            switch (plan.Kind)
            {
                case ForkKind.Split:
                    DividerMillimetres = 400;
                    width = pitch - DividerMillimetres;
                    centre = merge;
                    lateral = count == 2 ? (second ? side * (Full + 1000) : 0) : lane * 6500;
                    break;
                case ForkKind.Drop:
                    if (second) height = -4000;
                    else JumpGapMillimetres = (int)(CellSize * 1000);
                    break;
                case ForkKind.RaisedDeck:
                    OneWayLanding = second;
                    if (second) height = Math.Max(4000, plan.LipMillimetres);
                    break;
                case ForkKind.WallDoor:
                    if (second)
                    {
                        centre = plan.Side * Full / 2;
                        lateral = plan.Side * (Full + 2000);
                        width = 4000;
                    }
                    break;
            }
            // A door marks a transfer between anchors. A gap is empty up to the next landing.
            var departure = new List<DeckSection>
            {
                new DeckSection(0, 0, 0, Full),
                new DeckSection(commit, 0, centre, width)
            };
            if (JumpGapMillimetres > 0) departure.Add(new DeckSection(commit + JumpGapMillimetres, 0, 0, Full));
            if (OneWayLanding) departure.Add(new DeckSection(commit + 1, plan.LipMillimetres, 0, Full));
            departure.Add(new DeckSection(End - 4000, height, lateral, Full));
            departure.Add(new DeckSection(End, height, lateral, Full));
            Fork = departure.AsReadOnly();
            var arrival = new List<DeckSection>
            {
                new DeckSection(0, height, lateral, Full),
                new DeckSection(4000, height, lateral, Full)
            };
            if (settle < 23000) throw new InvalidOperationException("Insufficient merge length.");
            int gradeAtNose = (int)Math.Round(height * (1f - RoadShape.Blend(18f, 4f, settle / 1000f)));
            var throat = new DeckSection(18000, gradeAtNose, merge, pitch - 400);
            arrival.Add(throat);
            arrival.Add(new DeckSection(settle, 0, 0, Full));
            arrival.Add(new DeckSection(End, 0, 0, Full));
            Join = arrival.AsReadOnly();
            ReturnShape = new RoadShape(plan.TemplateId + "_merge", side < 0, arrival, plan.JoinRisk,
                plan.MinimumLevel, plan.Weight);
            if (commit + JumpGapMillimetres >= End - 4000 || settle <= 4000)
                throw new InvalidOperationException("Insufficient connector length.");
        }
    }
}

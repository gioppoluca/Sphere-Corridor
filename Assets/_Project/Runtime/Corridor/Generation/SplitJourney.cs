using System;
using static SphereCorridor.Corridor.Generation.SegmentLayoutProfile;

namespace SphereCorridor.Corridor.Generation
{
    /// <summary>One attempt. All distances on the travel axis are world metres.</summary>
    public sealed class SplitJourney
    {
        public float GuideLength { get; }
        private readonly float lateralThreshold;
        public ForkKind Kind => routes[0].Region.Kind;
        public ForkAction Alternative => routes[1].Path.Variant.Enter;
        public bool IsVertical => Kind == ForkKind.Drop || Kind == ForkKind.RaisedDeck;
        public float Decision => routes[0].Region.DecisionMetres;
        public float DoorThreshold { get; }
        public bool Transferred => Choice == 1 && Alternative == ForkAction.Transfer;
        public float JumpMark => ForkStart + Decision - (Kind == ForkKind.Drop ? 1.5f : 2f);
        public string Directions
        {
            get
            {
                if (Kind == ForkKind.Drop) return "A HOLD JUMP / B DESCEND";
                if (Kind == ForkKind.RaisedDeck) return "A STRAIGHT / B HOLD JUMP";
                string side = Side > 0 ? "UP" : "DOWN";
                if (Kind == ForkKind.WallDoor)
                    return $"A STRAIGHT / B {(Alternative == ForkAction.Transfer ? "PORTAL" : "DOOR")} {side}";
                if (ExitCount > 2) return $"A – {(char)('A' + ExitCount - 1)}   /   {side}";
                return $"A STRAIGHT / B DIAGONAL {side}";
            }
        }
        public const float Length = Columns * CellSize;
        private readonly GeneratedRoute[] routes;
        private readonly float origin;
        private readonly float clearance;
        public int Choice { get; private set; } = -1;
        public bool Pending => Choice < 0;
        public int ForkIndex { get; }
        public float ForkStart { get; }
        public float CommitX { get; }
        public int Side => routes[0].Region.Side;
        public int ExitCount => routes.Length;
        public GeneratedRoute Selected => routes[Pending ? 0 : Choice];
        public int JoinIndex(int choice) => ForkIndex + routes[0].Region.Branches[choice].Count + 1;
        public float JoinStart => origin + (JoinIndex(Selected.PathIndex) - .5f) * Length;
        private readonly float longest, shortest, laterMin, laterMax;
        public float Finish => origin + (Pending ? longest : Selected.TravelDistance) + laterMax;
        public float ShortestFinish => origin + (Pending ? shortest : Selected.TravelDistance) + laterMin;
        private float startProgress;
        private float bendStart = float.PositiveInfinity;
        public float BendStart => bendStart;
        public float BackLimit { get; private set; } = float.NegativeInfinity;
        private float startAnchor;

        internal void ContinueFrom(SplitJourney prior)
        {
            startAnchor = prior.JoinStart + Length;
            startProgress = prior.Progress(startAnchor);
            BackLimit = startAnchor - prior.Selected.Path.Variant.ClearExitMetres + 1.5f;
        }

        public SplitJourney(GeneratedRoute route, float startX, float extent,
            float guideLength = 6f, float threshold = .25f, float doorThreshold = 3f)
        {
            if (route.Branches == null || !route.Branches.HasFork)
                throw new ArgumentException("A verified split is required.", nameof(route));
            routes = new GeneratedRoute[route.Region.Branches.Count];
            shortest = float.MaxValue;
            for (int i = 0; i < routes.Length; i++)
            {
                routes[i] = route.Select(i);
                longest = Math.Max(longest, routes[i].TravelDistance);
                shortest = Math.Min(shortest, routes[i].TravelDistance);
            }
            for (int i = route.RegionIndex + 1; i < route.Branches.Regions.Count; ++i)
            {
                var area = route.Branches.Regions[i];
                int low = area.MainLength, high = low;
                foreach (var branch in area.Branches)
                {
                    low = Math.Min(low, branch.Count);
                    high = Math.Max(high, branch.Count);
                }
                laterMin += (low - area.MainLength) * Length;
                laterMax += (high - area.MainLength) * Length;
            }
            startAnchor = startX;
            DoorThreshold = doorThreshold;
            GuideLength = ExitCount > 2 ? Math.Max(8f, guideLength) : guideLength;
            lateralThreshold = threshold;
            origin = startX;
            clearance = extent + .22f;
            int index = 0;
            while (routes[0].NodeAt(index) != route.Region.Fork) index++;
            ForkIndex = index;
            ForkStart = origin + (index - .5f) * Length;
            CommitX = ForkStart + Decision;
            if (Kind == ForkKind.Split) CommitX -= GuideLength;
            if (Kind == ForkKind.Drop) CommitX += routes[0].Path.Variant.Geometry.JumpGapMillimetres * .001f;
            if (CommitX <= ForkStart || routes[0].Region.DecisionMetres > Length - 16f)
                throw new InvalidOperationException("Insufficient length for a playable split.");
        }

        public GeneratedRoute RouteFor(int index) => routes[index];

        // Lift is measured at the bottom of the sphere, relative to the entry deck.
        public int PreviewChoice(float z, float lift = 0f)
        {
            switch (Kind)
            {
                case ForkKind.Drop: return lift >= .05f ? 0 : 1;
                case ForkKind.RaisedDeck: return lift + .0001f >= Selected.Region.LipMillimetres * .001f ? 1 : 0;
                case ForkKind.WallDoor: return z * Side >= DoorThreshold ? 1 : 0;
                default:
                    if (ExitCount == 2) return z * Side > lateralThreshold ? 1 : 0;
                    return Math.Min(ExitCount - 1, Math.Max(0, (int)Math.Floor((z * Side + 6f) * ExitCount / 12f)));
            }
        }

        public bool TryCommit(float x, float z, float lift = 0f)
        {
            if (!Pending || x < CommitX) return false;
            Choice = PreviewChoice(z, lift);
            if (!Selected.HasNext && Selected.Branches.Bend != null)
            {
                int i = JoinIndex(Choice) + 1;
                while (Selected.NodeAt(i).Kind != LevelNodeKind.Bend) ++i;
                bendStart = origin + (i - .5f) * Length;
            }
            return true;
        }

        public float Elevation(int choice) => routes[choice].Path.Variant.Geometry.Join[0].Y * .001f;

        public float SegmentY(int index, int choice) =>
            index > ForkIndex && index < JoinIndex(choice) ? Elevation(choice) : 0f;

        // Sample the same one-metre facets as the collision mesh, including on a slope.
        public float Height(int choice, bool join, float local)
        {
            if (!IsVertical || choice == 0) return 0f;
            float y = Elevation(choice);
            if (join) return routes[choice].Path.Variant.Geometry.ReturnShape.Sample(local).Y;
            if (Kind == ForkKind.RaisedDeck)
            {
                if (local < Decision) return 0f;
                float lip = Selected.Region.LipMillimetres * .001f;
                return lip + (y - lip) * RoadShape.Blend(local, Decision, Length - 4f);
            }
            var shape = routes[choice].Path.Variant.Geometry;
            return y * RoadShape.Blend(local, Decision, shape.Fork[2].X * .001f);
        }

        public float FloorY(float x)
        {
            if (!IsVertical || x < ForkStart + Decision) return 0f;
            if (Pending) return Kind == ForkKind.Drop ? Height(1, false, x - ForkStart) : 0f;
            if (x < ForkStart + Length) return Height(Choice, false, x - ForkStart);
            return x < JoinStart ? Elevation(Choice) : Height(Choice, true, x - JoinStart);
        }

        public float RecoveryStart => CommitX + (IsVertical || Transferred ? 1.25f : 0f);

        public float TransferZ(float z) => Offset(1) + (z - Side * DoorThreshold) * .5f;

        public float Offset(int choice)
        {
            var sections = routes[choice].Path.Variant.Geometry.Fork;
            return sections[sections.Count - 1].Z * .001f;
        }

        public float SegmentZ(int index, int choice) =>
            index > ForkIndex && index < JoinIndex(choice) ? Offset(choice) : 0f;

        public readonly struct Strip
        {
            public readonly float Centre, Half;
            public float Low => Centre - Half;
            public float High => Centre + Half;
            public Strip(float centre, float half) { Centre = centre; Half = half; }
            public float Limit(float z, float margin) => Math.Max(Low + margin, Math.Min(High - margin, z));
        }

        private static float Smooth(float value)
        {
            float t = Math.Max(0f, Math.Min(1f, value));
            return t * t * (3f - 2f * t);
        }

        // Floor, rails, guided motion, camera and recovery all sample the same local cross sections.
        public Strip Section(int choice, bool join, float x)
        {
            var shape = routes[choice].Path.Variant.Geometry;
            if (join)
            {
                var sample = shape.ReturnShape.Sample(x);
                return new Strip(sample.Z, sample.Width * .5f);
            }
            var keys = shape.Fork;
            if (x * 1000f < keys[1].X) return new Strip(0f, 6f);
            if (IsVertical && choice == (Kind == ForkKind.Drop ? 0 : 1))
            {
                // Keep both landings full width. Expose the lower guard rails beside the bridge.
                float startX = Decision + shape.JumpGapMillimetres / 1000f;
                float narrow = RoadShape.Blend(x, startX, startX + 6f) - RoadShape.Blend(x, 30f, 36f);
                return new Strip(0f, 6f - 1.85f * narrow);
            }
            if (Kind == ForkKind.WallDoor && choice == 1)
            {
                if (Alternative == ForkAction.Transfer) return new Strip(Offset(choice), 6f);
                // The throat of the open passage is on the wall. Lead into it from the choice plane.
                float gate = Decision + GuideLength;
                if (x <= gate)
                {
                    float lead = Smooth((x - Decision) / GuideLength);
                    return new Strip(keys[1].Z * .001f * lead, 6f + (keys[1].Width * .0005f - 6f) * lead);
                }
                float outwards = Smooth((x - gate) / (keys[2].X * .001f - gate));
                return new Strip((keys[1].Z + (keys[2].Z - keys[1].Z) * outwards) * .001f,
                    (keys[1].Width + (keys[2].Width - keys[1].Width) * outwards) * .0005f);
            }
            var start = keys[1];
            var end = keys[2];
            float t = RoadShape.Blend(x, start.X * .001f, end.X * .001f);
            return new Strip((start.Z + (end.Z - start.Z) * t) * .001f,
                (start.Width + (end.Width - start.Width) * t) * .0005f);
        }

        public float ApproachHalf(float local) => ExitCount < 3 ? 6f :
            6f + (ExitCount * 2.2f - .2f - 6f) * RoadShape.Blend(local, CommitX - ForkStart, Decision - 1f);

        public Strip CorridorAt(float x)
        {
            if (Pending || (x < CommitX && !Transferred)) return new Strip(0f, 6f);
            float divider = ForkStart + Selected.Region.DecisionMetres;
            if (Transferred && x < ForkStart + Length) return new Strip(Offset(1), 6f);
            if (x < divider)
            {
                var gate = Section(Choice, false, Selected.Region.DecisionMetres);
                float t = RoadShape.Blend(x - ForkStart, CommitX - ForkStart, Decision - 1f);
                return new Strip(gate.Centre * t, 6f + (gate.Half - 6f) * t);
            }
            if (x < ForkStart + Length) return Section(Choice, false, x - ForkStart);
            if (x < JoinStart) return new Strip(Offset(Choice), 6f);
            if (x >= bendStart && x <= bendStart + Length)
            {
                var sample = Selected.Branches.Bend.Sample(x - bendStart);
                return new Strip(sample.Z, sample.Width * .5f);
            }
            return Section(Choice, true, x - JoinStart);
        }

        public bool OnConnector(float x) => !Pending && ((x >= CommitX && x < ForkStart + Length) ||
            (x >= JoinStart && x < JoinStart + Length) || (x >= bendStart && x < bendStart + Length));

        public float SafeZ(float x, float z)
        {
            if (x >= bendStart && x <= bendStart + Length)
                return Selected.Bend.SafeZ(x - bendStart, z, clearance - .22f);
            var strip = CorridorAt(x);
            if (!OnConnector(x)) return strip.Limit(z, clearance);
            // Reserve room on slanted guard rails for both ends of the ring.
            float reach = clearance - .22f;
            var front = CorridorAt(x + reach);
            var rear = CorridorAt(x - reach);
            float low = Math.Max(strip.Low, Math.Max(front.Low, rear.Low));
            float high = Math.Min(strip.High, Math.Min(front.High, rear.High));
            return Math.Max(low + clearance, Math.Min(high - clearance, z));
        }

        public float Guide(float x, float next, float z, float steer, out float drift)
        {
            var here = CorridorAt(x);
            var there = CorridorAt(next);
            // Keep the relative lane on a narrowing deck. Widening leaves the controls free.
            float scale = Math.Min(1f, (there.Half - clearance) / (here.Half - clearance));
            float guided = there.Centre + (z - here.Centre) * scale;
            float target = SafeZ(next, guided + steer);
            // Do not turn a constrained displacement into a lateral impulse on the next step.
            drift = SafeZ(next, guided) - z;
            return target;
        }

        public float Progress(float x)
        {
            if (!Pending && x >= Finish) return 1f;
            float full = origin + longest + laterMax - startAnchor;
            float first = startProgress + (1f - startProgress) * (CommitX - startAnchor) / full;
            if (Pending || x <= CommitX) return Math.Max(0f, Math.Min(first, startProgress + (1f - startProgress) * (x - startAnchor) / full));
            return Math.Min(1f, first + (1f - first) * (x - CommitX) / (Finish - CommitX));
        }
    }
}

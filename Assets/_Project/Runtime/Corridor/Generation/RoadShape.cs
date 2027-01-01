using System;
using System.Collections.Generic;
using SphereCorridor.Corridor.Grid;
using static SphereCorridor.Corridor.Generation.SegmentLayoutProfile;

namespace SphereCorridor.Corridor.Generation
{
    /// <summary>A monotone centre line, sampled on the one-metre facets used by the road mesh.</summary>
    public sealed class RoadShape
    {
        public readonly struct Frame
        {
            public readonly float Y, Z, Width, Grade, LateralSlope;
            internal Frame(float y, float z, float width, float grade, float slope)
            {
                Y = y; Z = z; Width = width; Grade = grade; LateralSlope = slope;
            }
        }

        public string ShapeId { get; }
        public const int ShapeVersion = 2;
        public bool Mirror { get; }
        public IReadOnlyList<DeckSection> ControlPoints { get; }
        public Frame EntryTangent => Sample(0);
        public Frame ExitTangent => Sample(ProjectedLength);
        public int ProjectedLength => samples.Length - 1;
        public float TravelLength { get; }
        public float MinimumRadius { get; }
        public float MaximumGrade { get; }
        public float MinimumWidth { get; }
        public float LeadIn { get; }
        public float LeadOut { get; }
        public float Centre(int column) => (column + .5f) * CellSize;
        public float LaneZ(float x, int lane) => Sample(x).Z + (lane + .5f - Lanes * .5f) * CellSize;

        // Centre-line observer to the actual cue. Each one-metre section is linear,
        // so checking both ends of each facet also covers everything in between.
        public bool ClearSight(float x, float lateral, float distance, float margin)
        {
            if (distance <= 0 || x < distance || x > ProjectedLength) return false;
            float start = x - distance;
            float eye = Sample(start).Z;
            float delta = Sample(x).Z + lateral - eye;
            for (float at = (float)Math.Ceiling(start); at <= x; at++)
            {
                var lane = Sample(at);
                if (Math.Abs(eye + delta * ((at - start) / distance) - lane.Z) > lane.Width * .5f - margin)
                    return false;
            }
            return Math.Abs(lateral) <= Sample(x).Width * .5f - margin;
        }

        public bool StraightCell(int column)
        {
            float x = column * CellSize;
            return Sample(x).LateralSlope == 0 && Sample(x + 1).LateralSlope == 0;
        }

        internal bool CanPlace(HazardRule rule, int column, int lane, int length, int width, int turn,
            TraversalProfile profile)
        {
            if (profile == null || length != 1 || width != 1 || turn != 0) return false;
            float x = Centre(column);
            float offset = (lane + .5f - Lanes * .5f) * CellSize;
            float lead = profile.WarningDistance + profile.Extent;
            if (rule.Source is BoundaryTileDefinition wall)
            {
                if (!StraightCell(column) || wall.ExposesEdge || wall.LatchDepth > 0) return false;
                if (wall.IsClosingWall)
                    return profile.CanStopBefore(rule.Stats.Walls) &&
                        ClearSight(x, 0, rule.Stats.Walls.TriggerDistance, profile.Extent);
                if (!wall.IsFramed) return false;
                if (rule.Exterior != null) lead = rule.Stats[ElementParameter.Detection];
            }
            else if (rule.Source is SegmentPlaceableDefinition item)
            {
                if (item.IsDevice || item.Retracts || item.PrefabOverride != null) return false;
                if (item.Sentry != null)
                {
                    if (!item.Sentry.FixedMount || !StraightCell(column)) return false;
                    float detection = Math.Min(profile.VisibleDistance, rule.Stats[ElementParameter.Detection]);
                    if (detection < lead) return false;
                    lead = detection;
                }
                // The rigid box stays level. Account for the exact shear at both ends.
                float half = item.LocalScale.x * .5f + Math.Abs(item.LocalOffset.x);
                float drift = Math.Max(Math.Abs(Sample(x - half).Z - Sample(x).Z),
                    Math.Abs(Sample(x + half).Z - Sample(x).Z));
                if (half > CellSize * .5f || drift + Math.Abs(item.LocalOffset.z) +
                    item.LocalScale.z * .5f > CellSize * .5f) return false;
            }
            else if (!(rule.Source is FloorTileDefinition tile) || tile.Effect == FloorEffect.Alarm)
                return false;
            return lead <= profile.VisibleDistance && ClearSight(x, offset, lead, .15f);
        }

        public float SafeZ(float x, float z, float extent)
        {
            float low = float.NegativeInfinity, high = float.PositiveInfinity;
            void Include(float at)
            {
                var section = Sample(at);
                low = Math.Max(low, section.Z - section.Width * .5f);
                high = Math.Min(high, section.Z + section.Width * .5f);
            }
            Include(x - extent);
            for (int i = (int)Math.Ceiling(x - extent); i < x + extent; i++) Include(i);
            Include(x + extent);
            return Math.Max(low + extent + .22f, Math.Min(high - extent - .22f, z));
        }

        public int MinimumLevel { get; }
        public int Weight { get; }
        public int CooldownSegments => 1;
        public int ExtraRisk { get; }
        private readonly Frame[] samples;

        internal static RoadShape Bend(bool mirror, int offsetMm, int level, int weight)
        {
            int z = mirror ? -offsetMm : offsetMm;
            var keys = new List<DeckSection>();
            foreach (var point in new[] { (0, 0), (4, 0), (12, z), (14, z), (26, -z), (28, -z), (36, 0), (40, 0) })
                keys.Add(new DeckSection(point.Item1 * 1000, 0, point.Item2, 12000));
            var shape = new RoadShape("s_bend", mirror, keys, 0, level, weight);
            if (shape.MinimumRadius < 4f || shape.EntryTangent.LateralSlope != 0f || shape.ExitTangent.LateralSlope != 0f)
                throw new InvalidOperationException("Incompatible bend.");
            return shape;
        }

        internal RoadShape(string id, bool mirror, List<DeckSection> keys, int cost, int minimumLevel, int weight)
        {
            ShapeId = id;
            Mirror = mirror;
            MinimumLevel = minimumLevel;
            Weight = weight;
            ExtraRisk = cost;
            ControlPoints = keys.AsReadOnly();
            samples = new Frame[keys[keys.Count - 1].X / 1000 + 1];
            LeadIn = keys[1].X * .001f;
            float settle = keys[keys.Count - 2].X / 1000f;
            LeadOut = ProjectedLength - settle;
            MinimumWidth = float.MaxValue;
            MinimumRadius = float.MaxValue;
            int k = 1;
            for (int x = 0; x <= ProjectedLength; ++x)
            {
                while (keys[k].X < x * 1000) ++k;
                var a = keys[k - 1];
                var b = keys[k];
                float t = Blend(x, a.X / 1000f, b.X / 1000f);
                float z = (a.Z + t * (b.Z - a.Z)) * .001f;
                float width = (a.Width + t * (b.Width - a.Width)) * .001f;
                // The vertical grade spans the complete ramp, independently of the median end.
                float y = keys[0].Y * .001f * (1f - Blend(x, LeadIn, settle));
                MinimumWidth = Math.Min(MinimumWidth, width);
                var prev = samples[Math.Max(0, x - 1)];
                float dy = x == 0 ? 0f : y - prev.Y;
                float dz = x == 0 ? 0f : z - prev.Z;
                samples[x] = new Frame(y, z, width, dy, dz);
                if (x == 0) continue;
                float step = (float)Math.Sqrt(1f + dy * dy + dz * dz);
                TravelLength += step;
                MaximumGrade = Math.Max(MaximumGrade, Math.Abs(dy));
                float turn = Math.Abs((float)(Math.Atan(dz) - Math.Atan(prev.LateralSlope)));
                if (turn > .00001f)
                    MinimumRadius = Math.Min(MinimumRadius, 1f / (2f * (float)Math.Sin(turn * .5f)));
            }
            if (LeadIn < 4f || LeadOut < 1f || MinimumWidth < 3.99f || MaximumGrade > .35f)
                throw new InvalidOperationException("Unsafe road profile: " + id);
        }

        private static float Ease(float x)
        {
            x = Math.Max(0f, Math.Min(1f, x));
            return x * x * (3f - 2f * x);
        }

        internal static float Blend(float x, float start, float end)
        {
            float i = (float)Math.Floor(x);
            float a = Ease((i - start) / (end - start));
            float b = Ease((i + 1f - start) / (end - start));
            return a + (b - a) * (x - i);
        }

        public Frame Sample(float x)
        {
            if (x <= 0f) return samples[0];
            if (x >= ProjectedLength) return samples[ProjectedLength];
            int i = (int)x;
            var a = samples[i];
            var b = samples[i + 1];
            return new Frame(a.Y + b.Grade * (x - i), a.Z + b.LateralSlope * (x - i),
                a.Width + (b.Width - a.Width) * (x - i), b.Grade, b.LateralSlope);
        }
    }
}

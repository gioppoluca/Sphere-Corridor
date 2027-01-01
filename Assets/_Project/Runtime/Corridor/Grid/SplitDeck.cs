using System.Collections.Generic;
using SphereCorridor.Corridor.Generation;
using UnityEngine;
using Strip = SphereCorridor.Corridor.Generation.SplitJourney.Strip;

namespace SphereCorridor.Corridor.Grid
{
    /// <summary>Build a standard connector once, using the same sections as the motor.</summary>
    internal sealed partial class SplitDeck : MonoBehaviour
    {
        private Mesh display, support, guards;
        private GameObject[] locks;

        internal void CloseUnused(int selected)
        {
            if (exits != null) SelectPassage(selected);
            else for (int i = 0; i < locks.Length; ++i) locks[i].SetActive(i != selected);
        }

        private sealed class Surface
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Vector2> uv = new List<Vector2>();
            private readonly List<int>[] faces;

            public Surface(int slots = 1)
            {
                faces = new List<int>[slots];
                for (int i = 0; i < slots; i++) faces[i] = new List<int>();
            }

            public void Quad(int slot, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int n = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
                uv.Add(Vector2.zero); uv.Add(Vector2.up); uv.Add(Vector2.one); uv.Add(Vector2.right);
                var list = faces[slot];
                list.Add(n); list.Add(n + 1); list.Add(n + 2);
                list.Add(n); list.Add(n + 2); list.Add(n + 3);
            }

            public void Band(int slot, float x, float end, float y, float low, float high, float low2, float high2)
            {
                Quad(slot, Point(x, y, low), Point(x, y, high), Point(end, y, high2), Point(end, y, low2));
            }

            public void Raise(SplitJourney route, int path, bool join)
            {
                for (int i = 0; i < vertices.Count; ++i)
                {
                    var v = vertices[i];
                    v.y += route.Height(path, join, v.x + SplitJourney.Length / 2f);
                    vertices[i] = v;
                }
            }

            public void RaisePreview(SplitJourney route, int path, int other)
            {
                for (int i = 0; i < vertices.Count; ++i)
                {
                    var v = vertices[i];
                    float x = v.x + SplitJourney.Length / 2f;
                    float t = RoadShape.Blend(x, 5f, 18f);
                    v.y += route.Elevation(other) * (1f - t) + route.Height(path, true, x) * t;
                    vertices[i] = v;
                }
            }

            public void Append(Surface surface)
            {
                int offset = vertices.Count;
                vertices.AddRange(surface.vertices);
                uv.AddRange(surface.uv);
                for (int i = 0; i < faces.Length; ++i)
                    foreach (int index in surface.faces[i]) faces[i].Add(index + offset);
            }

            public Mesh Finish(string label, bool visual = false)
            {
                var mesh = new Mesh { name = label, subMeshCount = faces.Length };
                mesh.SetVertices(vertices);
                for (int i = 0; i < faces.Length; i++) mesh.SetTriangles(faces[i], i);
                if (visual)
                {
                    mesh.SetUVs(0, uv);
                    mesh.RecalculateNormals();
                    mesh.RecalculateTangents();
                }
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        private static Vector3 Point(float x, float y, float z) => new Vector3(x - SplitJourney.Length / 2f, y, z);

        internal void Build(Transform floor, SplitJourney route, bool join, int choice, Material[] materials, RoadShape bend,
            SegmentBlueprintDefinition grid)
        {
            var art = new Surface(4);
            var ground = new Surface();
            var walls = new Surface();
            panels = new[] { materials[0], materials[1], materials[2], materials[3] };
            if (bend != null)
            {
                for (int x = 0; x < bend.ProjectedLength; ++x)
                {
                    var a = bend.Sample(x);
                    var b = bend.Sample(x + 1);
                    int column = x / 2;
                    for (int lane = 0; lane < SegmentLayoutProfile.Lanes; lane++)
                    {
                        var tile = grid.GetFloorCell(column, lane).Definition;
                        float z = bend.LaneZ(x, lane) - 1f;
                        float next = bend.LaneZ(x + 1, lane) - 1f;
                        if (!tile.IsWalkable)
                        {
                            if (x % 2 == 0)
                                art.Band(3, x - .12f, x, .018f, z, z + 2f, z, z + 2f);
                            continue;
                        }
                        if (tile.IsSpecial) continue; // Removable, separately collidable panel.
                        ground.Band(0, x, x + 1, 0f, z, z + 2f, next, next + 2f);
                        art.Band(1, x, x + 1, -.015f, z, z + 2f, next, next + 2f);
                        art.Band(0, x, x + 1, 0f, z + .018f, z + 1.982f, next + .018f, next + 1.982f);
                        if (x % 2 == 0)
                            art.Band(1, x, x + .036f, .008f, z, z + 2f, z, z + 2f);
                    }
                    if (!grid.GetNearBoundary(column).Definition.IsFramed)
                        Rail(art, walls, x, a.Z - 6, b.Z - 6, -1, true);
                    if (!grid.GetFarBoundary(column).Definition.IsFramed)
                        Rail(art, walls, x, a.Z + 6, b.Z + 6, 1, true);
                }
                FinishSurface(art, ground, walls, floor);
                return;
            }
            if (!join && route.Kind != ForkKind.Split)
            {
                BuildPassage(floor, route, materials);
                return;
            }
            if (join)
            {
                BuildMerge(floor, route, choice);
                return;
            }
            int divider = route.Selected.Region.DecisionMetres;
            int count = route.ExitCount;
            locks = new GameObject[count];
            for (int x = 0; x < divider; x++)
                Span(art, ground, walls, x, new Strip(0f, route.ApproachHalf(x)), new Strip(0f, route.ApproachHalf(x + 1)));
            float lockAt = divider - route.GuideLength;
            art.Band(3, lockAt - .18f, lockAt, .025f, -6f, 6f, -6f, 6f);
            for (int i = 0; i < count; ++i)
            {
                for (int x = divider; x < SplitJourney.Length; x++)
                    Span(art, ground, walls, x, route.Section(i, false, x), route.Section(i, false, x + 1));
                float mark = route.Side * ((i + .5f) * 12f / count - 6f);
                Arrows(art, lockAt - 5f, mark, Mathf.Min(1f, 3.8f / count));
                locks[i] = Gate(39.6f, route.Offset(i), 12f, materials);
                locks[i].SetActive(false);
                var strip = route.Section(i, false, divider);
                if (i == 0) continue;
                float z = strip.Centre - route.Side * (strip.Half + .2f);
                float from = route.Side * (i * 12f / count - 6f);
                art.Band(1, lockAt - 7f, lockAt, .016f, from - .05f, from + .05f, from - .05f, from + .05f);
                art.Band(3, lockAt, divider, .03f, from - .06f, from + .06f, z - .2f, z + .2f);
                Cap(art, divider, z, false);
                var nose = gameObject.AddComponent<BoxCollider>();
                nose.center = Point(divider + .1f, 2f, z);
                nose.size = new Vector3(.2f, 4f, .4f);
            }
            FinishSurface(art, ground, walls, floor);
        }

        private static void Cap(Surface art, float x, float z, bool reverse)
        {
            float a = z + (reverse ? -.2f : .2f), b = 2f * z - a;
            art.Quad(3, Point(x, 0f, a), Point(x, .65f, a), Point(x, .65f, b), Point(x, 0f, b));
            art.Band(3, x - .35f, x + .35f, .68f, z - .2f, z + .2f, z - .2f, z + .2f);
        }

        // Every arrival has one continuous support mesh. The other roads end at the median,
        // with no collision surface, spawn points, or links into the streaming window.
        private void BuildMerge(Transform floor, SplitJourney route, int choice)
        {
            var art = new Surface(4);
            var ground = new Surface();
            var walls = new Surface();
            var preview = new Surface(4);
            const int nose = 18;
            int count = route.ExitCount;
            float half = count == 2 ? 6f : count * 2.2f - .2f;
            float settle = SplitJourney.Length - route.RouteFor(choice).Path.Variant.ClearExitMetres;
            for (int x = 0; x < SplitJourney.Length; ++x)
            {
                var a = route.Section(choice, true, x);
                var b = route.Section(choice, true, x + 1);
                ground.Band(0, x, x + 1, 0f, a.Low, a.High, b.Low, b.High);
                if (x < nose)
                {
                    Panels(art, x, a, b);
                    Rail(art, walls, x, a.Low, b.Low, -1);
                    Rail(art, walls, x, a.High, b.High, 1);
                    if (route.IsVertical) Girder(art, x, a, b);
                    continue;
                }
                float here = half + (6f - half) * RoadShape.Blend(x, nose, settle);
                float next = half + (6f - half) * RoadShape.Blend(x + 1, nose, settle);
                Panels(art, x, new Strip(0f, here), new Strip(0f, next));
                Rail(art, walls, x, -here, -next, -1);
                Rail(art, walls, x, here, next, 1);
                if (x < settle && x % 2 == 0)
                    art.Band(2, x, x + 1, .02f, a.Centre - .11f, a.Centre + .11f, b.Centre - .11f, b.Centre + .11f);
            }
            for (int i = 0; i < count; ++i)
            {
                var end = route.Section(i, true, nose);
                if (end.High < half - .1f) Cap(art, nose, end.High + .2f, true);
                if (i == choice) continue;
                // The second storey emerges from under the active span. The open side faces the camera.
                int start = route.IsVertical ? 1 : 5 + System.Math.Abs(choice - i);
                for (int x = start; x < nose; ++x)
                {
                    var a = Approach(route, i, x, end);
                    var b = Approach(route, i, x + 1, end);
                    Panels(preview, x, a, b);
                    Rail(preview, null, x, a.Low, b.Low, -1);
                    Rail(preview, null, x, a.High, b.High, 1);
                    Girder(preview, x, a, b);
                    if (x == start || x == start + 2)
                        preview.Band(3, x, x + .35f, .025f, a.Low, a.High, a.Low, a.High);
                }
            }
            Arrows(art, 30f, 0f);
            art.Raise(route, choice, true);
            ground.Raise(route, choice, true);
            walls.Raise(route, choice, true);
            if (route.IsVertical) preview.RaisePreview(route, choice, 1 - choice);
            art.Append(preview);
            FinishSurface(art, ground, walls, floor);
        }

        private static Strip Approach(SplitJourney route, int i, int x, Strip end)
        {
            if (!route.IsVertical) return route.Section(i, true, x);
            float t = RoadShape.Blend(x, 2f, 18f);
            float side = end.Centre > 0f ? 1f : -1f;
            float clear = RoadShape.Blend(x, 1f, 10f);
            float position = 4.4f * (1f - t) + 3.1f * t;
            float width = 5.5f + (end.Half - 5.5f) * t;
            float beside = width + .4f + route.Section(1 - i, true, x).Half +
                side * route.Section(1 - i, true, x).Centre;
            return new Strip(side * (position + (beside - position) * clear), width);
        }

        private static void Girder(Surface art, int x, Strip a, Strip b)
        {
            // Double-sided beam fascia, underside and contrasting transverse expansion joints.
            for (int s = -1; s <= 1; s += 2)
            {
                float z = a.Centre + s * (a.Half - .1f);
                float next = b.Centre + s * (b.Half - .1f);
                var p = Point(x, -.52f, z);
                var q = Point(x + 1, -.52f, next);
                var u = Point(x + 1, .06f, next);
                var v = Point(x, .06f, z);
                art.Quad(1, p, q, u, v);
                art.Quad(1, v, u, q, p);
                if (x % 3 == 0) art.Quad(3, Point(x, -.4f, z), Point(x + 1, -.15f, next),
                    Point(x + 1, -.04f, next), Point(x, -.29f, z));
            }
            art.Band(1, x, x + 1, -.5f, a.High, a.Low, b.High, b.Low);
            if (x % 4 == 0) art.Band(3, x, x + .11f, .014f, a.Low, a.High, a.Low, a.High);
        }

        private Material[] panels;
        private MeshCollider road, sides;
        private MeshRenderer skin;

        private void FinishSurface(Surface art, Surface ground, Surface walls, Transform floor)
        {
            display = art.Finish("Junction panels", true);
            support = ground.Finish("Continuous deck");
            guards = walls.Finish("Guard rails");
            gameObject.AddComponent<MeshFilter>().sharedMesh = display;
            skin = gameObject.AddComponent<MeshRenderer>();
            skin.sharedMaterials = panels;
            road = floor.gameObject.AddComponent<MeshCollider>();
            road.sharedMesh = support;
            sides = gameObject.AddComponent<MeshCollider>();
            sides.sharedMesh = guards;
        }

        private static void Panels(Surface art, int x, Strip a, Strip b)
        {
            art.Band(1, x, x + 1, -.015f, a.Low, a.High, b.Low, b.High);
            for (int i = 0; i < 6; i++)
            {
                float z = a.Low + a.Half * i / 3f;
                float next = b.Low + b.Half * i / 3f;
                art.Band(0, x, x + 1, 0f, z + .018f, z + a.Half / 3f - .018f,
                    next + .018f, next + b.Half / 3f - .018f);
            }
            if (x % 2 == 0) art.Band(1, x, x + .036f, .008f, a.Low, a.High, a.Low, a.High);
        }

        private static void Rail(Surface art, Surface walls, int x, float z, float next, int sign, bool exterior = false)
        {
            float a = sign < 0 ? z : next;
            float b = sign < 0 ? next : z;
            float start = sign < 0 ? x : x + 1;
            float end = sign < 0 ? x + 1 : x;
            // Inward winding keeps the guard solid even while jumping.
            walls?.Quad(0, Point(start, -.1f, a), Point(end, -.1f, b), Point(end, 5f, b), Point(start, 5f, a));
            if (exterior)
            {
                // Outward winding intercepts fire from the exterior patrol.
                float offset = .04f * sign;
                walls.Quad(0, Point(end, -.1f, b + offset), Point(start, -.1f, a + offset),
                    Point(start, 5f, a + offset), Point(end, 5f, b + offset));
            }
            art.Quad(1, Point(start, -.34f, a), Point(end, -.34f, b), Point(end, .65f, b), Point(start, .65f, a));
            art.Quad(1, Point(start, .65f, a), Point(end, .65f, b), Point(end, -.34f, b), Point(start, -.34f, a));
            float lo = sign < 0 ? -.18f : 0f;
            art.Band(1, x, x + 1, .65f, z + lo, z + lo + .18f, next + lo, next + lo + .18f);
            if (x % 4 != 3)
                art.Band(2, x, x + 1, .66f, z + lo + .04f, z + lo + .14f, next + lo + .04f, next + lo + .14f);
        }

        private static void Arrows(Surface art, float x, float z, float scale = 1f)
        {
            for (int i = 0; i < 3; i++, x += 1.5f)
            {
                art.Band(2, x, x + .9f, .02f, z - 1.4f * scale, z - scale, z - .2f, z + .2f);
                art.Band(2, x, x + .9f, .02f, z + scale, z + 1.4f * scale, z - .2f, z + .2f);
            }
        }

        private GameObject Gate(float x, float z, float width, Material[] materials)
        {
            var gate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gate.name = "Closed Passage";
            gate.transform.SetParent(transform, false);
            gate.transform.localPosition = Point(x, 1.35f, z);
            gate.transform.localScale = new Vector3(.45f, 2.7f, width);
            gate.GetComponent<MeshRenderer>().sharedMaterial = materials[1];
            for (int i = -1; i <= 1; i++)
            {
                var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bar.name = "Stop Band";
                bar.GetComponent<Collider>().enabled = false;
                bar.transform.SetParent(gate.transform, false);
                bar.transform.localPosition = new Vector3(0f, 0f, i * .31f);
                bar.transform.localScale = new Vector3(1.06f, 1.01f, .14f);
                bar.GetComponent<MeshRenderer>().sharedMaterial = materials[3];
            }
            return gate;
        }

        private void OnDestroy()
        {
            if (display != null) Destroy(display);
            if (support != null) Destroy(support);
            if (guards != null) Destroy(guards);
        }
    }
}

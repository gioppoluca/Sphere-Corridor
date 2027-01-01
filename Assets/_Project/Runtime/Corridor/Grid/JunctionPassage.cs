using SphereCorridor.Corridor.Generation;
using UnityEngine;
using Strip = SphereCorridor.Corridor.Generation.SplitJourney.Strip;

namespace SphereCorridor.Corridor.Grid
{
    internal sealed partial class SplitDeck
    {
        private SplitDeck[] exits;
        private SplitDeck projection;
        private Material ghost;
        private MaterialPropertyBlock opacity;
        private GameObject hatch;
        private float transition;
        private bool moving;
        private bool transfer;

        private void BuildPassage(Transform floor, SplitJourney route, Material[] materials)
        {
            int edge = route.Selected.Region.DecisionMetres;
            var art = new Surface(4);
            var ground = new Surface();
            var walls = new Surface();
            var full = new Strip(0f, 6f);
            for (int x = 0; x < edge; ++x) Span(art, ground, walls, x, full, full);
            art.Band(3, edge - .2f, edge, .02f, -6f, 6f, -6f, 6f);
            if (route.IsVertical)
            {
                float mark = route.JumpMark - route.ForkStart;
                Arrows(art, mark - 4.5f, 0f);
                art.Band(2, mark - .18f, mark + .18f, .04f, -5.7f, 5.7f, -5.7f, 5.7f);
            }
            else
            {
                transfer = route.Alternative == ForkAction.Transfer;
                float z = route.Side * route.DoorThreshold;
                float outer = route.Side * 5.85f;
                for (int i = 1; i < 10; i += 2)
                    art.Band(2, edge - i, edge - i + .7f, .035f,
                        Mathf.Min(z, outer), Mathf.Max(z, outer), Mathf.Min(z, outer), Mathf.Max(z, outer));
                Arrows(art, edge - 6f, 0f);
                float at = transfer ? edge : edge + route.GuideLength;
                hatch = Gate(at, route.Side * 6.32f, 4f, materials);
                hatch.name = transfer ? "Transfer Field" : "Sliding Door";
                hatch.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                if (transfer) hatch.GetComponent<MeshRenderer>().sharedMaterial = panels[2];
                // Mark both ends of the passage without adding solid props to the driving line.
                for (int i = -1; i <= 1; i += 2)
                {
                    var beacon = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    beacon.name = "Door Marker";
                    beacon.transform.SetParent(transform, false);
                    beacon.transform.localPosition = Point(at + i * 2.2f, 1.65f, route.Side * 6.45f);
                    beacon.transform.localScale = new Vector3(.15f, 3.3f, .16f);
                    beacon.GetComponent<Collider>().enabled = false;
                    beacon.GetComponent<MeshRenderer>().sharedMaterial = panels[2];
                }
            }
            FinishSurface(art, ground, walls, floor);

            exits = new SplitDeck[2];
            int upper = route.Kind == ForkKind.Drop ? 0 : 1;
            for (int i = 0; i < 2; ++i)
            {
                var lane = new GameObject(i == 0 ? "Passage A" : "Passage B");
                lane.transform.SetParent(transform, false);
                var part = lane.AddComponent<SplitDeck>();
                exits[i] = part;
                part.panels = panels;
                var surface = new GameObject(lane.name + " Support");
                surface.transform.SetParent(floor, false);
                art = new Surface(4);
                ground = new Surface();
                walls = new Surface();
                int start = edge + route.RouteFor(i).Path.Variant.Geometry.JumpGapMillimetres / 1000;
                for (int x = start; x < SplitJourney.Length; x++)
                    Span(art, ground, walls, x, route.Section(i, false, x), route.Section(i, false, x + 1));
                if (route.IsVertical && i == upper)
                    for (int x = start; x < SplitJourney.Length; x++)
                        Girder(art, x, route.Section(i, false, x), route.Section(i, false, x + 1));
                Arrows(art, 36f, route.Offset(i));
                art.Band(3, start, start + .16f, .025f, route.Section(i, false, start).Low,
                    route.Section(i, false, start).High, route.Section(i, false, start).Low,
                    route.Section(i, false, start).High);
                art.Raise(route, i, false);
                ground.Raise(route, i, false);
                walls.Raise(route, i, false);
                part.FinishSurface(art, ground, walls, surface.transform);
                // Until the landing decision only the lower path supports the player.
                part.SetSolid(i != upper);
                if (i != upper) continue;
                if (route.IsVertical)
                {
                    projection = part;
                    opacity = new MaterialPropertyBlock();
                    ghost = materials[4];
                }
                else part.skin.enabled = false;
            }
        }

        private static void Span(Surface art, Surface ground, Surface walls, int x, Strip a, Strip b)
        {
            ground.Band(0, x, x + 1, 0f, a.Low, a.High, b.Low, b.High);
            Panels(art, x, a, b);
            Rail(art, walls, x, a.Low, b.Low, -1);
            Rail(art, walls, x, a.High, b.High, 1);
        }

        private void SetSolid(bool active)
        {
            road.enabled = active;
            sides.enabled = active;
        }

        private void SelectPassage(int selected)
        {
            var active = exits[selected];
            var other = exits[1 - selected];
            other.SetSolid(false);
            active.SetSolid(true);
            active.skin.enabled = true;
            if (active == projection)
            {
                active.skin.SetPropertyBlock(null);
                active.skin.sharedMaterials = panels;
                projection = null;
            }
            if (other != projection) other.skin.enabled = false;
            if (hatch != null && selected == 1)
            {
                hatch.GetComponent<Collider>().enabled = false;
                moving = !transfer;
            }
            if (projection != null)
            {
                projection.skin.sharedMaterials = new[] { ghost, ghost, ghost, ghost };
                Fade(.85f);
                moving = true;
            }
        }

        private void Fade(float alpha)
        {
            opacity.SetColor("_BaseColor", new Color(.54f, .62f, .69f, alpha));
            projection.skin.SetPropertyBlock(opacity);
        }

        private void Update()
        {
            if (!moving) return;
            transition = Mathf.Min(1f, transition + Time.deltaTime / .28f);
            if (projection != null) Fade(.85f * (1f - transition));
            else
            {
                var point = hatch.transform.localPosition;
                point.y = 1.35f + transition * 4f;
                hatch.transform.localPosition = point;
            }
            if (transition < 1f) return;
            if (projection != null) projection.skin.enabled = false;
            else hatch.SetActive(false);
            moving = false;
        }
    }
}

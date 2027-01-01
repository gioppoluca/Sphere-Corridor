using Stat = SphereCorridor.Corridor.Generation.ElementParameter;
using SphereCorridor.Corridor.Generation;
using SphereCorridor.Combat;
using UnityEngine;

namespace SphereCorridor.Corridor.Grid
{
    /// <summary>Continuous vehicle containment is independent of the visible inserts.</summary>
    internal static class BoundaryGeometry
    {
        // Keep panel seams behind the continuous contact face, even with contact offsets.
        internal const float CoverSetback = 0.04f;

        public static void BuildGuides(SegmentBlueprintDefinition grid, bool near, Transform parent)
        {
            int start = -1;
            for (int i = 0; i <= grid.LengthCells; i++)
            {
                BoundaryTileDefinition tile = i == grid.LengthCells ? null :
                    (near ? grid.GetNearBoundary(i) : grid.GetFarBoundary(i)).Definition;
                if (tile != null && tile.BlocksActors && !tile.ExposesEdge)
                {
                    if (start < 0)
                    {
                        start = i;
                    }
                    continue;
                }

                if (start < 0)
                {
                    continue;
                }

                float length = (i - start) * grid.CellSize;
                var guide = new GameObject($"{(near ? "Near" : "Far")} Vehicle Guide [{start:00}+{i-start:00}]");
                guide.transform.SetParent(parent, false);
                guide.layer = LayerMask.NameToLayer("Ignore Raycast");
                // From one metre below the deck to five above, covering the full jump.
                guide.transform.localPosition = new Vector3(
                    start * grid.CellSize + (length - grid.LengthMeters) * 0.5f,
                    2f, (near ? -1f : 1f) * (grid.WidthMeters * 0.5f + 0.25f));
                guide.AddComponent<BoxCollider>().size = new Vector3(length, 6f, 0.5f);
                start = -1;
            }
        }

        // Source pivots are at the centre of the physical envelope. Never stretch one
        // panel over a long run. The whole run still has only one cover collider.
        public static void BuildCladding(SegmentBlueprintDefinition grid, int start, int count,
            bool near, BoundaryTileDefinition tile, Transform parent)
        {
            float length = count * grid.CellSize;
            float offset = (grid.WidthMeters + tile.Thickness) * 0.5f + CoverSetback;
            var run = new GameObject($"{(near ? "Near" : "Far")} Boundary [{start:00}+{count:00}] {tile.StableId}");
            run.transform.SetParent(parent, false);
            run.transform.localPosition = new Vector3(start * grid.CellSize + (length - grid.LengthMeters) * 0.5f,
                tile.Height * 0.5f, near ? -offset : offset);
            if (tile.BlocksProjectiles)
            {
                run.AddComponent<BoxCollider>().size = new Vector3(length, tile.Height, tile.Thickness);
            }

            for (int i = 0; i < count; i++)
            {
                Model(tile.SurfaceModel, run.transform, Vector3.right * ((i + 0.5f) * grid.CellSize - length * 0.5f),
                    new Vector3(grid.CellSize / 2f, tile.Height / 0.9f, tile.Thickness / 0.5f));
            }
        }

        private static void Model(GameObject asset, Transform parent, Vector3 offset, Vector3 scale)
        {
            var instance = Object.Instantiate(asset, parent, false);
            instance.name = asset.name;
            instance.transform.localPosition = offset;
            instance.transform.localScale = scale;
        }

        public static BoundaryOpening BuildFrame(SegmentBlueprintDefinition grid, int column, bool near,
            BoundaryTileDefinition tile, Transform parent)
        {
            int side = near ? -1 : 1;
            float w = grid.CellSize;
            float h = tile.Height;
            float t = tile.Thickness;
            float rim = Mathf.Min(0.12f, Mathf.Min(w * 0.1f, h * 0.15f));
            var frame = new GameObject($"{(near ? "Near" : "Far")} Boundary [{column:00}] {tile.StableId}").transform;
            frame.SetParent(parent, false);
            frame.localPosition = new Vector3((column + 0.5f) * w - grid.LengthMeters * 0.5f,
                h * 0.5f, side * (0.5f * (grid.WidthMeters + t) + CoverSetback));
            Vector3 post = new Vector3(rim, h, t);
            Vector3 rail = new Vector3(w - 2f * rim, rim, t);
            Vector3 end = Vector3.right * ((w - rim) * 0.5f);
            Vector3 top = Vector3.up * ((h - rim) * 0.5f);
            Box(frame, "Entry Post", -end, post, tile.Material, tile.SurfaceModel != null);
            Box(frame, "Exit Post", end, post, tile.Material, tile.SurfaceModel != null);
            Box(frame, "Sill", -top, rail, tile.Material, tile.SurfaceModel != null);
            Box(frame, "Header", top, rail, tile.Material, tile.SurfaceModel != null);
            if (tile.SurfaceModel != null)
            {
                Model(tile.SurfaceModel, frame, Vector3.zero, new Vector3(w / 2f, h / 1.2f, t / 0.5f));
            }

            bool intact = tile.Kind == BoundaryKind.Destructible;
            var aperture = BoundaryOpening.Build(parent, grid, column, 1, near, tile, intact);
            if (!intact) return aperture;

            var insert = new GameObject("Breakaway Insert");
            insert.transform.SetParent(frame, false);
            Vector3 size = new Vector3(rail.x, h - 2f * rim, t);
            Cover(insert.transform, "Panel", size, tile, tile.InsertModel, new Vector3(1.76f, 0.96f, 0.5f));
            if (tile.LatchDepth > 0f)
            {
                float depth = tile.LatchDepth + CoverSetback;
                var latch = new GameObject("Forward Latch").transform;
                latch.SetParent(insert.transform, false);
                latch.localPosition = Vector3.back * (side * (t + depth) * 0.5f);
                Cover(latch, "Latch", new Vector3(rim * 2f, size.y * 0.65f, depth), tile,
                    tile.LatchModel, new Vector3(0.24f, 0.624f, 1.14f));
            }

            Health health = insert.AddComponent<Health>();
            var cell = near ? grid.GetNearBoundary(column) : grid.GetFarBoundary(column);
            health.Configure(tile.PanelHealth, maximum: cell.Stats?[Stat.Integrity]);
            // Deactivate immediately so the next shot in a burst can traverse the opening.
            health.Died += _ =>
            {
                insert.SetActive(false);
                if (tile.ExposesEdge) frame.gameObject.SetActive(false);
                aperture.Open();
            };
            return aperture;
        }

        private static void Cover(Transform owner, string name, Vector3 size, BoundaryTileDefinition tile,
            GameObject model, Vector3 nominal)
        {
            Box(owner, name, Vector3.zero, size, tile.PanelMaterial, model != null);
            if (model != null)
            {
                Model(model, owner, Vector3.zero,
                    new Vector3(size.x / nominal.x, size.y / nominal.y, size.z / nominal.z));
            }
        }

        private static void Box(Transform parent, string name, Vector3 offset, Vector3 size,
            Material material, bool physicsOnly)
        {
            if (physicsOnly)
            {
                var box = parent.gameObject.AddComponent<BoxCollider>();
                box.center = offset;
                box.size = size;
                return;
            }

            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = offset;
            part.transform.localScale = size;
            if (material != null)
            {
                part.GetComponent<Renderer>().sharedMaterial = material;
            }
        }
    }
}

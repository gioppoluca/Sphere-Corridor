using Stat = SphereCorridor.Corridor.Generation.ElementParameter;
using SphereCorridor.Corridor.Generation;
using System.Collections.Generic;
using SphereCorridor.Combat;
using SphereCorridor.Enemies;
using SphereCorridor.Foundation;
using UnityEngine;

namespace SphereCorridor.Corridor.Grid
{
    /// <summary>
    /// Materializes one immutable blueprint beneath a segment root. Segment lifecycle
    /// remains fresh instantiate/destroy; only its composition is now data-driven.
    /// </summary>
    public sealed class GridSegmentAssembler : MonoBehaviour
    {
        private const string LogSubsystem = "SegmentGrid";
        private const string GeneratedRootName = "Geometry";

        [SerializeField] private SegmentBlueprintDefinition blueprint;

        private readonly List<FloorPanel> panels = new List<FloorPanel>();
        internal IReadOnlyList<FloorPanel> Panels => panels;
        private HazardIndicators indicators;
        private readonly List<RetractingGate> gates = new List<RetractingGate>();
        internal IReadOnlyList<RetractingGate> Gates => gates;
        private readonly List<DeckMechanism> devices = new List<DeckMechanism>();
        internal IReadOnlyList<DeckMechanism> Devices => devices;
        private readonly List<ClosingWallTrap> traps = new List<ClosingWallTrap>();
        internal IReadOnlyList<ClosingWallTrap> Traps => traps;
        private readonly List<BoundaryOpening> openings = new List<BoundaryOpening>();
        private SquadTactics squad;
        private readonly SegmentSightings sightings = new SegmentSightings();
        private readonly List<SentryController> sentries = new List<SentryController>();
        internal string EnemyCue
        {
            get
            {
                foreach (var unit in sentries)
                    if (unit != null && (unit.Ramming || unit.Charging) && unit.Cue != null) return unit.Cue;
                foreach (var unit in sentries)
                    if (unit != null && unit.Role != SquadRole.Armed && unit.Cue != null) return unit.Cue;
                foreach (var unit in sentries)
                    if (unit != null && unit.Cue != null) return unit.Cue;
                return null;
            }
        }
#if UNITY_EDITOR || DEBUG
        // A test observation enters the same channel as a second enemy. No target is assigned.
        public void SimulateSighting(Vector3 point) => sightings.Confirm(this, point, Time.fixedTime);
#endif
        public ExteriorDrone Exterior { get; private set; }
        public IReadOnlyList<BoundaryOpening> Openings => openings;
        private bool builtAtRuntime;
        private Health player;
        private Camera gameplayCamera;

        // Saved previews can already be built when the streamer supplies the scene references.
        public void BindEncounter(Health target, Camera view, HazardIndicators presentation = null)
        {
            indicators = presentation;
            foreach (var gate in gates) gate.Indicators = indicators;
            foreach (var trap in traps) trap.Indicators = indicators;
            foreach (var panel in panels) panel.Indicators = indicators;
            foreach (var device in devices) device.Indicators = indicators;
            if (target != player) sightings.Clear();
            player = target;
            gameplayCamera = view;
            if (builtAtRuntime)
            {
                foreach (var trap in traps) trap.Bind(player);
                foreach (var device in devices) device.Bind(player);
                foreach (var panel in panels) panel.Bind(player);
                foreach (var opening in openings) opening.Bind(player);
                if (Exterior != null) Exterior.Bind(player, gameplayCamera);
                foreach (var drone in GetComponentsInChildren<SentryController>())
                {
                    drone.Bind(player, gameplayCamera);
                }
            }
        }

        internal Transform FloorLayer { get; private set; }

        internal bool ConfigureJunction(SegmentBlueprintDefinition segment, Generation.SplitJourney split,
            bool join, int choice, Material[] materials, Generation.RoadShape bend)
        {
            if (segment == null || !segment.IsValid(out _)) return false;
            blueprint = segment;
            builtAtRuntime = true;
            ClearGeneratedHierarchy();
            var root = new GameObject(GeneratedRootName);
            root.transform.SetParent(transform, false);
            FloorLayer = new GameObject("Running Surface").transform;
            FloorLayer.SetParent(root.transform, false);
            root.AddComponent<SplitDeck>().Build(FloorLayer, split, join, choice, materials, bend, segment);
            if (bend != null) BuildBend(bend, root.transform);
            return true;
        }

        private void BuildBend(RoadShape shape, Transform parent)
        {
            for (int col = 0; col < SegmentLayoutProfile.Columns; ++col)
            {
                float station = shape.Centre(col);
                var row = new GameObject($"Section {col:00}").transform;
                row.SetParent(parent, false);
                row.localPosition = Vector3.forward * shape.Sample(station).Z;
                for (int lane = 0; lane < SegmentLayoutProfile.Lanes; ++lane)
                {
                    var tile = blueprint.GetFloorCell(col, lane);
                    if (tile.Definition.IsSpecial && tile.Definition.IsWalkable)
                        BuildCurvedPanel(shape, station, lane, tile);
                    BuildContent(col, lane, row);
                }
                BuildSide(col, true, blueprint.GetNearBoundary(col).Definition, row);
                BuildSide(col, false, blueprint.GetFarBoundary(col).Definition, row);
            }

            void BuildSide(int col, bool near, BoundaryTileDefinition tile, Transform row)
            {
                if (!tile.IsClosingWall && !tile.IsFramed) return;
                BuildBoundaryRun(col, 1, near, tile, row);
                if (!tile.IsFramed || tile.ExposesEdge) return;
                var guide = new GameObject("Vehicle guide");
                guide.transform.SetParent(row, false);
                guide.layer = LayerMask.NameToLayer("Ignore Raycast");
                guide.transform.localPosition = new Vector3(blueprint.GetLocalCellCenter(col, 0).x,
                    2f, (near ? -1 : 1) * (blueprint.WidthMeters * .5f + .25f));
                guide.AddComponent<BoxCollider>().size = new Vector3(blueprint.CellSize, 6f, .5f);
            }
        }

        private void BuildCurvedPanel(RoadShape shape, float station, int lane, FloorGridCell cell)
        {
            var tile = cell.Definition;
            var panel = new GameObject(tile.StableId);
            panel.transform.SetParent(FloorLayer, false);
            float centre = shape.LaneZ(station, lane);
            panel.transform.localPosition = new Vector3(station - blueprint.LengthMeters * .5f, 0, centre);
            var vertices = new List<Vector3>(6);
            var uv = new List<Vector2>(6);
            for (int x = -1; x <= 1; ++x)
            {
                float z = shape.LaneZ(station + x, lane) - centre;
                vertices.Add(new Vector3(x, 0f, z - 1f));
                vertices.Add(new Vector3(x, 0f, z + 1f));
                uv.Add(new Vector2((x + 1) * .5f, 0f));
                uv.Add(new Vector2((x + 1) * .5f, 1f));
            }
            var mesh = new Mesh { name = tile.StableId };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(new[] { 0, 1, 3, 0, 3, 2, 2, 3, 5, 2, 5, 4 }, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            var support = panel.AddComponent<MeshCollider>();
            support.sharedMesh = mesh;
            var surface = new GameObject("Panel");
            surface.transform.SetParent(panel.transform, false);
            surface.AddComponent<MeshFilter>().sharedMesh = mesh;
            surface.AddComponent<MeshRenderer>().sharedMaterial = tile.Material;
            var effect = panel.AddComponent<FloorPanel>();
            effect.Indicators = indicators;
            effect.Build(tile, support, surface.transform, cell.Stats, shape, station);
            effect.Bind(player);
            panels.Add(effect);
        }

        public SegmentBlueprintDefinition Blueprint => blueprint;

        /// <summary>
        /// Assigns the immutable recipe and immediately creates its visible instance.
        /// Returning success lets the streamer discard a bad segment before it enters
        /// the live corridor.
        /// </summary>
        public bool ConfigureAndBuild(SegmentBlueprintDefinition segmentBlueprint)
        {
            blueprint = segmentBlueprint;
            return Build();
        }

        /// <summary>
        /// Validates first, removes only this assembler's previous output, and builds
        /// three named layers. Separate layers keep the Hierarchy readable while the
        /// blueprint remains the single source of truth.
        /// </summary>
        public bool Build()
        {
            string reason = blueprint == null ? "Blueprint is missing." : string.Empty;
            if (blueprint == null || !blueprint.IsValid(out reason))
            {
                AppLog.Error(LogSubsystem, $"Cannot build segment '{name}': {reason}", this);
                return false;
            }

            builtAtRuntime = Application.isPlaying;
            ClearGeneratedHierarchy();
            GameObject generatedRoot = new GameObject(GeneratedRootName);
            generatedRoot.transform.SetParent(transform, false);

            GameObject floors = new GameObject("Floor Grid");
            FloorLayer = floors.transform;
            floors.transform.SetParent(generatedRoot.transform, false);
            GameObject contents = new GameObject("Content Grid");
            contents.transform.SetParent(generatedRoot.transform, false);
            GameObject boundaries = new GameObject("Boundary Strips");
            boundaries.transform.SetParent(generatedRoot.transform, false);

            BuildFloorLayer(floors.transform);
            BuildBoundaryStrip(true, boundaries.transform);
            BuildBoundaryStrip(false, boundaries.transform);

            for (int lengthIndex = 0; lengthIndex < blueprint.LengthCells; lengthIndex++)
            {
                for (int widthIndex = 0; widthIndex < blueprint.WidthCells; widthIndex++)
                {
                    BuildContent(lengthIndex, widthIndex, contents.transform);
                }
            }

            AppLog.Development(
                LogSubsystem,
                $"Built '{blueprint.StableId}' as {blueprint.LengthCells}x{blueprint.WidthCells} cells.",
                this);
            return true;
        }

        /// <summary>Replace saved editor previews once. Streamed segments already have live state.</summary>
        private void Start()
        {
            if (!builtAtRuntime && blueprint != null)
            {
                Build();
            }
        }

        /// <summary>
        /// Scans along world X independently for each lateral lane. Consecutive cells
        /// using the same mergeable definition share a single support. Visual panels
        /// remain independent even when an artist rotates just one cell.
        /// Gaps have no support. Only the adjoining deck lips may receive trim.
        /// </summary>
        private void BuildFloorLayer(Transform parent)
        {
            Transform edges = null;
            for (int widthIndex = 0; widthIndex < blueprint.WidthCells; widthIndex++)
            {
                int lengthIndex = 0;
                while (lengthIndex < blueprint.LengthCells)
                {
                    FloorGridCell firstCell = blueprint.GetFloorCell(lengthIndex, widthIndex);
                    FloorTileDefinition definition = firstCell.Definition;
                    if (definition == null || definition.TraversalKind == FloorTraversalKind.Gap)
                    {
                        if (definition != null && definition.GapLiner != null)
                        {
                            if (edges == null)
                            {
                                edges = new GameObject("Gap Edges").transform;
                                edges.SetParent(parent.parent, false);
                            }
                            AddLiner(lengthIndex, widthIndex, -1, definition.GapLiner, edges);
                            AddLiner(lengthIndex, widthIndex, 1, definition.GapLiner, edges);
                        }
                        lengthIndex++;
                        continue;
                    }

                    int runLength = 1;
                    if (definition.MergeAdjacentCells)
                    {
                        while (lengthIndex + runLength < blueprint.LengthCells)
                        {
                            FloorGridCell candidate = blueprint.GetFloorCell(lengthIndex + runLength, widthIndex);
                            if (candidate.Definition != definition ||
                                (definition.SurfaceModel == null && candidate.QuarterTurns != firstCell.QuarterTurns))
                            {
                                break;
                            }

                            runLength++;
                        }
                    }

                    BuildFloorRun(lengthIndex, widthIndex, runLength, firstCell, parent);
                    lengthIndex += runLength;
                }
            }
        }

        private void AddLiner(int x, int lane, int side, GameObject model, Transform parent)
        {
            int neighbour = x + side;
            if (neighbour < 0 || neighbour >= blueprint.LengthCells)
            {
                return;
            }

            var floor = blueprint.GetFloorCell(neighbour, lane).Definition;
            if (!floor.IsWalkable)
            {
                return;
            }

            float size = blueprint.CellSize;
            Vector3 center = blueprint.GetLocalCellCenter(x, lane);
            center.x += side * (size * 0.5f + 0.07f);
            center.y = floor.SurfaceElevation - floor.Thickness * 0.5f;
            Transform trim = Instantiate(model, parent, false).transform;
            trim.localPosition = center;
            trim.localScale = new Vector3(1f, floor.Thickness, size * 0.5f);
        }

        /// <summary>
        /// Creates the single object representing a consecutive floor run. Its centre
        /// is shifted from the first cell to the run midpoint, then its X scale covers
        /// every source cell exactly.
        /// </summary>
        private void BuildFloorRun(
            int startLengthIndex,
            int widthIndex,
            int runLength,
            FloorGridCell cell,
            Transform parent)
        {
            FloorTileDefinition definition = cell.Definition;
            if (definition.SurfaceModel != null)
            {
                BuildDeckRun(startLengthIndex, widthIndex, runLength, definition, parent);
                return;
            }

            GameObject tile = CreateVisual(
                definition.PrefabOverride,
                definition.FallbackShape,
                definition.Material,
                $"Floor [{startLengthIndex:00}+{runLength:00},{widthIndex:00}] {definition.StableId}",
                parent);
            Vector3 centre = blueprint.GetLocalCellCenter(startLengthIndex, widthIndex);
            centre.x += (runLength - 1) * blueprint.CellSize * 0.5f;
            tile.transform.localPosition = centre +
                                           Vector3.up * (definition.SurfaceElevation - definition.Thickness * 0.5f);
            tile.transform.localRotation = Quaternion.Euler(0f, cell.QuarterTurns * 90f, 0f);
            bool rotatedAcrossCorridor = (cell.QuarterTurns & 1) != 0;
            tile.transform.localScale = rotatedAcrossCorridor
                ? new Vector3(blueprint.CellSize, definition.Thickness, blueprint.CellSize * runLength)
                : new Vector3(blueprint.CellSize * runLength, definition.Thickness, blueprint.CellSize);
        }

        /// <summary>One continuous box per run, one un-stretched visual per authored cell.
        /// The root sits at walking height. Tile rotations never rotate the collider.</summary>
        private void BuildDeckRun(int start, int lane, int length, FloorTileDefinition floor, Transform parent)
        {
            var run = new GameObject($"Floor [{start:00}+{length:00},{lane:00}] {floor.StableId}");
            run.transform.SetParent(parent, false);
            float size = blueprint.CellSize;
            Vector3 center = blueprint.GetLocalCellCenter(start, lane);
            center.x += (length - 1) * size * 0.5f;
            center.y = floor.SurfaceElevation;
            run.transform.localPosition = center;
            var support = run.AddComponent<BoxCollider>();
            support.center = Vector3.down * (0.5f * floor.Thickness);
            support.size = new Vector3(length * size, floor.Thickness, size);

            for (int i = 0; i < length; i++)
            {
                int column = start + i;
                int turns = blueprint.GetFloorCell(column, lane).QuarterTurns;
                bool approach = floor.GapApproachModel != null && column + 1 < blueprint.LengthCells &&
                    blueprint.GetFloorCell(column + 1, lane).Definition.TraversalKind == FloorTraversalKind.Gap;
                GameObject model = approach ? floor.GapApproachModel : floor.SurfaceModel;
                GameObject panel = Instantiate(model, run.transform, false);
                panel.name = $"Tile [{column:00},{lane:00}] {model.name}";
                panel.transform.localPosition = Vector3.right * ((i - (length - 1) * 0.5f) * size);
                panel.transform.localRotation = Quaternion.Euler(0f, (turns + (approach ? 1 : 0)) * 90f, 0f);
                panel.transform.localScale = new Vector3(size * 0.5f, floor.Thickness, size * 0.5f);
                if (floor.IsSpecial)
                {
                    var effect = run.AddComponent<FloorPanel>();
                    effect.Indicators = indicators;
                    effect.Build(floor, support, panel.transform, blueprint.GetFloorCell(column, lane).Stats);
                    effect.Bind(player);
                    panels.Add(effect);
                }
            }
        }

        /// <summary>
        /// Creates the optional object anchored at one cell centre, then applies the
        /// reusable HealthDefinition. Content is intentionally not merged because each
        /// obstacle may move, take damage, fire, or die independently later.
        /// </summary>
        private void BuildContent(int lengthIndex, int widthIndex, Transform parent)
        {
            ContentGridCell cell = blueprint.GetContentCell(lengthIndex, widthIndex);
            SegmentPlaceableDefinition definition = cell.Definition;
            if (definition == null)
            {
                return;
            }

            string label = $"Content [{lengthIndex:00},{widthIndex:00}] {definition.StableId}";
            if (definition.IsDevice)
            {
                var area = cell.Footprint(lengthIndex, widthIndex);
                var center = (blueprint.GetLocalCellCenter(area.xMin, area.yMin) +
                    blueprint.GetLocalCellCenter(area.xMax - 1, area.yMax - 1)) * .5f;
                var root = new GameObject(label);
                root.transform.SetParent(parent, false);
                root.transform.localPosition = center;
                var device = root.AddComponent<DeckMechanism>();
                device.Indicators = indicators;
                device.Build(definition, cell.Stats, player);
                devices.Add(device);
                return;
            }
            Transform model = null;
            GameObject content;
            if (definition.VisualModel == null)
            {
                content = CreateVisual(definition.PrefabOverride, definition.FallbackShape, definition.Material, label, parent);
                content.transform.localScale = definition.LocalScale;
            }
            else
            {
                content = new GameObject(label);
                content.transform.SetParent(parent, false);
                Vector3 size = definition.LocalScale;
                if (definition.FallbackShape == GridPrimitiveShape.Capsule)
                {
                    var capsule = content.AddComponent<CapsuleCollider>();
                    capsule.radius = Mathf.Max(size.x, size.z) * 0.5f;
                    capsule.height = 2f * size.y;
                }
                else
                {
                    content.AddComponent<BoxCollider>().size = size;
                }

                model = Instantiate(definition.VisualModel, content.transform, false).transform;
            }

            var footprint = cell.Footprint(lengthIndex, widthIndex);
            Vector3 first = blueprint.GetLocalCellCenter(footprint.xMin, footprint.yMin);
            Vector3 last = blueprint.GetLocalCellCenter(footprint.xMax - 1, footprint.yMax - 1);
            content.transform.localPosition = (first + last) * 0.5f + definition.LocalOffset;
            content.transform.localRotation = Quaternion.Euler(0f, cell.QuarterTurns * 90f, 0f);

            if (definition.Retracts)
            {
                var gate = content.AddComponent<RetractingGate>();
                gate.Indicators = indicators;
                gate.Configure(definition, cell.Stats);
                gates.Add(gate);
            }

            if (definition.HealthDefinition != null)
            {
                Health health = content.GetComponent<Health>();
                if (health == null)
                {
                    health = content.AddComponent<Health>();
                }

                health.Configure(definition.HealthDefinition, maximum: cell.Stats?[Stat.Integrity]);
                if (definition.Sentry != null && Application.isPlaying)
                {
                    float entryX = transform.position.x - blueprint.LengthMeters * 0.5f +
                        blueprint.SafeEntryColumns * blueprint.CellSize;
                    SentryController drone = definition.Sentry.FixedMount
                        ? (SentryController)content.AddComponent<CorridorTurret>()
                        : content.AddComponent<SentryDrone>();
                    sentries.Add(drone);
                    drone.Configure(definition.Sentry, health, model, entryX,
                        weapon: cell.Weapon, reward: cell.Reward, rewardId: cell.RewardId, stats: cell.Stats,
                        segment: blueprint, centre: transform.position);
                    squad ??= new SquadTactics(sentries);
                    drone.ShareSightings(sightings, squad);
                    drone.Bind(player, gameplayCamera);
                }

                if (definition.ImpactDamageType != null)
                {
                    content.AddComponent<BreakOnImpact>().Configure(health, definition, cell.Stats);
                }
            }
        }

        /// <summary>
        /// Scans one near/far wall strip along world X. Only adjacent cells referencing
        /// the exact same mergeable definition are combined, so doors, hazards, and
        /// destructible wall types retain independent objects when introduced.
        /// </summary>
        private void BuildBoundaryStrip(bool nearSide, Transform parent)
        {
            BoundaryGeometry.BuildGuides(blueprint, nearSide, parent);
            int lengthIndex = 0;
            while (lengthIndex < blueprint.LengthCells)
            {
                BoundaryTileDefinition definition = nearSide
                    ? blueprint.GetNearBoundary(lengthIndex).Definition
                    : blueprint.GetFarBoundary(lengthIndex).Definition;
                if (definition == null)
                {
                    lengthIndex++;
                    continue;
                }

                int runLength = 1;
                if (definition.MergeAdjacentCells)
                {
                    while (lengthIndex + runLength < blueprint.LengthCells)
                    {
                        BoundaryTileDefinition candidate = nearSide
                            ? blueprint.GetNearBoundary(lengthIndex + runLength).Definition
                            : blueprint.GetFarBoundary(lengthIndex + runLength).Definition;
                        if (candidate != definition)
                        {
                            break;
                        }

                        runLength++;
                    }
                }

                BuildBoundaryRun(lengthIndex, runLength, nearSide, definition, parent);
                lengthIndex += runLength;
            }
        }

        /// <summary>
        /// Creates one wall object for a consecutive run and places it just outside
        /// the playable floor width. Near and far strips are never merged together
        /// because they occupy opposite sides of the corridor.
        /// </summary>
        private void BuildBoundaryRun(
            int startLengthIndex,
            int runLength,
            bool nearSide,
            BoundaryTileDefinition definition,
            Transform parent)
        {
            string side = nearSide ? "Near" : "Far";
            if (definition.Kind == BoundaryKind.Reflector)
            {
                var block = new GameObject($"Return panel [{startLengthIndex:00}] {side}");
                block.transform.SetParent(parent, false);
                float edge = blueprint.WidthMeters * .5f + definition.Thickness * .5f + BoundaryGeometry.CoverSetback;
                block.transform.localPosition = new Vector3(blueprint.GetLocalCellCenter(startLengthIndex, 0).x,
                    0f, nearSide ? -edge : edge);
                var box = block.AddComponent<BoxCollider>();
                box.size = new Vector3(blueprint.CellSize, definition.Height, definition.Thickness);
                box.center = Vector3.up * definition.Height * .5f;
                var model = Instantiate(definition.InsertModel, block.transform, false).transform;
                model.localRotation = Quaternion.Euler(0, 90, 0);
                model.localScale = new Vector3(definition.Thickness / 1.43f, definition.Height / 1.31f, blueprint.CellSize / 1.78f);
                block.AddComponent<ReturnSurface>().Configure(definition.OpeningSignal, definition.ReturnShot);
                return;
            }
            if (definition.IsClosingWall)
            {
                if (nearSide)
                {
                    var pair = new GameObject($"Closing Walls [{startLengthIndex:00}]");
                    pair.transform.SetParent(parent, false);
                    pair.transform.localPosition = Vector3.right * blueprint.GetLocalCellCenter(startLengthIndex, 0).x;
                    var trap = pair.AddComponent<ClosingWallTrap>();
                    trap.Indicators = indicators;
                    trap.Build(blueprint, definition, player, blueprint.GetNearBoundary(startLengthIndex).Stats?.Walls);
                    traps.Add(trap);
                }
                return;
            }
            if (definition.IsFramed || definition.Kind == BoundaryKind.Breach)
            {
                var opening = definition.IsFramed
                    ? BoundaryGeometry.BuildFrame(blueprint, startLengthIndex, nearSide, definition, parent)
                    : BoundaryOpening.Build(parent, blueprint, startLengthIndex, runLength, nearSide, definition, false);
                opening.Bind(player);
                openings.Add(opening);
                var cell = nearSide ? blueprint.GetNearBoundary(startLengthIndex) : blueprint.GetFarBoundary(startLengthIndex);
                if (cell.Exterior != null)
                {
                    var pass = new GameObject("Exterior patrol");
                    pass.transform.SetParent(opening.transform, false);
                    Exterior = pass.AddComponent<ExteriorDrone>();
                    Exterior.Configure(opening, cell.Exterior, startLengthIndex, definition.Thickness, cell.Station,
                        cell.FlybySpeed, blueprint.CellSize, blueprint.LengthMeters);
                    Exterior.Bind(player, gameplayCamera);
                }
                return;
            }

            if (definition.SurfaceModel != null)
            {
                BoundaryGeometry.BuildCladding(blueprint, startLengthIndex, runLength, nearSide, definition, parent);
                return;
            }

            GameObject wall = CreateVisual(
                definition.PrefabOverride,
                definition.FallbackShape,
                definition.Material,
                $"{side} Boundary [{startLengthIndex:00}+{runLength:00}] {definition.StableId}",
                parent);

            float x = (startLengthIndex + runLength * 0.5f) * blueprint.CellSize -
                      blueprint.LengthMeters * 0.5f;
            float zDirection = nearSide ? -1f : 1f;
            float z = zDirection * (blueprint.WidthMeters * 0.5f + definition.Thickness * 0.5f + BoundaryGeometry.CoverSetback);
            wall.transform.localPosition = new Vector3(x, definition.Height * 0.5f, z);
            wall.transform.localRotation = Quaternion.identity;
            wall.transform.localScale = new Vector3(
                blueprint.CellSize * runLength,
                definition.Height,
                definition.Thickness);

            if (!definition.BlocksProjectiles)
            {
                foreach (Collider shape in wall.GetComponentsInChildren<Collider>(true))
                {
                    shape.enabled = false;
                }
            }
        }

        /// <summary>Instantiates a custom prefab or creates the selected geometric fallback.</summary>
        private static GameObject CreateVisual(
            GameObject prefab,
            GridPrimitiveShape shape,
            Material material,
            string objectName,
            Transform parent)
        {
            GameObject visual = prefab != null
                ? Instantiate(prefab, parent)
                : GameObject.CreatePrimitive(ToPrimitiveType(shape));
            visual.name = objectName;
            if (visual.transform.parent != parent)
            {
                visual.transform.SetParent(parent, false);
            }

            Renderer renderer = visual.GetComponentInChildren<Renderer>();
            if (renderer != null && material != null)
            {
                renderer.sharedMaterial = material;
            }

            return visual;
        }

        /// <summary>Maps the serializable vocabulary enum to Unity's primitive factory.</summary>
        private static PrimitiveType ToPrimitiveType(GridPrimitiveShape shape)
        {
            switch (shape)
            {
                case GridPrimitiveShape.Sphere:
                    return PrimitiveType.Sphere;
                case GridPrimitiveShape.Capsule:
                    return PrimitiveType.Capsule;
                case GridPrimitiveShape.Cylinder:
                    return PrimitiveType.Cylinder;
                default:
                    return PrimitiveType.Cube;
            }
        }

        /// <summary>Removes only the hierarchy owned by this assembler.</summary>
        private void ClearGeneratedHierarchy()
        {
            sightings.Clear();
            squad = null;
            sentries.Clear();
            panels.Clear();
            traps.Clear();
            devices.Clear();
            gates.Clear();
            Exterior = null;
            openings.Clear();
            Transform existing = transform.Find(GeneratedRootName);
            if (existing != null)
            {
                existing.gameObject.SetActive(false);
                existing.name = "Retired Geometry";
                DestroyGeneratedObject(existing.gameObject);
            }
        }

        /// <summary>Uses immediate destruction only while authoring outside Play Mode.</summary>
        private static void DestroyGeneratedObject(Object target)
        {
            if (Application.isPlaying)
            {
                Destroy(target);
            }
            else
            {
                DestroyImmediate(target);
            }
        }
    }
}

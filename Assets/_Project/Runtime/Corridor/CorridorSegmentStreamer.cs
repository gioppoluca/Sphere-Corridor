using System;
using System.Collections.Generic;
using SphereCorridor.Corridor.Generation;
using System.Text;
using SphereCorridor.CameraSystem;
using SphereCorridor.Combat;
using SphereCorridor.Corridor.Grid;
using SphereCorridor.Foundation;
using SphereCorridor.Movement;
using SphereCorridor.Progression;
using UnityEngine;

namespace SphereCorridor.Corridor
{
    /// <summary>
    /// Maintains three live corridor instances around the camera. Segment types come
    /// from a finite plan computed at level start; only nearby GameObjects are created.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class CorridorSegmentStreamer : MonoBehaviour
    {
        private const string LogSubsystem = "SegmentStream";

        [Header("Scene references")]
        [SaintsField.Required("Assign the player transform.")]
        [SerializeField] private Transform player;
        [SaintsField.Required("Assign the camera that tracks the rear boundary.")]
        [SerializeField] private OverheadFollowCamera followCamera;
        [SaintsField.Required("Assign the parent of the live segments.")]
        [SerializeField] private Transform instanceRoot;

        [Header("Level plan")]
        [SaintsField.Required("Assign the segment catalog.")]
#if UNITY_EDITOR
        [SaintsField.ValidateInput(nameof(CatalogValidationMessage), order = -1)]
#endif
        [SerializeField] private CorridorSegmentCatalog segmentCatalog;
        [SaintsField.Required("Assign the run definition.")]
        [SerializeField] private CorridorRunDefinition runDefinition;

        [Header("Streaming window")]
        [SerializeField, Min(3)] private int liveSegmentCount = 3;
        [SerializeField, Min(0f)] private float retirementSafetyMargin = 2f;

        private readonly List<CorridorSegmentInstance> activeSegments = new List<CorridorSegmentInstance>();
        private readonly List<Renderer> geometryRenderers = new List<Renderer>();
        private CorridorSegmentInstance measuredSegment;
        private Bounds rearBounds;
        private CorridorRunPlan runPlan;
        public SplitJourney Split { get; private set; }
        private CorridorRunPlan[] paths;
        private CorridorSegmentInstance[] returns;
        private SplitDeck forkDeck;
        private CorridorSegmentInstance cachedFork;
        private bool committed;
        private int nextPlanIndex;
        private string planSequence = "not planned";

        /// <summary>Explanation of an unrecoverable content or streaming failure.</summary>
        public string FailureReason { get; private set; } = string.Empty;

        /// <summary>Gets the number of live segment instances tracked by the streamer.</summary>
        public int ActiveSegmentCount => activeSegments.Count;
        public IReadOnlyList<CorridorSegmentInstance> LiveSegments => activeSegments;
        public bool HasEndpoints => runPlan != null && runPlan.HasEndpoints;
        public ArenaEncounter ActiveArena { get; internal set; }
        public float StartX { get; private set; }
        public float BendStart => Route?.Bend == null ? float.PositiveInfinity :
            Split?.BendStart ?? (StartX + (Route.BendIndex - .5f) * SplitJourney.Length);

        internal float BendOffset(float x) => Route?.Bend?.Sample(x - BendStart).Z ?? 0f;

        public float FinishX => Split?.Finish ?? (StartX + (runPlan?.TravelDistance ?? 0f));
        public float Progress => player == null || !HasEndpoints ? 0f :
            Split?.Progress(player.position.x) ?? runPlan.Progress(player.position.x - StartX);

        /// <summary>Full-width finish plane, independent of lane and jump height.</summary>
        public bool ReachedExit(Vector3 position)
        {
            return (Split == null || committed) && ActiveArena == null && runPlan != null && nextPlanIndex == runPlan.SegmentCount &&
                runPlan.CrossedFinish(position.x - StartX, position.y, position.z);
        }

        /// <summary>Generated content and identity of the active attempt.</summary>
        public GeneratedRoute Route => runPlan?.Route;
        internal GuardianPlan MidGuardian { get; private set; }
        internal GuardianPlan FinalGuardian { get; private set; }
        public CampaignSession Session { get; private set; }
        public HazardIndicators Indicators { get; private set; } = new HazardIndicators(false, false);
        public int RunTier => runPlan?.DifficultyTier ?? 0;
        public int GeneratorVersion => runPlan?.GeneratorVersion ?? 0;
        public int ContentVersion => runPlan?.ContentVersion ?? 0;
        public string RunIdentity { get; private set; } = string.Empty;
        public int RunSeed => runPlan == null ? 0 : runPlan.Seed;

        /// <summary>Gets how many segment definitions were selected before play began.</summary>
        public int PlannedSegmentCount => runPlan == null ? 0 : runPlan.SegmentCount;

        /// <summary>Gets the number of planned segment instances already created.</summary>
        public int CreatedSegmentCount => nextPlanIndex;

        /// <summary>Gets how many complete development repetitions have been instantiated.</summary>
        public int CompletedPlanCycles => runPlan == null || HasEndpoints ? 0 : nextPlanIndex / runPlan.SegmentCount;

        /// <summary>Exposes the authored run settings for Editor validation.</summary>
        public CorridorRunDefinition RunDefinition => runDefinition;

        /// <summary>Exposes the one catalog asset used by Editor validation.</summary>
        public CorridorSegmentCatalog SegmentCatalog => segmentCatalog;

        /// <summary>
        /// Gets the cached ordered IDs chosen at level start. The overlay reads this
        /// string every frame, so it is built once rather than allocating repeatedly.
        /// </summary>
        public string PlanSequence => planSequence;

        private CorridorSegmentInstance CurrentSegment
        {
            get
            {
                foreach (var segment in activeSegments)
                {
                    if (player != null && player.position.x >= segment.StartX && player.position.x < segment.EndX)
                    {
                        return segment;
                    }
                }
                return null;
            }
        }

        public int CurrentSegmentNumber => (CurrentSegment?.SequenceNumber ?? -1) + 1;
        public string CurrentSegmentId => player == null ? "unconfigured" : CurrentSegment?.Definition.SegmentId ?? "outside";

        /// <summary>
        /// Assigns the physical scene references created by the movement laboratory.
        /// Planning assets are assigned together by <see cref="ConfigurePlanning"/>.
        /// </summary>
        public void Configure(
            Transform playerTransform,
            OverheadFollowCamera cameraController,
            Transform segmentsParent,
            CorridorRunDefinition finiteRun = null)
        {
            player = playerTransform;
            followCamera = cameraController;
            instanceRoot = segmentsParent;
            runDefinition = finiteRun;
        }

        /// <summary>
        /// Assigns the complete planning input as one pair. Keeping run identity and
        /// content catalog together prevents a scene from using a plan version with
        /// the wrong collection of eligible segment types.
        /// </summary>
        public void ConfigurePlanning(
            CorridorRunDefinition finiteRun,
            CorridorSegmentCatalog availableCatalog)
        {
            runDefinition = finiteRun;
            segmentCatalog = availableCatalog;
        }

        private void Awake()
        {
            // Prevent the three saved Editor previews building obsolete grids before Start.
            if (runDefinition == null || !runDefinition.UseGeneratedCourse || instanceRoot == null) return;
            foreach (var preview in instanceRoot.GetComponentsInChildren<CorridorSegmentInstance>(true))
                preview.gameObject.SetActive(false);
        }

        /// <summary>
        /// Computes the complete lightweight plan first, then adopts the three visual
        /// preview instances already saved in the scene or creates the initial window.
        /// </summary>
        private void Start()
        {
            var requested = GameBootstrap.TakeCourse(out var session);
            Session = session;
            if (!ValidateConfiguration()) return;

            try
            {
                if (runDefinition.UseGeneratedCourse)
                {
                    if (!runDefinition.IsValid(out string issue)) throw new InvalidOperationException(issue);
                    if (Mathf.Abs(Time.fixedDeltaTime - runDefinition.Traversal.PhysicsStep) > .00001f ||
                        !player.TryGetComponent(out PlayerMovementMotor motor) ||
                        !player.TryGetComponent(out PlayerWeaponController weapon) ||
                        !runDefinition.Traversal.Matches(motor.Definition, weapon.Definition))
                        throw new InvalidOperationException("Check the movement, starter weapon and physics step against the traversal profile.");
                    var route = requested ?? runDefinition.OpeningCourse();
                    var plan = route.Level.Plan;
                    if ((plan.FinalBoss || plan.MidBossAfter > 0) &&
                        (runDefinition.Arena == null ||
                         (plan.FinalBoss && !runDefinition.Arena.IsValid(true, weapon.Definition)) ||
                         (plan.MidBossAfter > 0 && !runDefinition.Arena.IsValid(false, weapon.Definition)) ||
                         player.GetComponent<PlayerRearBoundary>() == null || player.GetComponent<Health>() == null ||
                         player.GetComponent<Rigidbody>() == null || player.GetComponent<MovementLabRespawner>() == null))
                        throw new InvalidOperationException("Check StandardRun arena settings, guard health and player bindings.");
                    if (plan.MidBossAfter > 0) MidGuardian = new GuardianPlan(runDefinition.Arena, plan, false);
                    if (plan.FinalBoss) FinalGuardian = new GuardianPlan(runDefinition.Arena, plan, true);
                    var start = FindBay(route.Level.StartId, CorridorSegmentRole.Start);
                    var finish = FindBay(route.Level.FinishId, CorridorSegmentRole.Exit);
                    if (route.Branches == null) runPlan = new CorridorRunPlan(route, start, finish);
                    else BeginRegion(route, player.position.x, start, finish, motor);
                    RunIdentity = $"L{route.Level.Plan.Level}  T{RunTier}  Seed {RunSeed}  " +
                        $"Run {route.Identity.Substring(0, 12)}  Layout {route.Level.LayoutHash.Substring(0, 12)}";
                }
                else if (requested != null)
                    throw new InvalidOperationException("The selected run no longer uses generation.");
                else if (!CorridorRunPlanner.TryCreatePlan(runDefinition, segmentCatalog.CreatePlanningSnapshot(),
                    out runPlan, out string planReason))
                    throw new InvalidOperationException(planReason);
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException || ex is System.IO.InvalidDataException)
            {
                StopRun($"Finite run planning failed: {ex.Message}");
                return;
            }

            if (runDefinition.Campaign != null)
                Indicators = runDefinition.Campaign.CreateIndicators(RunTier);
            StartX = player.position.x;
            activeSegments.AddRange(instanceRoot.GetComponentsInChildren<CorridorSegmentInstance>(true));
            activeSegments.Sort((left, right) => left.SequenceNumber.CompareTo(right.SequenceNumber));
            if (!PreviewInstancesMatchPlan())
            {
                if (activeSegments.Count > 0)
                {
                    AppLog.Development(LogSubsystem, "Building the initial window for this run.", this);
                }

                foreach (CorridorSegmentInstance preview in activeSegments)
                {
                    preview.gameObject.SetActive(false);
                    Destroy(preview.gameObject);
                }
                activeSegments.Clear();
                if (!CreateInitialSegments())
                {
                    return;
                }
            }
            else
            {
                foreach (var preview in activeSegments)
                {
                    BindEncounter(preview.gameObject);
                }
            }

            if (player.TryGetComponent(out MovementLabRespawner recovery))
            {
                recovery.Bind(this, followCamera, instanceRoot);
            }

            nextPlanIndex = activeSegments.Count;
            if (Split != null) CacheRegion();
            else planSequence = BuildPlanSequence(runPlan);
            if (Route != null) AppLog.Info(LogSubsystem, $"{RunIdentity} | {Route.Identity}", this);
            AppLog.Info(
                LogSubsystem,
                $"Finite run planned from seed {runPlan.Seed}: {runPlan.SegmentCount} definitions, " +
                $"{activeSegments.Count} live instances. Sequence: {planSequence}",
                this);
        }

        /// <summary>
        /// Builds one compact generation report from the cached plan. This provides
        /// reproducibility evidence in the development overlay and Console without
        /// retaining instantiated objects for the full level.
        /// </summary>
        private static string BuildPlanSequence(CorridorRunPlan plan)
        {
            StringBuilder builder = new StringBuilder(plan.SegmentCount * 20);
            for (int index = 0; index < plan.SegmentCount; index++)
            {
                if (index > 0)
                {
                    builder.Append(" > ");
                }

                builder.Append(plan.SegmentId(index));
            }

            return builder.ToString();
        }

        /// <summary>
        /// Retires geometry only after the camera has updated its measured rear boundary.
        /// </summary>
        private void LateUpdate()
        {
            if (Time.timeScale <= 0f)
            {
                return;
            }

            if (followCamera == null || !followCamera.isActiveAndEnabled || !followCamera.HasRearBoundary)
            {
                StopRun("The camera cannot determine the rear corridor boundary.");
                return;
            }

            // Keep the last window intact until the player crosses the marked line.
            while (CanCreateNextSegment() && activeSegments.Count > 0 &&
                   (ActiveArena == null || activeSegments[0].SequenceNumber < ActiveArena.Sequence - 1) &&
                   CorridorSegmentMath.IsReadyToRetire(
                       activeSegments[0].EndX,
                       followCamera.RearBoundaryX,
                       retirementSafetyMargin) &&
                   RearGeometryIsHidden(activeSegments[0]))
            {
                if (!RetireRearAndCreateNext())
                {
                    break;
                }
            }
        }

        private CorridorSegmentInstance PreloadJunction(CorridorRunPlan path, int index)
        {
            var instance = InstantiateSegment(path.CreateForStreaming(index),
                StartX + index * SplitJourney.Length, index, path);
            if (instance != null) instance.gameObject.SetActive(false);
            return instance;
        }

        private CorridorSegmentInstance Activate(ref CorridorSegmentInstance cached)
        {
            var instance = cached;
            cached = null;
            instance.transform.SetParent(instanceRoot, true);
            instance.gameObject.SetActive(true);
            return instance;
        }

        private void BeginRegion(GeneratedRoute route, float origin, CorridorSegmentDefinition start,
            CorridorSegmentDefinition finish, PlayerMovementMotor motor)
        {
            var next = runDefinition.BeginSplit(route, origin);
            if (Split != null) next.ContinueFrom(Split);
            Split = next;
            committed = false;
            paths = new CorridorRunPlan[Split.ExitCount];
            for (int i = 0; i < paths.Length; ++i)
                paths[i] = new CorridorRunPlan(Split.RouteFor(i), start, finish);
            runPlan = paths[0];
            motor.Split = Split;
            followCamera.Split = Split;
        }

        private void CacheRegion()
        {
            if (Split.ForkIndex >= nextPlanIndex)
            {
                cachedFork = PreloadJunction(paths[0], Split.ForkIndex);
                if (cachedFork == null) return;
            }
            returns = new CorridorSegmentInstance[paths.Length];
            var summary = new StringBuilder(Route.Region.Fork.Id);
            for (int i = 0; i < paths.Length; ++i)
            {
                returns[i] = PreloadJunction(paths[i], Split.JoinIndex(i));
                if (returns[i] == null) return;
                summary.Append($"   {(char)('A' + i)} {Route.Region.Branches[i].Count} segments");
            }
            summary.Append("\nA  ").Append(BuildPlanSequence(paths[0]));
            planSequence = summary.ToString();
        }

        private void FixedUpdate()
        {
            if (Split == null || Split.Pending) return;
            if (committed)
            {
                if (!Route.HasNext || player.position.x < Split.JoinStart + SplitJourney.Length) return;
                var next = Route.Advance();
                BeginRegion(next, StartX, FindBay(next.Level.StartId, CorridorSegmentRole.Start),
                    FindBay(next.Level.FinishId, CorridorSegmentRole.Exit), player.GetComponent<PlayerMovementMotor>());
                if (player.TryGetComponent(out MovementLabRespawner run)) run.SwitchSplit(Split);
                CacheRegion();
                return;
            }
            committed = true;
            runPlan = paths[Split.Choice];
            planSequence = BuildPlanSequence(runPlan);
            if (forkDeck != null) forkDeck.CloseUnused(Split.Choice);
            for (int i = 0; i < returns.Length; ++i)
                if (i != Split.Choice) Destroy(returns[i].gameObject);
            AppLog.Info(LogSubsystem, $"Split {Split.Choice} | {Route.Path.Variant.Id} | {Route.TravelDistance} m", this);
        }

        // Static geometry is measured once, after preview refresh. Keeping the original
        // volume when an insert is destroyed is conservative and safe.
        private bool RearGeometryIsHidden(CorridorSegmentInstance segment)
        {
            if (measuredSegment != segment)
            {
                measuredSegment = segment;
                rearBounds = new Bounds(segment.transform.position, Vector3.right * segment.Definition.Length);
                segment.GetComponentsInChildren(false, geometryRenderers);
                foreach (Renderer part in geometryRenderers)
                {
                    rearBounds.Encapsulate(part.bounds);
                }
                geometryRenderers.Clear();
            }
            return followCamera.IsBehindView(rearBounds, retirementSafetyMargin);
        }

        /// <summary>
        /// Builds the next planned segment before releasing the rear instance.
        /// </summary>
        private bool RetireRearAndCreateNext()
        {
            CorridorSegmentInstance retired = activeSegments[0];
            float farthestEndX = activeSegments[activeSegments.Count - 1].EndX;
            int planEntryIndex = HasEndpoints ? nextPlanIndex : nextPlanIndex % runPlan.SegmentCount;
            CorridorSegmentInstance replacement;
            if (!CanCreateNextSegment()) return false;
            if (Split != null && planEntryIndex == Split.ForkIndex)
                replacement = Activate(ref cachedFork);
            else if (Split != null && committed && planEntryIndex == Split.JoinIndex(Split.Choice))
                replacement = Activate(ref returns[Split.Choice]);
            else
            {
                var definition = runPlan.CreateForStreaming(planEntryIndex);
                replacement = InstantiateSegment(definition,
                    CorridorSegmentMath.CalculateNextCenter(farthestEndX, definition.Length), nextPlanIndex);
            }
            if (replacement == null)
            {
                return false;
            }

            activeSegments.RemoveAt(0);
            nextPlanIndex++;
            activeSegments.Add(replacement);

            AppLog.Info(
                LogSubsystem,
                $"Retired segment {retired.SequenceNumber:000}; created {replacement.SequenceNumber:000} " +
                $"from plan entry {planEntryIndex:00}, type '{replacement.Definition.SegmentId}'.",
                replacement);
            retired.gameObject.SetActive(false);
            Destroy(retired.gameObject);
            return true;
        }

        /// <summary>
        /// Decides whether streaming may retire another rear segment. Development
        /// looping repeats the cached definition sequence; production finite mode
        /// returns false after the last planned entry so the final window stays alive.
        /// </summary>
        private bool CanCreateNextSegment()
        {
            if (Split != null && !committed && nextPlanIndex > Split.ForkIndex) return false;
            if (Split != null && committed && Route.HasNext && nextPlanIndex > Split.JoinIndex(Split.Choice) + 1)
                return false;
            return !HasEndpoints || nextPlanIndex < runPlan.SegmentCount;
        }

        /// <summary>
        /// Creates the first plan entries as contiguous instances around the initial
        /// player position. The plan may be long, but only the live window is built.
        /// </summary>
        private bool CreateInitialSegments()
        {
            float nextStartX = runPlan.FirstEdge(StartX);
            int initialCount = Mathf.Min(liveSegmentCount, runPlan.SegmentCount);
            if (Split != null) initialCount = Mathf.Min(initialCount, Split.ForkIndex + 1);
            for (int index = 0; index < initialCount; index++)
            {
                CorridorSegmentDefinition definition = runPlan.CreateForStreaming(index);
                float centerX = nextStartX + definition.Length * 0.5f;
                CorridorSegmentInstance instance = InstantiateSegment(definition, centerX, index);
                if (instance == null)
                {
                    return false;
                }
                activeSegments.Add(instance);
                nextStartX += definition.Length;
            }
            return true;
        }

        // A saved preview is a cache. Changes in seed, geometry or count invalidate it.
        private bool PreviewInstancesMatchPlan()
        {
            if (Route != null) return false;
            if (activeSegments.Count != Mathf.Min(liveSegmentCount, runPlan.SegmentCount))
            {
                return false;
            }

            float start = runPlan.FirstEdge(StartX);
            for (int index = 0; index < activeSegments.Count; index++)
            {
                CorridorSegmentInstance instance = activeSegments[index];
                CorridorSegmentDefinition expected = runPlan.GetSegment(index);
                if (!instance.isActiveAndEnabled || instance.SequenceNumber != index || instance.Definition != expected ||
                    Mathf.Abs(instance.StartX - start) > 0.001f ||
                    (expected.Blueprint != null &&
                     (!instance.TryGetComponent(out GridSegmentAssembler grid) || grid.Blueprint != expected.Blueprint)))
                {
                    return false;
                }
                start += expected.Length;
            }
            return true;
        }

        /// <summary>
        /// Creates a fresh runtime object from the chosen type-specific prefab.
        /// </summary>
        private CorridorSegmentInstance InstantiateSegment(
            CorridorSegmentDefinition definition,
            float centerX,
            int sequenceNumber,
            CorridorRunPlan cachedPath = null)
        {
            var plan = cachedPath ?? runPlan;
            int choice = plan.Route?.PathIndex ?? 0;
            float z = Split?.SegmentZ(sequenceNumber, choice) ?? 0f;
            GameObject instanceObject = Instantiate(
                definition.Prefab,
                new Vector3(centerX, Split?.SegmentY(sequenceNumber, choice) ?? 0f, z),
                Quaternion.identity,
                cachedPath == null ? instanceRoot : transform);
            CorridorSegmentInstance instance = instanceObject.GetComponent<CorridorSegmentInstance>();
            if (plan.IsGeneratedSlot(sequenceNumber)) instance.OwnGeneratedDefinition(definition);
            BindEncounter(instanceObject);
            bool junction = plan.Route != null && plan.Route.IsJunction(sequenceNumber);
            bool built = junction ? instance.ConfigureJunction(definition, sequenceNumber, Split,
                Split == null || sequenceNumber != Split.ForkIndex, choice, runDefinition.SplitMaterials(),
                plan.Route.Ordinary(sequenceNumber)?.Shape) : instance.Configure(definition, sequenceNumber);
            if (!built)
            {
                instanceObject.SetActive(false);
                Destroy(instanceObject);
                StopRun($"Could not build segment {sequenceNumber} ({definition.SegmentId}).");
                return null;
            }
            if (junction && Split != null && sequenceNumber == Split.ForkIndex) forkDeck = instance.GetComponentInChildren<SplitDeck>();
            if (plan.Route != null && plan.Route.IsArena(sequenceNumber))
                instanceObject.AddComponent<ArenaEncounter>().Bind(this, instance, player, followCamera);
            return instance;
        }

        private void BindEncounter(GameObject segment)
        {
            if (segment.TryGetComponent(out GridSegmentAssembler assembler))
            {
                assembler.BindEncounter(player.GetComponent<Health>(), followCamera.GetComponent<Camera>(), Indicators);
            }
        }

        /// <summary>
        /// Reports incomplete setup before any runtime creation or destruction occurs.
        /// </summary>
        private bool ValidateConfiguration()
        {
            if (player == null || followCamera == null || instanceRoot == null || !instanceRoot.gameObject.activeInHierarchy ||
                liveSegmentCount < 3 || runDefinition == null ||
                segmentCatalog == null)
            {
                StopRun("Segment streamer references are incomplete.");
                return false;
            }

            // A generated course uses only the two authored terminals and their generic grid prefab.
            if (runDefinition.UseGeneratedCourse) return true;
            if (!segmentCatalog.IsValid(out string catalogReason))
            {
                StopRun($"Segment catalog is invalid: {catalogReason}");
                return false;
            }

            CorridorSegmentDefinition[] definitions = segmentCatalog.CreatePlanningSnapshot();
            for (int index = 0; index < definitions.Length; index++)
            {
                CorridorSegmentDefinition definition = definitions[index];
                if (!definition.Prefab.activeSelf || definition.Prefab.GetComponent<CorridorSegmentInstance>() == null ||
                    (definition.Blueprint != null && definition.Prefab.GetComponent<GridSegmentAssembler>() == null))
                {
                    StopRun($"Missing or inactive segment components on prefab for '{definition.SegmentId}'.");
                    return false;
                }
            }
            return true;
        }

        private CorridorSegmentDefinition FindBay(string id, CorridorSegmentRole role)
        {
            CorridorSegmentDefinition found = null;
            foreach (var item in segmentCatalog.CreatePlanningSnapshot())
            {
                if (item == null || item.SegmentId != id) continue;
                if (found != null) throw new InvalidOperationException($"Duplicate bay {id}.");
                found = item;
            }
            if (found == null || found.Role != role || found.EndBulkhead == null)
                throw new InvalidOperationException($"Missing or invalid bay {id}.");
            if (!found.IsValid(out string reason)) throw new InvalidOperationException(reason);
            var grid = found.Blueprint;
            var connection = role == CorridorSegmentRole.Start ? found.ExitProfile : found.EntryProfile;
            if (grid == null || grid.LengthCells != SegmentLayoutProfile.Columns || grid.WidthCells != SegmentLayoutProfile.Lanes ||
                grid.CellSize != SegmentLayoutProfile.CellSize || found.Length != grid.LengthMeters ||
                grid.WidthMeters != connection.Width || connection.FloorElevation != 0f || connection.ProfileId != "standard" ||
                !found.Prefab.activeSelf || found.Prefab.GetComponent<CorridorSegmentInstance>() == null ||
                found.Prefab.GetComponent<GridSegmentAssembler>() == null)
                throw new InvalidOperationException($"Incompatible bay grid, prefab or connector for {id}.");
            return found;
        }

#if UNITY_EDITOR || DEBUG
        public bool PreviewStage(CampaignPlan plan, int index) =>
            Route != null && plan != null && GameBootstrap.ReloadCourse(plan.Open(index));

        public string ApproachFork()
        {
            if (Split == null || !Split.Pending || !enabled || ActiveArena != null ||
                !player.TryGetComponent(out MovementLabRespawner run) || run.ShowingResult ||
                run.RecoveryPending || player.GetComponent<Health>().IsDead)
                return "Need a live run with a pending split.";
            for (int i = 1; i < Split.ForkIndex; i++)
                if (Route.IsArena(i) && player.position.x < StartX + (i + .5f) * SplitJourney.Length)
                    return "Clear the preceding arena first.";
            while (nextPlanIndex <= Split.ForkIndex)
                if (!RetireRearAndCreateNext()) return FailureReason;
            run.MoveToCheckpoint(Split.ForkStart + 1f);
            return $"Split ahead. {Split.Directions}.";
        }

        public string ApproachReturn(bool bend)
        {
            if (Route == null || (!bend && Split == null) || (Split != null && !committed) ||
                !enabled || ActiveArena != null || !player.TryGetComponent(out MovementLabRespawner run) ||
                run.ShowingResult || run.RecoveryPending || player.GetComponent<Health>().IsDead)
                return "Complete the current encounter or choose a branch first.";
            if (bend && (Route.HasNext || Route.Bend == null))
                return "No bend available on this return.";
            float target = (bend ? BendStart : Split.JoinStart) + 1.5f;
            if (player.position.x >= target) return "Already at or past this checkpoint.";
            int index = bend ? Route.BendIndex : Split.JoinIndex(Split.Choice);
            for (int i = 1; i < index; ++i)
                if (Route.IsArena(i) && player.position.x < StartX + (i + .5f) * SplitJourney.Length)
                    return "Clear the preceding arena first.";
            while (nextPlanIndex <= index + 1)
                if (!RetireRearAndCreateNext()) return FailureReason;
            run.MoveToCheckpoint(target);
            return $"Approaching {Route.Id(index)}.";
        }

        public string ApproachNextArena()
        {
            if (Route == null || !enabled || ActiveArena != null || !player.TryGetComponent(out MovementLabRespawner run) ||
                run.ShowingResult || run.RecoveryPending || player.GetComponent<Health>().IsDead)
                return "Need a live generated run outside an encounter.";
            for (int i = 1; i < Route.Count - 1; ++i)
            {
                if (!Route.IsArena(i)) continue;
                float start = StartX + (i - .5f) * SegmentLayoutProfile.Columns * SegmentLayoutProfile.CellSize;
                if (player.position.x >= start + 2f) continue;
                if (Split != null && !committed && i + 1 > Split.ForkIndex)
                    return "Choose a branch first. Use fork.approach.";
                if (Split != null && Route.HasNext && i + 1 > Split.JoinIndex(Route.PathIndex) + 1)
                    return "Complete the current join before approaching another arena.";
                while (nextPlanIndex <= i + 1)
                    if (!RetireRearAndCreateNext()) return FailureReason;
                run.MoveToCheckpoint(start + .1f);
                return $"Approaching {Route.Id(i)}. Resume and cross the entry strip.";
            }
            return "No upcoming arena in this course.";
        }
#endif

        public bool ReplayCourse() => Route != null && GameBootstrap.ReloadCourse(Route.Restart(), Session);

        public bool NewCourse()
        {
            if (Route == null) return false;
            int seed = Guid.NewGuid().GetHashCode();
            if (seed == RunSeed) seed ^= 1;
            return StartCourse(Route.Level.Plan.Level, RunTier, seed);
        }

        public bool StartCourse(int level, int tier, int seed)
        {
            if (Route == null) return false;
            var next = runDefinition.GeneratePlayable(level, tier, seed);
            return GameBootstrap.ReloadCourse(next);
        }

        // Never allow an apparently playable run on a finite fragment of broken content.
        private void StopRun(string reason)
        {
            FailureReason = reason;
            enabled = false;
            if (player != null)
            {
                if (player.TryGetComponent(out PlayerMovementMotor motor))
                {
                    motor.enabled = false;
                }
                if (player.TryGetComponent(out Rigidbody body))
                {
                    body.constraints = RigidbodyConstraints.FreezeAll;
                }
            }
            AppLog.Error(LogSubsystem, reason, this);
        }

#if UNITY_EDITOR
        private string CatalogValidationMessage =>
            segmentCatalog == null || segmentCatalog.IsValid(out string reason) ? string.Empty : reason;
#endif
    }
}

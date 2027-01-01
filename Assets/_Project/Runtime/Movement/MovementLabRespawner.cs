using SphereCorridor.CameraSystem;
using SphereCorridor.Combat;
using SphereCorridor.Corridor;
using SphereCorridor.Corridor.Generation;
using SphereCorridor.Corridor.Grid;
using SphereCorridor.Enemies;
using SphereCorridor.Foundation;
using SphereCorridor.Progression;
using UnityEngine;

namespace SphereCorridor.Movement
{
    /// <summary>Scene-owned recovery. Keep the serialized component and its three existing references.</summary>
    [DefaultExecutionOrder(-150)]
    public sealed class MovementLabRespawner : MonoBehaviour
    {
        [SaintsField.Required("Assign the Rigidbody to respawn.")]
        [SerializeField] private Rigidbody body;
        [SerializeField] private Vector3 respawnPosition;
        [SerializeField] private float resetBelowY = -8f;

        private Health health;
        private PlayerMovementMotor motor;
        private PlayerWeaponController weapon;
        private PlayerInputReader input;
        private OverheadFollowCamera view;
        private Transform segments;
        private PlayerLives lives;
        private RespawnLocator locator;
        private Vector3 death;
        private bool fell;
        private bool relocate;
        private float timeBeforeResult;
        private bool useLives;
        private CorridorRunDefinition Policy => Corridor == null ? null : Corridor.RunDefinition;
        internal CorridorSegmentStreamer Corridor { get; private set; }

        public RunBonuses Bonuses { get; private set; }
        public int RemainingLives => lives?.Remaining ?? 0;
        public bool TryAddLives(int count) => !ShowingResult && lives != null && lives.TryAdd(count);
        public bool IsGameOver => lives != null && lives.Defeated;
        public bool RecoveryPending => lives != null && lives.Pending;
        public bool ShowingResult { get; private set; }
        public bool Won { get; private set; }
        public string SaveError { get; private set; }
        public bool VictorySaved { get; private set; }
        public float ElapsedSeconds { get; private set; }
        public string LastCause { get; private set; } = string.Empty;

        public void Configure(Rigidbody rigidbodyComponent, Vector3 position, float threshold)
        {
            body = rigidbodyComponent;
            respawnPosition = position;
            resetBelowY = threshold;
        }

        private void Start()
        {
            health = GetComponent<Health>();
            motor = GetComponent<PlayerMovementMotor>();
            weapon = GetComponent<PlayerWeaponController>();
            input = GetComponent<PlayerInputReader>();
            useLives = body != null && health != null;
            if (!useLives)
            {
                return;
            }

            lives = new PlayerLives(CorridorRunDefinition.DefaultLives);
            locator = new RespawnLocator(body, respawnPosition);
            health.Died += OnDeath;
            gameObject.AddComponent<PlayerRunView>().Bind(this, health, input);
        }

        internal void Bind(CorridorSegmentStreamer streamer, OverheadFollowCamera cameraController, Transform root)
        {
            Corridor = streamer;
            view = cameraController;
            if (view != null) view.ActiveCorridor = streamer;
            if (motor != null) motor.ActiveCorridor = streamer;
            if (weapon != null) weapon.ActiveCorridor = streamer;
            if (locator != null) locator.ActiveCorridor = streamer;
            segments = root;
            if (useLives)
            {
                locator.Split = streamer.Split;
                lives = new PlayerLives(streamer.Session?.EntryLives ?? Policy.StartingLives);
                var catalog = Policy.LevelProfile?.Hazards?.Bonuses;
                if (catalog != null && Bonuses == null)
                {
                    Bonuses = gameObject.AddComponent<RunBonuses>();
                    Bonuses.Initialize(health, weapon, new BonusInventory(catalog, streamer.Session?.EntryBonuses,
                        streamer.Route?.Level.Plan.Rewards));
                }
            }
        }

        internal void SwitchSplit(SphereCorridor.Corridor.Generation.SplitJourney split)
        {
            if (locator != null) locator.Split = split;
        }

        private float FallLimit => resetBelowY + (Corridor?.Split?.FloorY(body.position.x) ?? 0f);

        private void OnDeath(DamagePacket hit)
        {
            if (ShowingResult || !lives.TryLose())
            {
                return;
            }
            motor?.LeaveStation();
            motor?.ResetSurface();
            death = body.position;
            bool ejected = hit.Source != null && hit.Source.TryGetComponent<BoundaryOpening>(out var opening)
                && opening.IsBreach;
            fell = ejected || death.y < FallLimit;
            LastCause = ejected ? "Breccia laterale" : fell ? "Fall" : hit.DamageType == null ? "Integrity depleted" : hit.DamageType.DisplayName;
            relocate = false;
            if (weapon != null)
            {
                weapon.CancelBurst();
                weapon.enabled = false;
            }
            AppLog.Info("Run", $"Life lost ({LastCause}). Remaining: {RemainingLives}.", this);
        }

        private void FixedUpdate()
        {
            if (body == null || ShowingResult)
            {
                return;
            }
            if (!useLives)
            {
                // A standalone movement scene can be built without combat components.
                if (body.position.y < resetBelowY)
                {
                    Place(respawnPosition);
                }
                return;
            }

            ElapsedSeconds += Time.fixedDeltaTime;
            if (!health.IsDead && body.position.y < FallLimit)
            {
                health.ForceDeath(null, CombatFaction.Environment, null);
            }

            if (!health.IsDead && !relocate)
            {
                if (Corridor != null && Corridor.ReachedExit(body.position))
                {
                    Won = true;
                    LastCause = string.Empty;
                    ClearEncounterShots();
                    ShowResult();
                    SaveVictory();
                    AppLog.Info("Run", $"Level complete. Seed {Corridor.RunSeed}, lives {RemainingLives}.", this);
                    return;
                }
                if (motor != null && motor.IsGrounded)
                {
                    locator.Remember(body.position);
                }
                return;
            }

            if (IsGameOver)
            {
                ShowResult();
                return;
            }

            Vector3 from = relocate ? body.position : death;
            float approach = Policy == null ? CorridorRunDefinition.DefaultApproach : Policy.JumpApproachDistance;
            Vector3 point;
            if (Corridor != null && Corridor.ActiveArena != null)
            {
                // Both the guardian and the rear gate are outside this continuous safe deck.
                point = Corridor.ActiveArena.RecoveryPoint(from, respawnPosition.y);
            }
            else if (!locator.TryLocate(from, !relocate && fell, approach, segments != null, out point))
            {
                AppLog.Error("Run", "No safe loaded floor for recovery. Retry this seed.", this);
                LastCause = "No safe floor available";
                ShowResult();
                return;
            }

            ClearEncounterShots();
            Place(point);
            if (motor != null)
            {
                motor.ClearBufferedJump();
            }
            if (input != null)
            {
                input.SetSuspended(true);
                input.SetSuspended(false);
            }
            if (weapon != null)
            {
                weapon.CancelBurst();
                weapon.enabled = true;
            }
            health.Revive(Policy == null ? CorridorRunDefinition.DefaultProtection : Policy.RespawnProtectionSeconds);
            lives.CompleteRespawn();
            relocate = false;
            locator.Reset(point);
            AppLog.Info("Run", $"Local recovery at {point}. Remaining: {RemainingLives}.", this);
        }

        private void Place(Vector3 point)
        {
            motor?.ResetSurface();
            if (motor != null) motor.ResetDeckSpeed();
            body.position = point;
            body.rotation = Quaternion.identity;
            if (!body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
            if (view != null)
            {
                view.RecenterAfterRespawn(point.x);
            }
        }

        internal void ClearEncounterShots()
        {
            if (motor != null) motor.LeaveStation();
            if (weapon != null && weapon.Factory is ProjectilePoolFactory pool)
            {
                pool.RecallAll();
            }
            if (segments == null)
            {
                return;
            }
            foreach (var projectile in segments.GetComponentsInChildren<ProjectileInstance>())
            {
                projectile.Recall();
            }
            foreach (var trap in segments.GetComponentsInChildren<ClosingWallTrap>()) trap.Release();
            foreach (var device in segments.GetComponentsInChildren<DeckMechanism>()) device.Recover(body.position);
            foreach (var panel in segments.GetComponentsInChildren<FloorPanel>()) panel.RecoverPhase();
            foreach (var drone in segments.GetComponentsInChildren<SentryController>())
            {
                drone.CancelAim();
            }
        }

        internal void SaveVictory()
        {
            if (!Won || VictorySaved || Corridor?.Session == null) return;
            try
            {
                VictorySaved = Corridor.Session.TryWin(Corridor.Route.Level.Plan.Stage, RemainingLives, Bonuses?.Inventory);
                SaveError = VictorySaved ? null : "Tappa già registrata o fuori sequenza.";
            }
            catch (System.Exception ex) when (CampaignSession.Recoverable(ex))
            {
                SaveError = ex.Message;
                AppLog.Warning("Campaign", $"Victory pending. {SaveError}", this);
            }
        }

        private void ShowResult()
        {
            ShowingResult = true;
            if (!body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
            if (weapon != null)
            {
                weapon.enabled = false;
            }
            if (motor != null)
            {
                motor.enabled = false;
            }
            if (input != null)
            {
                input.EnableResultInput();
            }
            timeBeforeResult = Time.timeScale;
            Time.timeScale = 0f;
        }

        private void OnDestroy()
        {
#if UNITY_EDITOR || DEBUG
            if (testShield != null) Destroy(testShield);
#endif
            if (health != null)
            {
                health.Died -= OnDeath;
            }
            if (ShowingResult)
            {
                Time.timeScale = timeBeforeResult;
            }
        }

#if UNITY_EDITOR || DEBUG
        private ShieldDefinition testShield;
        private DamageShield testLayer;

        public string GiveBonus(string id)
        {
            if (Bonuses == null || Corridor.Session != null || ShowingResult) return "Use a standalone test run.";
            var rule = Bonuses.Inventory.Catalog.Find(id);
            if (rule == null) return "Use a bonus ID from StandardBonuses.";
            return Bonuses.Collect(rule) ? rule.Label : "Full, incompatible or inactive.";
        }

        public bool DebugShield(int capacity)
        {
            if (capacity < 0 || capacity > 99 || health == null || health.IsDead || ShowingResult ||
                (health.Shield != null && health.Shield != testLayer)) return false;
            if (capacity == 0) { health.EquipShield(null); return true; }
            if (testShield == null) testShield = ScriptableObject.CreateInstance<ShieldDefinition>();
            if (testLayer == null) testLayer = gameObject.AddComponent<DamageShield>();
            testShield.Configure(capacity, null);
            testLayer.Configure(testShield);
            health.EquipShield(testLayer);
            return true;
        }

        public string WallTrapInfo(int lane = -1)
        {
            if (Corridor == null || segments == null || ShowingResult || health == null || health.IsDead)
                return "No active player.";
            if (lane < -1 || lane >= SegmentLayoutProfile.Lanes) return "Use lane 0-5.";
            if (lane >= 0 && (Corridor.Session != null || Corridor.ActiveArena != null || Corridor.CurrentSegmentNumber > 2))
                return "Use a single run in the launch bay.";
            ClosingWallTrap nearest = null;
            foreach (var trap in segments.GetComponentsInChildren<ClosingWallTrap>())
            {
                if (trap.transform.position.x < body.position.x - 2f ||
                    (lane >= 0 && trap.GetComponentInParent<CorridorSegmentInstance>().SequenceNumber != 1)) continue;
                if (nearest == null || trap.transform.position.x < nearest.transform.position.x) nearest = trap;
            }
            if (nearest == null) return "No closing walls in the requested stretch.";
            if (lane >= 0)
            {
                float start = nearest.transform.position.x - nearest.TriggerDistance - 1f;
                if (nearest.Phase != ClosingWallPhase.Ready || body.position.x >= start)
                    return "Already in range. Use run.retry.";
                float offset = (lane + .5f - SegmentLayoutProfile.Lanes * .5f) * SegmentLayoutProfile.CellSize;
                MoveToCheckpoint(start, nearest.transform.position.z + offset);
            }
            return $"Closing walls | {nearest.Phase} | {nearest.WarningLeft:0.00}s | " +
                $"extension {nearest.Extension:P0} | contact {nearest.Hit} | crushed {nearest.Crushed}";
        }

        public string ApproachSquad()
        {
            if (Corridor == null || Corridor.Session != null || Corridor.ActiveArena != null ||
                Corridor.CurrentSegmentNumber > 2 || ShowingResult || health == null || health.IsDead)
                return "Use a single run in the launch bay.";
            foreach (var segment in Corridor.LiveSegments)
            {
                if (segment == null || segment.SequenceNumber != 1 ||
                    !segment.TryGetComponent(out GridSegmentAssembler grid)) continue;
                SentryController helper = null, guard = null;
                foreach (var unit in grid.GetComponentsInChildren<SentryController>())
                {
                    if (unit.Role != SquadRole.Armed) helper = unit;
                    else if (unit.Style == PatrolStyle.Sweep) guard = unit;
                }
                if (helper == null) break;
                float start = segment.StartX + grid.Blueprint.SafeEntryColumns * grid.Blueprint.CellSize - .5f;
                if (helper.Active || body.position.x >= start) return "Already in range. Use run.retry.";
                var align = guard != null && helper.Role != SquadRole.Scout ? guard : helper;
                float centre = segment.transform.position.z;
                MoveToCheckpoint(start, Mathf.Clamp(align.transform.position.z, centre - 4.5f, centre + 4.5f));
                return $"{helper.Role} | run.segment 1 | enemy.status";
            }
            return "Try run.start 30 1 39, 32 1 12 or 35 1 34.";
        }

        public string ApproachTracker(bool simulateReport = false)
        {
            if (Corridor == null || Corridor.Session != null || Corridor.ActiveArena != null ||
                Corridor.CurrentSegmentNumber > 2 || ShowingResult || health == null || health.IsDead)
                return "Use a single run in the launch bay.";
            foreach (var segment in Corridor.LiveSegments)
            {
                if (segment == null || segment.SequenceNumber != 1) continue;
                foreach (var enemy in segment.GetComponentsInChildren<SentryController>())
                {
                    if (enemy.Style != PatrolStyle.Hunt) continue;
                    Vector3 point = enemy.transform.position;
                    float start = point.x - enemy.Range - .5f;
                    if (simulateReport && segment.TryGetComponent(out GridSegmentAssembler source))
                        start = segment.StartX + source.Blueprint.SafeEntryColumns * source.Blueprint.CellSize + .5f;
                    if (enemy.Active || body.position.x >= start) return "Already in range. Use run.retry.";
                    float offset = enemy.Stats.Has(ElementParameter.RamSpeed) ? 0f :
                        (point.z > segment.transform.position.z ? -3f : 3f);
                    if (simulateReport)
                    {
                        if (!segment.TryGetComponent(out GridSegmentAssembler grid)) break;
                        MoveToCheckpoint(start, point.z + offset);
                        grid.SimulateSighting(body.position);
                        return "Simulated ally report for 1.2 s. Brake and inspect enemy.status.";
                    }
                    MoveToCheckpoint(start, point.z + offset);
                    return $"{enemy.Stats.Id} | {enemy.Range:F1} m | enemy.status";
                }
            }
            return "Try run.start 22 1 18 or run.start 28 1 76.";
        }

        public string ApproachStation()
        {
            if (Corridor == null || Corridor.Session != null || Corridor.ActiveArena != null ||
                Corridor.CurrentSegmentNumber > 2 || ShowingResult || health == null || health.IsDead)
                return "Use a single run in the launch bay.";
            foreach (var segment in Corridor.LiveSegments)
            {
                if (segment == null || segment.SequenceNumber != 1 ||
                    !segment.TryGetComponent(out GridSegmentAssembler grid) || grid.Exterior == null) continue;
                var port = grid.Exterior.Station;
                if (port == null || !port.Available || grid.Exterior.Phase != StrafePhase.Waiting) break;
                var entry = port.transform.position - port.Axis * 1.18f;
                MoveToCheckpoint(entry.x - 3.5f, entry.z);
                return $"{port.Cycle.Kind} | {port.Cycle.Duration:F1}s | Interact to dock.";
            }
            return "No fresh station in traversal one. Try run.start 18 1 39.";
        }

        public string ApproachExterior()
        {
            if (Corridor == null || Corridor.Session != null || Corridor.ActiveArena != null ||
                Corridor.CurrentSegmentNumber > 2 || ShowingResult || health == null || health.IsDead)
                return "Use a single run in the launch bay.";
            foreach (var segment in Corridor.LiveSegments)
            {
                if (segment == null || segment.SequenceNumber != 1 ||
                    !segment.TryGetComponent(out GridSegmentAssembler grid) || grid.Exterior == null) continue;
                var drone = grid.Exterior;
                float position = drone.IsFlyby ? drone.LaunchX : drone.transform.position.x - drone.Range;
                if (drone.Phase != StrafePhase.Waiting || position <= body.position.x)
                    return "Already in range. Use run.retry to repeat.";
                MoveToCheckpoint(position);
                if (drone.Station != null || drone.IsFlyby)
                    body.linearVelocity = Vector3.right * Corridor.RunDefinition.Traversal.Cruise;
                if (drone.IsFlyby) return $"Vespa Raider | {(drone.Side > 0 ? "Far" : "Near")} | drone.status";
                return $"Exterior approach | {(drone.Side > 0 ? "Far" : "Near")} | range {drone.Range} m";
            }
            return "No exterior drone in traversal one.";
        }

        public string TurretInfo(bool approach)
        {
            if (Corridor == null || segments == null || ShowingResult || health == null || health.IsDead)
                return "No active player.";
            if (approach && (Corridor.Session != null || Corridor.ActiveArena != null || Corridor.CurrentSegmentNumber > 2))
                return "Use a single run in the launch bay.";
            CorridorTurret nearest = null;
            foreach (var target in segments.GetComponentsInChildren<CorridorTurret>())
            {
                if (target.transform.position.x <= body.position.x ||
                    (approach && target.GetComponentInParent<CorridorSegmentInstance>().SequenceNumber != 1))
                    continue;
                if (nearest == null || target.transform.position.x < nearest.transform.position.x)
                    nearest = target;
            }
            if (nearest == null) return "No turret ahead in the requested stretch.";
            if (approach)
            {
                Vector3 point = nearest.transform.position;
                if (nearest.Active || point.x - nearest.Range <= body.position.x)
                    return "Already in range. Use run.retry to repeat.";
                MoveToCheckpoint(point.x - nearest.Range, point.z);
            }
            return $"{nearest.WeaponId} | volley {nearest.VolleySize} | locked {nearest.Locked} | " +
                $"pending {nearest.PendingShots} | fired {nearest.ShotsFired}";
        }

        public string EnemyStatus()
        {
            if (segments == null || motor == null) return "No active run.";
            string text = $"Web {motor.WebFactor:P0} | throttle {motor.ForwardFactor:P0}";
            foreach (var enemy in segments.GetComponentsInChildren<SentryController>())
            {
                if (enemy.Role != SquadRole.Armed)
                {
                    text += $"\n{enemy.Stats?.Id} | {enemy.Role} | {enemy.Hunting} | linked {enemy.Linked}";
                    if (enemy.Role == SquadRole.Support) text += $" | repairs left {enemy.RepairsLeft}";
                    continue;
                }
                float distance = enemy.transform.position.x - body.position.x;
                text += $"\n{enemy.Stats?.Id} {distance:F1} m | {enemy.Style} | {enemy.Gun.StableId} | " +
                    $"move {enemy.Repositioning} | warning {enemy.Charging} | emitted {enemy.ShotsFired}";
                if (enemy.Hunting.HasValue)
                    text += $" | Unity Behavior · {enemy.Hunting} memory {enemy.MemoryRemaining:F2}s | dx {enemy.PursuitOffset:F2} m" +
                        $" | behind {enemy.Trailing} | path {enemy.UsingPath} | ram {enemy.Ramming} | launched {enemy.Launched}";
                if (enemy.ChargeLimit > 0)
                    text += $" | attempts {enemy.ChargesUsed}/{enemy.ChargeLimit} | recovery {enemy.RecoveryLeft:F2}s";
                if (enemy.SecondPhase) text += enemy.ChangingPhase ? " | phase change" : " | phase II";
            }
            return text;
        }

        public string ApproachTile(string id)
        {
            // A diagnostic shortcut for the first live stretch only. No campaign or route skips.
            if (Corridor == null || segments == null || Corridor.Session != null ||
                Corridor.ActiveArena != null || ShowingResult || health == null || health.IsDead ||
                Corridor.CurrentSegmentNumber > 2)
                return "Start an untracked run and stay in the launch bay.";
            foreach (var device in segments.GetComponentsInChildren<DeckMechanism>())
            {
                if (device.Id != id || device.Disabled ||
                    device.GetComponentInParent<CorridorSegmentInstance>().SequenceNumber != 1 ||
                    device.transform.position.x < body.position.x + 2f) continue;
                var centre = device.transform.position;
                float target = centre.z + (device.Kind == Mechanism.HingedPlate ? 1f : 0f);
                MoveToCheckpoint(centre.x - Mathf.Min(12f, device.HalfLength + 9f), target);
                return $"Approaching {id} at {centre}. {device.Cue}";
            }
            if (id == "return_panel")
            {
                foreach (var surface in segments.GetComponentsInChildren<ReturnSurface>())
                {
                    if (surface.GetComponent<DeckMechanism>() != null ||
                        surface.GetComponentInParent<CorridorSegmentInstance>().SequenceNumber != 1 ||
                        surface.transform.position.x < body.position.x + 2f) continue;
                    var point = surface.transform.position;
                    MoveToCheckpoint(point.x - 7f, 0f);
                    return $"Reflector at {point}. Equip both side slots and fire across the corridor.";
                }
            }
            FloorPanel chosen = null;
            foreach (var panel in segments.GetComponentsInChildren<FloorPanel>())
            {
                if (panel.Tile.StableId != id || panel.Collapsed || panel.Armed ||
                    panel.GetComponentInParent<CorridorSegmentInstance>().SequenceNumber != 1 ||
                    panel.transform.position.x < body.position.x + 2f) continue;
                if (chosen == null || chosen.transform.position.x > panel.transform.position.x)
                    chosen = panel;
            }
            if (chosen == null) return "No matching tile ahead in segment one. Use run.segment 1.";
            var position = chosen.transform.position;
            MoveToCheckpoint(position.x - (chosen.Tile.Effect == FloorEffect.Phase ? 11f : 2f), position.z);
            return $"Approaching {id} at {position}.";
        }

        internal void MoveToCheckpoint(float x, float? lane = null)
        {
            ClearEncounterShots();
            var split = Corridor?.Split;
            Vector3 point = new Vector3(x, respawnPosition.y + (split?.FloorY(x) ?? 0f),
                lane ?? split?.CorridorAt(x).Centre ?? Corridor?.BendOffset(x) ?? 0f);
            Place(point);
            locator.Reset(point);
            motor.ResetSurface();
            motor.ClearBufferedJump();
            weapon.CancelBurst();
            relocate = false;
        }

        public bool DebugLives(int count)
        {
            if (count < 1 || count > 99 || !useLives || health.IsDead || ShowingResult)
            {
                return false;
            }
            lives = new PlayerLives(count);
            return true;
        }

        public bool DebugRespawn()
        {
            if (!useLives || health.IsDead || ShowingResult)
            {
                return false;
            }
            relocate = true;
            return true;
        }
#endif
    }
}

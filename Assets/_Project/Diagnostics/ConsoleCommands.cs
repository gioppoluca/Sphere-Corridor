using System;
using System.Text;
using System.Linq;
using IngameDebugConsole;
using SphereCorridor.Movement;
using SphereCorridor.Combat;
using SphereCorridor.Corridor;
using SphereCorridor.Corridor.Generation;
using SphereCorridor.Corridor.Grid;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SphereCorridor.Diagnostics
{
    /// <summary>Commands act on the attached run only. The console prints the return value.</summary>
    public sealed class ConsoleCommands
    {
        private const string NoRun = "No active run. Select Start Run in the main menu.";
        private readonly (string Name, string Description, Func<string> Read)[] commands;
        private bool registered;

        internal ConsoleScene Scene { get; set; }
        private CorridorSegmentStreamer Corridor => Scene == null ? null : Scene.Corridor;

        public ConsoleCommands()
        {
            commands = new (string, string, Func<string>)[]
            {
                ("game.info", "Game and engine versions, platform and scene", GameInfo),
                ("run.info", "Seed, generator, catalog version and difficulty", RunInfo),
                ("fork.status", "Show routes, choice and return", ForkStatus),
                ("run.plan", "Ordered segment IDs", RunPlan),
                ("corridor.status", "Streaming state and counters", CorridorStatus),
                ("player.status", "Position, speed and ground contact", PlayerStatus),
                ("input.status", "Connected devices and input mode", InputStatus),
                ("combat.status", "Integrity, weapon and shots", CombatStatus),
                ("pool.status", "Projectile counts, peak usage and growth since prewarm", PoolStatus)
            };
        }

        internal void Register()
        {
            if (registered || !Debug.isDebugBuild)
            {
                return;
            }
            foreach (var entry in commands)
            {
                DebugLogConsole.AddCommand<string>(entry.Name, entry.Description, entry.Read);
            }
#if UNITY_EDITOR || DEBUG
            DebugLogConsole.AddCommand<int, int, int, string>("run.start", "Load a generated level: level tier seed.", StartRun);
            DebugLogConsole.AddCommand<int, int, string, int, string>("campaign.plan",
                "Prepare a campaign. Length, tier, mood, seed.", PlanCampaign, "length", "tier", "mood", "seed");
            DebugLogConsole.AddCommand<int, string>("campaign.play", "Play a prepared stage.", PlayStage);
            DebugLogConsole.AddCommand<int, string>("campaign.stage", "Inspect a prepared stage.", ShowStage);
            DebugLogConsole.AddCommand<string>("campaign.status", "Show plan and active stage.", ShowCampaign);
            DebugLogConsole.AddCommand<string>("fork.approach", "Move to the upcoming split",
                () => Corridor == null ? NoRun : Corridor.ApproachFork());
            DebugLogConsole.AddCommand<string>("join.approach", "Move to the chosen return",
                () => Corridor == null ? NoRun : Corridor.ApproachReturn(false));
            DebugLogConsole.AddCommand<string>("bend.status", "Inspect the curved segment.", BendStatus);
            DebugLogConsole.AddCommand<string>("bend.approach", "Move to the shared bend",
                () => Corridor == null ? NoRun : Corridor.ApproachReturn(true));
            DebugLogConsole.AddCommand<string>("arena.approach", "Move to the next arena threshold.", Approach);
            DebugLogConsole.AddCommand<string>("arena.status", "Show the encounter state.", ArenaStatus);
            DebugLogConsole.AddCommand<string>("run.retry", "Restart this exact course.", RetryRun);
            DebugLogConsole.AddCommand<string>("run.new", "New seed, same level and tier.", NewRun);
            DebugLogConsole.AddCommand<int, string>("run.segment", "Inspect an ordinary segment (1-based).", SegmentInfo);
            DebugLogConsole.AddCommand<string, string>("balance.show", "Resolved parameters for an element ID.", ElementInfo);
            DebugLogConsole.AddCommand<string, string>("bonus.give", "Test run only. repair, shield, laser, spread, broadside.",
                id => Recovery == null ? NoRun : Recovery.GiveBonus(id));
            DebugLogConsole.AddCommand<string>("bonus.status", "Bonus inventory and transfer policy.", BonusStatus);
            DebugLogConsole.AddCommand<int, string>("player.shield", "Equip a temporary test shield (0 removes it).",
                count => Recovery == null ? NoRun : Recovery.DebugShield(count) ? TileStatus() : "Use 0-99 with a living test player.");
            DebugLogConsole.AddCommand<string, string>("tile.approach", "Approach a tile, mechanism or reflector in the first segment of a single run.",
                id => Recovery == null ? NoRun : Recovery.ApproachTile(id));
            DebugLogConsole.AddCommand<string>("squad.approach", "Approach the squad in traversal one.",
                () => Recovery == null ? NoRun : Recovery.ApproachSquad());
            DebugLogConsole.AddCommand<string>("tracker.report", "Simulate one ally sighting on the first stretch.",
                () => Recovery == null ? NoRun : Recovery.ApproachTracker(true));
            DebugLogConsole.AddCommand<string>("tracker.approach", "Align with a Tracker in traversal one.",
                () => Recovery == null ? NoRun : Recovery.ApproachTracker());
            DebugLogConsole.AddCommand<string>("station.approach", "Align with a station in traversal one.",
                () => Recovery == null ? NoRun : Recovery.ApproachStation());
            DebugLogConsole.AddCommand<string>("drone.approach", "Align with the first exterior encounter in traversal one.",
                () => Recovery == null ? NoRun : Recovery.ApproachExterior());
            DebugLogConsole.AddCommand<string>("enemy.status", "Live patrols, weapons and movement effects.",
                () => Recovery == null ? NoRun : Recovery.EnemyStatus());
            DebugLogConsole.AddCommand<string>("drone.status", "Side, pass, direction, shots and phase.", DroneStatus);
            DebugLogConsole.AddCommand<string>("wall.probe", "Check active windows, panels and breaches without damage.", ProbeWalls);
            DebugLogConsole.AddCommand<int, string>("trap.approach", "Align with a wall trap in traversal one. Lane 0-5.",
                lane => Recovery == null ? NoRun : Recovery.WallTrapInfo(lane));
            DebugLogConsole.AddCommand<string>("trap.status", "Show closing wall state.",
                () => Recovery == null ? NoRun : Recovery.WallTrapInfo());
            DebugLogConsole.AddCommand<string>("turret.approach", "Align with a turret in the first single-run stretch.",
                () => Recovery == null ? NoRun : Recovery.TurretInfo(true));
            DebugLogConsole.AddCommand<string>("turret.status", "Inspect the next loaded turret.",
                () => Recovery == null ? NoRun : Recovery.TurretInfo(false));
            DebugLogConsole.AddCommand<string, string>("hazard.hints",
                "Hazard display for this run. auto, on, off, warnings, timers, animations or status.", HazardHints);
            DebugLogConsole.AddCommand<string>("tile.status", "Contact, grip, alarm and shield.", TileStatus);
            DebugLogConsole.AddCommand<int, string>("player.lives", "Set total lives remaining, including this one (1-99).", Lives);
            DebugLogConsole.AddCommand<string>("player.kill", "Lose one life, bypassing protection.", Kill);
            DebugLogConsole.AddCommand<float, string>("player.damage", "Receive normal damage of the equipped weapon type.", Hit);
            DebugLogConsole.AddCommand<string>("player.respawn", "Recover without consuming a life.", Respawn);
            DebugLogConsole.AddCommand<float, float, string>("damage.bonus", "Flat amount and seconds. Zero seconds lasts for this run.", Flat);
            DebugLogConsole.AddCommand<float, float, string>("damage.percent", "Percentage and seconds. Zero seconds lasts for this run.", Percent);
            DebugLogConsole.AddCommand<string>("damage.clear", "Remove both debug bonuses.", Clear);
            DebugLogConsole.AddCommand<string>("damage.status", "Show the next shot and damage received modifiers.", DamageStatus);
            DebugLogConsole.AddCommand<string, int, string>("vfx.shot", "Front plasma preview. sonic or bolt, power 1-3.", PreviewPulse);
            DebugLogConsole.AddCommand<int, string>("vfx.speed", "Travel speed 8-80 m/s or 0 for preset.", PreviewSpeed);
            DebugLogConsole.AddCommand<string>("vfx.off", "Restore normal fire.", PreviewOff);
            DebugLogConsole.AddCommand<string>("vfx.status", "Show the selected shot.", PreviewStatus);
            DebugLogConsole.AddCommand<string, string>("weapon.kit", "Ring loadout. demo, base or status.", Kit);
            DebugLogConsole.AddCommand<string, string>("weapon.spread",
                "Add two diagonal shots for this run. Use on (45 degrees), off, status or 1-89.", Spread);
#endif
            registered = true;
        }

        internal void Unregister()
        {
            if (!registered)
            {
                return;
            }
            foreach (var entry in commands)
            {
                DebugLogConsole.RemoveCommand(entry.Name);
            }
#if UNITY_EDITOR || DEBUG
            DebugLogConsole.RemoveCommand("run.start");
            DebugLogConsole.RemoveCommand("campaign.plan");
            DebugLogConsole.RemoveCommand("campaign.stage");
            DebugLogConsole.RemoveCommand("campaign.play");
            DebugLogConsole.RemoveCommand("campaign.status");
            DebugLogConsole.RemoveCommand("fork.approach");
            DebugLogConsole.RemoveCommand("join.approach");
            DebugLogConsole.RemoveCommand("bend.status");
            DebugLogConsole.RemoveCommand("bend.approach");
            DebugLogConsole.RemoveCommand("arena.approach");
            DebugLogConsole.RemoveCommand("arena.status");
            DebugLogConsole.RemoveCommand("run.retry");
            DebugLogConsole.RemoveCommand("run.new");
            DebugLogConsole.RemoveCommand("run.segment");
            DebugLogConsole.RemoveCommand("balance.show");
            DebugLogConsole.RemoveCommand("bonus.give");
            DebugLogConsole.RemoveCommand("bonus.status");
            DebugLogConsole.RemoveCommand("player.shield");
            DebugLogConsole.RemoveCommand("tile.approach");
            DebugLogConsole.RemoveCommand("squad.approach");
            DebugLogConsole.RemoveCommand("tracker.report");
            DebugLogConsole.RemoveCommand("tracker.approach");
            DebugLogConsole.RemoveCommand("station.approach");
            DebugLogConsole.RemoveCommand("drone.approach");
            DebugLogConsole.RemoveCommand("enemy.status");
            DebugLogConsole.RemoveCommand("drone.status");
            DebugLogConsole.RemoveCommand("wall.probe");
            DebugLogConsole.RemoveCommand("trap.approach");
            DebugLogConsole.RemoveCommand("trap.status");
            DebugLogConsole.RemoveCommand("turret.approach");
            DebugLogConsole.RemoveCommand("turret.status");
            DebugLogConsole.RemoveCommand("hazard.hints");
            DebugLogConsole.RemoveCommand("tile.status");
            DebugLogConsole.RemoveCommand("player.lives");
            DebugLogConsole.RemoveCommand("player.kill");
            DebugLogConsole.RemoveCommand("player.damage");
            DebugLogConsole.RemoveCommand("player.respawn");
            DebugLogConsole.RemoveCommand("damage.bonus");
            DebugLogConsole.RemoveCommand("damage.percent");
            DebugLogConsole.RemoveCommand("damage.clear");
            DebugLogConsole.RemoveCommand("damage.status");
            DebugLogConsole.RemoveCommand("vfx.shot");
            DebugLogConsole.RemoveCommand("vfx.speed");
            DebugLogConsole.RemoveCommand("vfx.off");
            DebugLogConsole.RemoveCommand("vfx.status");
            DebugLogConsole.RemoveCommand("weapon.kit");
            DebugLogConsole.RemoveCommand("weapon.spread");
#endif
            registered = false;
        }

        private static string GameInfo()
        {
            string mode = Application.isEditor ? "Editor" : "Development";
            return $"{Application.productName} {Application.version} | Unity {Application.unityVersion} | " +
                   $"{Application.platform} | {mode} | {SceneManager.GetActiveScene().name}";
        }

        public string RunInfo()
        {
            if (Corridor == null)
            {
                return NoRun;
            }
            if (!string.IsNullOrEmpty(Corridor.FailureReason)) return Corridor.FailureReason;
            if (Corridor.Route != null)
            {
                var recording = Corridor.Route.Level;
                if (Corridor.Split != null)
                {
                    var route = Corridor.Route;
                    return $"Seed {Corridor.RunSeed} | Tier {Corridor.RunTier} | Level {recording.Plan.Level} | " +
                        $"Graph {route.Graph.Nodes.Count} nodes | {route.Graph.Edges.Count} edges\n{ForkStatus()}" +
                        $"\nArenas +{Corridor.RunDefinition.Arena?.ExtraRisk(recording.Plan) ?? 0L}\nRun {route.Identity}";
                }
                var ordinary = recording.SpentRisk;
                long extra = Corridor.RunDefinition.Arena?.ExtraRisk(recording.Plan) ?? 0L;
                return $"Seed {Corridor.RunSeed} | Generator {Corridor.GeneratorVersion} | Content {Corridor.ContentVersion} | " +
                    $"Tier {Corridor.RunTier} | Level {recording.Plan.Level} | Segments {Corridor.PlannedSegmentCount} | " +
                    $"Risk {ordinary}/{recording.Plan.TotalRisk} | Overrun {recording.OverrunRisk} | Arenas +{extra} | Combined {ordinary + extra}" +
                    $"\nGraph {recording.Graph.Nodes.Count} nodes | {recording.Graph.Edges.Count} edges" +
                    $"\nRun {recording.RunHash}\nLayout {recording.LayoutHash}";
            }
            CorridorRunDefinition run = Corridor.RunDefinition;
            if (run == null)
            {
                return "Run definition missing.";
            }
            return $"Seed {run.Seed} | Generator {run.GeneratorVersion} | Content {run.ContentVersion} | " +
                   $"Tier {run.DifficultyTier} | Segments {run.SegmentCount} | Repeat {run.RepeatForDevelopment}";
        }

        public string RunPlan()
        {
            if (Corridor == null)
            {
                return NoRun;
            }
            return string.IsNullOrEmpty(Corridor.FailureReason) ? Corridor.PlanSequence : Corridor.FailureReason;
        }

        public string CorridorStatus()
        {
            var stream = Corridor;
            if (stream == null)
            {
                return NoRun;
            }
            string state = !string.IsNullOrEmpty(stream.FailureReason) ? $"Stopped ({stream.FailureReason})" :
                stream.PlannedSegmentCount == 0 ? "Not planned" :
                Scene.StreamingEnabled ? "Ready" : "Disabled";
            if (stream.Split != null && stream.Split.Pending)
                return $"{state} | Current {stream.CurrentSegmentId} | Active {stream.ActiveSegmentCount} | " +
                    $"Created {stream.CreatedSegmentCount} | Progress {stream.Progress:P0} | Seed {stream.RunSeed}\n{ForkStatus()}";
            return $"{state} | Current {stream.CurrentSegmentId} | Active {stream.ActiveSegmentCount} | " +
                   $"Created {stream.CreatedSegmentCount} | Position {stream.CurrentSegmentNumber}/{stream.PlannedSegmentCount} | Progress {stream.Progress:P0} | Finish X {stream.FinishX:0.##} | " +
                   $"Plan {stream.PlannedSegmentCount} | Seed {stream.RunSeed}";
        }

        public string PlayerStatus()
        {
            if (Scene == null || Scene.Player == null)
            {
                return NoRun;
            }
            var player = Scene.Player;
            return $"Position {player.transform.position:F2} | Forward {player.CurrentSpeed:F2} m/s | " +
                   $"Lateral {player.LateralSpeed:F2} m/s | Vertical {player.VerticalSpeed:F2} m/s | Grounded {player.IsGrounded}";
        }

        public string InputStatus()
        {
            var result = new StringBuilder("Devices");
            foreach (InputDevice device in InputSystem.devices)
            {
                result.Append(" | ").Append(device.displayName);
            }
            if (Scene != null && Scene.Input != null)
            {
                var input = Scene.Input;
                result.Append(input.Prompts.UsingGamepad ? " | Gamepad" : " | Keyboard/Mouse");
                result.Append(input.IsSuspended ? " | Gameplay input suspended" : " | Gameplay input active");
            }
            return result.ToString();
        }

        private string BendStatus()
        {
            var route = Corridor?.Route;
            if (route?.Bend == null) return "No S bend in this course.";
            var segment = route.Ordinary(route.BendIndex);
            var result = new StringBuilder(route.Id(route.BendIndex));
            result.Append($" | S mirror {route.Bend.Mirror} | risk {segment.Spent}/{segment.Budget}");
            result.Append($" | geometry rejections {segment.CurveSkips}");
            foreach (var item in segment.Placements)
                result.Append($"\n{item.Rule.Id} [{item.Column},{item.Lane}]");
            return result.ToString();
        }

        private string ForkStatus()
        {
            var split = Corridor?.Split;
            if (split == null) return "No playable split in this course.";
            var route = split.Selected;
            string state = split.Pending ? "pending" : ((char)('A' + split.Choice)).ToString();
            string result = $"Split {state} | {route.Region.TemplateId} | {route.Region.Fork.Id}/{route.Branches.Regions.Count}" +
                $" | history {route.History(split.Pending)} | S {route.Branches.Bend != null} | lock X {split.CommitX:F1} | {split.Directions}";
            for (int i = 0; i < split.ExitCount; ++i)
            {
                long budget = 0;
                foreach (var node in route.Region.Branches[i]) budget += node.OrdinaryBudget;
                var variant = split.RouteFor(i).Path.Variant;
                result += $"\n{(char)('A' + i)} {route.Region.Branches[i].Count} segments | budget {budget} | {variant.Id}" +
                    $" | Y {split.Elevation(i):F2} | arc {variant.Geometry.ReturnShape.TravelLength:F1} m";
            }
            return result + (split.IsVertical ? $" | jump X {split.JumpMark:F1}" : "");
        }

#if UNITY_EDITOR || DEBUG
        private MovementLabRespawner Recovery => Scene == null || Scene.Player == null ? null :
            Scene.Player.GetComponent<MovementLabRespawner>();

        private string Approach() => Corridor == null ? NoRun : Corridor.ApproachNextArena();

        private string ArenaStatus()
        {
            if (Corridor == null) return NoRun;
            var arena = Corridor.ActiveArena;
            return arena == null ? "Outside arena." :
                $"{arena.Title} | {arena.State.Phase} | HP {arena.Integrity:0.#}/{arena.Maximum:0.#} | Charging {arena.Charging}";
        }

        private string DroneStatus()
        {
            if (Corridor == null) return NoRun;
            var report = new StringBuilder();
            foreach (var segment in Corridor.LiveSegments)
            {
                if (segment == null || !segment.TryGetComponent(out GridSegmentAssembler grid) ||
                    grid.Exterior == null) continue;
                var drone = grid.Exterior;
                report.AppendLine($"#{segment.SequenceNumber} {(drone.IsFlyby ? "Vespa Raider" : "Vespa")} {(drone.Side > 0 ? "Far" : "Near")} " +
                    $"{(drone.Slope == 0 ? "normal" : "diagonal")} | {drone.Phase} {drone.WarningLeft:0.00}s " +
                    $"| pass {drone.Pass} | shots {drone.Shots} | entered {drone.Entered} | stopped {drone.Intercepted} | active {drone.ActiveShots} | HP {drone.Integrity}");
                var port = drone.Station;
                if (port != null)
                    report.AppendLine($"Station {port.Cycle.Kind} {port.Cycle.State} | {port.Cycle.Left:F2}s " +
                        $"| {port.Cycle.MetresLeft:F2} m | shots {port.Shots} | {port.Cycle.Result}");
            }
            return report.Length == 0 ? "No exterior drone on live segments." : report.ToString();
        }

        private string ProbeWalls()
        {
            if (Corridor == null) return NoRun;
            Physics.SyncTransforms();
            var result = new StringBuilder();
            foreach (var parent in Corridor.LiveSegments)
            {
                if (parent == null || !parent.gameObject.activeInHierarchy ||
                    !parent.TryGetComponent<GridSegmentAssembler>(out var grid)) continue;
                foreach (var opening in grid.Openings)
                {
                    var tr = opening.transform;
                    var centre = tr.position + tr.up * .6f;
                    var outward = tr.forward * opening.Side;
                    string Cast(float sign, float angle)
                    {
                        Vector3 direction = (sign * outward + angle * tr.right).normalized;
                        foreach (var hit in Physics.SphereCastAll(centre - direction * 1.25f, .15f,
                            direction, 2.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                        {
                            if (hit.collider.TryGetComponent<BoundaryOpening>(out var filter) && filter.Admits(direction))
                                continue;
                            return "STOP";
                        }
                        return "PASS";
                    }
                    result.AppendLine($"#{parent.SequenceNumber} {opening.name} | straight IN {Cast(-1,0)} OUT {Cast(1,0)}" +
                        $" | oblique IN {Cast(-1,.35f)} OUT {Cast(1,.35f)}");
                }
            }
            return result.Length == 0 ? "No active openings." : result.ToString();
        }

        private string ElementInfo(string id)
        {
            var plan = Corridor?.Route?.Level.Plan;
            if (plan == null) return NoRun;
            var rule = plan.Rules.FirstOrDefault(r => r.Id == id);
            var stats = rule?.Stats;
            string info = rule == null ? "" : $" | risk {rule.Cost} | unlock L{rule.MinimumLevel} T{rule.MinimumTier}";
            if (id == "mid_guardian" || id == "final_guardian")
            {
                var arena = Corridor.RunDefinition.Arena;
                bool final = id == "final_guardian";
                stats = arena.Resolve(final, plan.Level);
                var gun = arena.PatrolAt(final, plan.Level).Weapon;
                info = $" | {arena.HullAt(final, plan.Level).StableId} | {gun.StableId} | risk {stats.Integer(ElementParameter.BaseRisk) + gun.RiskBonus}";
            }
            if (stats == null) stats = plan.Bonuses.Find(id)?.Resolve(plan.Level);
            if (stats == null) return "Unknown element ID.";
            return $"{stats.Id} L{stats.Level}{info} | " +
                string.Join(" | ", stats.Parameters.Select(key => $"{key} {stats[key]:0.####}"));
        }

        private string BonusStatus()
        {
            var inventory = Recovery?.Bonuses?.Inventory;
            if (inventory == null) return NoRun;
            return string.Join(" | ", inventory.Catalog.Entries.Select(row =>
                row.Kind == SphereCorridor.Progression.BonusKind.Repair ? $"{row.Id} immediate" : $"{row.Id} {inventory.Get(row.Kind):0.##}/{row.Capacity} {row.Transfer}"));
        }

        private string SegmentInfo(int number)
        {
            if (Corridor?.Route == null) return NoRun;
            var segments = Corridor.Route.Level.Segments;
            if (Corridor.Split != null && (Corridor.Split.Pending || Corridor.Route.HasNext))
            {
                var route = Corridor.Route;
                var next = route.Branches.Regions[route.RegionIndex + (Corridor.Split.Pending ? 0 : 1)];
                int ready = route.Path.Nodes.TakeWhile(n => n != next.Fork).Count(n => n.Ordinary != null);
                if (number > ready) return "Choose the branch first.";
            }
            if (Corridor.Split != null)
                segments = Corridor.Route.Path.Nodes.Where(n => n.Ordinary != null).Select(n => n.Ordinary).ToArray();
            if (number < 1 || number > segments.Count) return $"Use 1-{segments.Count}.";
            var segment = segments[number - 1];
            var text = new StringBuilder($"Traversal {number} | Risk {segment.Spent}/{segment.Budget} | Overrun {segment.Overrun} | {segment.Traversal.Action}");
            if (segment.Reward != null)
                text.Append($"\n{segment.Placements[segment.RewardIndex].Rule.Id} -> {segment.Reward.Id}");
            foreach (var h in segment.Placements)
            {
                text.Append(h.IsWallPair ? $"\n{h.Rule.Id} X{h.Column} both walls" :
                    $"\n{h.Rule.Id} [{h.Column},{h.Lane}] {h.QuarterTurns * 90} deg");
                if (h.Rule.Exterior != null && segment.IsFlyby)
                    text.Append($" Raider | {segment.FlybySpeed:F2} m/s");
                if (h.Rule.Weapon != null) text.Append($" {h.Rule.Weapon.StableId}");
                text.Append($" risk {h.Rule.Cost}");
                if (h.Draw.IsRequired) text.Append($" | required by {h.Draw.RequiredBy}");
                if (h.Rule.RequiredHazards.Count > 0) text.Append(" | requires " + string.Join(", ", h.Rule.RequiredHazards));
            }
            return text.ToString();
        }

        private CampaignPlan prepared;
        private CampaignStage CurrentStage => Corridor?.Route?.Level.Plan.Stage;
        private CampaignPlan Preview => prepared ?? CurrentStage?.Series;
        private const string PrepareHint = "Use campaign.plan 6 1 balanced 2201";

        private string PlanCampaign(int length, int tier, string mood, int seed)
        {
            if (Corridor?.Route == null) return NoRun;
            try
            {
                prepared = CampaignPlan.Create(Corridor.RunDefinition, length, tier, mood, seed);
                return ShowCampaign() + "\nUse campaign.stage 1 or campaign.play 1";
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException)
            {
                return $"Plan unchanged. {ex.Message}";
            }
        }

        private string ShowCampaign()
        {
            var p = Preview;
            if (p == null) return PrepareHint;
            string active = CurrentStage == null ? "none" :
                $"{CurrentStage.Index} ({CurrentStage.Series.Identity.Substring(0, 12)})";
            var session = Corridor?.Session;
            string checkpoint = session == null ? "preview" :
                $"checkpoint {session.Position} | entry lives {session.EntryLives} | {(session.CarryLives ? "carry" : "reset")}";
            return $"Plan {p.Identity.Substring(0, 12)} | {p.Stages.Count} stages | {p.Mood} | tier {p.Tier} | seed {p.Seed} | active {active} | {checkpoint}";
        }

        private string ShowStage(int index)
        {
            try { return Preview?.Describe(index) ?? PrepareHint; }
            catch (ArgumentOutOfRangeException ex) { return ex.Message; }
        }

        private string PlayStage(int index)
        {
            var plan = Preview;
            if (plan == null) return PrepareHint;
            return ChangeRun(() => Corridor.PreviewStage(plan, index));
        }

        private string StartRun(int level, int tier, int seed) =>
            ChangeRun(() => Corridor.StartCourse(level, tier, seed));

        private string RetryRun() => ChangeRun(() => Corridor.ReplayCourse());
        private string NewRun() => ChangeRun(() => Corridor.NewCourse());

        private string ChangeRun(Func<bool> request)
        {
            if (Corridor?.Route == null) return NoRun;
            if (Recovery != null && Recovery.ShowingResult) return "Choose a course in the result panel.";
            try
            {
                if (!request()) return "A scene change is already in progress.";
                if (DebugLogManager.Instance != null) DebugLogManager.Instance.HideLogWindow();
                return "Loading Gameplay.";
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException)
            {
                return $"Course unchanged. {ex.Message}";
            }
        }

        private string HazardHints(string mode) =>
            Corridor == null ? NoRun : Corridor.Indicators.SetMode(mode);

        private string TileStatus()
        {
            if (Scene == null || Scene.Player == null || Scene.Health == null) return NoRun;
            var player = Scene.Player;
            var shield = Scene.Health.Shield;
            string charge = shield == null ? "none" : $"{shield.CurrentCapacity:0.#}/{shield.MaximumCapacity:0.#}";
            return $"{player.Surface} | throttle {player.ForwardFactor:P0} | vertical {player.VerticalSpeed:F1} m/s | grip {player.Grip:0.##} | alarm {player.AlarmRemaining:0.0}s | " +
                $"shield {charge} | suppression {Scene.Health.SuppressionRemaining:0.0}s";
        }

        private string Lives(int count)
        {
            if (Recovery == null)
            {
                return NoRun;
            }
            return Recovery.DebugLives(count) ? CombatStatus() : "Use 1-99 during an active life.";
        }

        private string Kill()
        {
            if (Recovery == null || Scene.Health == null)
            {
                return NoRun;
            }
            Scene.Health.ForceDeath(null, CombatFaction.Environment, null);
            return CombatStatus();
        }

        private string Respawn()
        {
            if (Recovery == null)
            {
                return NoRun;
            }
            return Recovery.DebugRespawn() ? "Recovery queued. Close the console." : "Recovery unavailable.";
        }

        private string Hit(float damage)
        {
            if (Recovery == null || Scene.Health == null || Scene.Weapon == null || Scene.Weapon.Definition == null)
            {
                return NoRun;
            }
            var packet = new DamagePacket(damage, null, CombatFaction.Environment,
                Scene.Player.transform.position, Vector3.zero, Scene.Weapon.Definition.DamageType);
            var result = Scene.Health.ApplyDamage(packet);
            return $"Accepted {result.Accepted} | {CombatStatus()}";
        }

        private string Flat(float amount, float seconds) => SetBonus("debug.flat", amount, 0f, seconds);
        private string Percent(float percent, float seconds) => SetBonus("debug.percent", 0f, percent, seconds);

        private string SetBonus(string id, float amount, float percent, float seconds)
        {
            if (Scene == null || Scene.Health == null)
            {
                return NoRun;
            }
            return Scene.Health.Outgoing.Set(id, amount, percent, seconds, Time.time)
                ? DamageStatus() : "Use finite numbers and non-negative seconds.";
        }

        private string Clear()
        {
            if (Scene == null || Scene.Health == null)
            {
                return NoRun;
            }
            Scene.Health.Outgoing.Remove("debug.flat");
            Scene.Health.Outgoing.Remove("debug.percent");
            return DamageStatus();
        }

        private string DamageStatus()
        {
            if (Scene == null || Scene.Health == null || Scene.Weapon == null || Scene.Weapon.Definition == null)
            {
                return NoRun;
            }
            var weapon = Scene.Weapon.Definition;
            var shot = new DamagePayload(weapon.Damage, Scene.Health.gameObject, weapon.Extras);
            Scene.Health.Incoming.Totals(Time.time, out float flat, out float percent);
            return $"Next shot {shot.Amount:0.##} | Base {shot.BaseDamage} | Flat {shot.Bonus} | Percent {shot.Percent}" +
                   $" | Effects {shot.EffectCount} | Incoming {flat} / {percent}%";
        }

        private string PreviewPulse(string kind, int power)
        {
            if (Scene == null || Scene.Weapon == null) return NoRun;
            switch (kind?.ToLowerInvariant())
            {
                case "sonic": return Scene.Weapon.PreviewShot(PulseKind.Sonic, power);
                case "bolt": return Scene.Weapon.PreviewShot(PulseKind.Bolt, power);
                default: return "Use vfx.shot sonic 1 or vfx.shot bolt 1. Setting unchanged.";
            }
        }

        private string PreviewSpeed(int speed) => Scene?.Weapon?.PreviewSpeed(speed) ?? NoRun;
        private string PreviewOff() => Scene?.Weapon?.PreviewShot(PulseKind.None, 0) ?? NoRun;
        private string PreviewStatus() => Scene?.Weapon?.PreviewStatus ?? NoRun;

        public string Kit(string mode)
        {
            var weapon = Scene == null ? null : Scene.Weapon;
            if (weapon == null || !weapon.HasArsenal) return NoRun;
            if (mode == "demo" || mode == "base") weapon.ApplyPreset(mode == "demo");
            else if (mode != "status") return "Usage: weapon.kit demo | base | status";
            string text = $"Auxiliary shots {weapon.AuxiliaryShots}";
            for (int i = 0; i < RingArsenal.Count; ++i)
                text += $" | {(RingSocket)i} {weapon.Equipped(i)}";
            return text;
        }

        public string Spread(string mode)
        {
            var weapon = Scene == null ? null : Scene.Weapon;
            if (weapon == null)
            {
                return NoRun;
            }

            if (string.Equals(mode, "on", StringComparison.OrdinalIgnoreCase))
            {
                weapon.SetDebugSpread(45);
            }
            else if (string.Equals(mode, "off", StringComparison.OrdinalIgnoreCase))
            {
                weapon.SetDebugSpread(0);
            }
            else if (!string.Equals(mode, "status", StringComparison.OrdinalIgnoreCase))
            {
                if (!int.TryParse(mode, out int degrees) || degrees < 1 || degrees > 89)
                {
                    return "Usage: weapon.spread on | off | status | 1-89. Setting unchanged.";
                }
                weapon.SetDebugSpread(degrees);
            }

            return SpreadStatus(weapon);
        }

        private static string SpreadStatus(PlayerWeaponController weapon)
        {
            string mode = weapon.DebugSpreadDegrees == 0 ? "OFF" : $"ON +/-{weapon.DebugSpreadDegrees} degrees";
            return $"Spread {mode} | Side shots {weapon.DebugSideShots}";
        }
#endif

        public string PoolStatus()
        {
            if (Scene == null || Scene.Player == null)
            {
                return NoRun;
            }

            var weapon = Scene.Weapon;
            var pool = weapon == null ? null : weapon.Factory as ProjectilePoolFactory;
            if (pool == null || !pool.IsReady)
            {
                return "Projectile pool unavailable. Check the Combat log.";
            }

            return $"Projectile pool | Total {pool.CountAll} | Active {pool.CountActive} | Inactive {pool.CountInactive}" +
                   $" | Prewarm {pool.Prewarmed} | Max retained {pool.RetentionLimit}" +
                   $" | Peak active {pool.PeakActive} | Created after prewarm {pool.CreatedAfterPrewarm}";
        }

        public string CombatStatus()
        {
            if (Scene == null || Scene.Player == null)
            {
                return NoRun;
            }
            var health = Scene.Health;
            var weapon = Scene.Weapon;
            string integrity = health != null ? $"{health.CurrentHealth:0.##}/{health.MaximumHealth:F0}" : "unavailable";
            string id = weapon != null && weapon.Definition != null ? weapon.Definition.StableId : "unavailable";
            string status = $"Integrity {integrity} | Weapon {id} | Shots {(weapon != null ? weapon.ShotsFired : 0)}";
#if UNITY_EDITOR || DEBUG
            if (weapon != null)
            {
                status += " | " + SpreadStatus(weapon);
            }
            if (Recovery != null)
            {
                status += $" | Lives {Recovery.RemainingLives} | Protected {health != null && health.IsProtected}";
            }
#endif
            return status;
        }
    }
}

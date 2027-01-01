using SphereCorridor.Combat;
using SphereCorridor.Corridor.Generation;
using SphereCorridor.Corridor.Grid;
using SphereCorridor.Foundation;
using SphereCorridor.Progression;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SphereCorridor.Movement
{
    /// <summary>Run identity, progress and keyboard/gamepad result selection.</summary>
    public sealed class PlayerRunView : MonoBehaviour
    {
        private MovementLabRespawner run;
        private Health health;
        private PlayerMovementMotor motor;
        private PlayerWeaponController weapon;
        private int selectedSocket;
        private bool CanEquip => weapon != null && weapon.HasArsenal;
        private FloorPanel ahead;
        private DeckMechanism mechanism;
        private RetractingGate gate;
        private bool Warnings => run.Corridor?.Indicators.Warnings == true;
        private bool Timers => run.Corridor?.Indicators.Timers == true;
        private ClosingWallTrap press;
        private BoundaryOpening breach;
        private Enemies.ExteriorDrone exterior;
        private string enemyCue;
        private int metres;
        private PlayerInputReader input;
        private bool loading;
        private bool ready;
        private bool selectNew;
        private bool navigationReleased;
        private bool paused;
        private float beforePause;
        private float countdown = 5f;
        private string transitionError;
        private CampaignSession Session => run.Corridor?.Session;

        internal void Bind(MovementLabRespawner owner, Health integrity, PlayerInputReader controls)
        {
            run = owner;
            weapon = owner.GetComponent<PlayerWeaponController>();
            health = integrity;
            motor = owner.GetComponent<PlayerMovementMotor>();
            input = controls;
        }

        private void Update()
        {
            if (run == null || loading || input == null) return;
            if (!paused && !run.ShowingResult && run.Corridor != null) ReadFloorAhead();
            if (Session != null || paused || (CanEquip && !run.ShowingResult && input.PausePressed))
            {
                UpdateJourney();
                return;
            }
            if (!run.ShowingResult)
            {
                return;
            }
            float axis = input.ResultNavigation;
            if (Mathf.Abs(axis) < .3f) navigationReleased = true;
            if (ready && navigationReleased && Mathf.Abs(axis) > .6f)
            {
                selectNew = run.Corridor?.Route != null && axis < 0f;
                navigationReleased = false;
            }
            if (ready && input.MenuPressed) Leave(false);
            else if (ready && input.RetryPressed) Leave(true, selectNew);
            ready = true;
        }

        private void ReadFloorAhead()
        {
            ahead = null;
            mechanism = null;
            gate = null;
            float closestDevice = float.PositiveInfinity;
            press = null;
            breach = null;
            exterior = null;
            enemyCue = run.Corridor.ActiveArena?.EnemyCue;
            var live = run.Corridor.LiveSegments;
            var position = transform.position;
            float limit = run.Corridor.RunDefinition?.Traversal?.VisibleDistance ?? 13f;
            float breachLimit = limit;
            float deviceLimit = limit;
            for (int i = 0; i < live.Count; i++)
            {
                if (live[i] == null || live[i].EndX < position.x || live[i].StartX > position.x + limit ||
                    !live[i].TryGetComponent(out GridSegmentAssembler grid)) continue;
                enemyCue ??= grid.EnemyCue;
                if (grid.Exterior != null && grid.Exterior.Alert) exterior = grid.Exterior;
                for (int j = 0; j < grid.Traps.Count; j++)
                {
                    var trap = grid.Traps[j];
                    if (trap.transform.position.x + 1f < position.x) continue;
                    if (trap.Phase == ClosingWallPhase.Warning || trap.Phase == ClosingWallPhase.Closing ||
                        trap.Phase == ClosingWallPhase.Holding || trap.Phase == ClosingWallPhase.Opening) press = trap;
                }
                for (int j = 0; j < grid.Openings.Count; ++j)
                {
                    var opening = grid.Openings[j];
                    if (!opening.IsBreach || !opening.IsOpen) continue;
                    float distance = opening.transform.InverseTransformPoint(position).x;
                    if (distance > opening.HalfWidth || -distance - opening.HalfWidth > breachLimit) continue;
                    opening.Announce();
                    breach = opening;
                    breachLimit = -distance - opening.HalfWidth;
                }
                foreach (var candidate in grid.Gates)
                {
                    if (candidate == null) continue;
                    Vector3 delta = candidate.transform.position - position;
                    if (delta.x < -1f || delta.x > deviceLimit || delta.x >= closestDevice ||
                        Mathf.Abs(delta.z) > candidate.HalfWidth) continue;
                    closestDevice = delta.x;
                    mechanism = null;
                    gate = candidate;
                }
                foreach (var device in grid.Devices)
                {
                    if (device == null || device.Disabled) continue;
                    float distance = device.transform.position.x - position.x;
                    if (distance < -device.HalfLength - .7f || distance > deviceLimit || distance >= closestDevice) continue;
                    if (!device.IsField && Mathf.Abs(device.transform.position.z - position.z) > device.HalfWidth + .75f) continue;
                    closestDevice = distance;
                    gate = null;
                    mechanism = device;
                }
                var panels = grid.Panels;
                for (int j = 0; j < panels.Count; j++)
                {
                    var tile = panels[j];
                    if (tile == null) continue;
                    Vector3 delta = tile.transform.position - position;
                    delta.z -= run.Corridor.BendOffset(tile.transform.position.x) - run.Corridor.BendOffset(position.x);
                    float distance = delta.x - SegmentLayoutProfile.CellSize * .5f;
                    if ((distance <= 0f && (!tile.Armed || distance < -2f)) || distance > limit || Mathf.Abs(delta.z) > SegmentLayoutProfile.CellSize * .5f)
                        continue;
                    ahead = tile;
                    limit = distance;
                    metres = Mathf.Max(0, Mathf.CeilToInt(distance));
                }
            }
        }

        private string FloorWarning()
        {
            string label = ahead.Collapsed ? "VARCO" : ahead.Tile.Effect switch
            {
                FloorEffect.Phase => "PIATTAFORMA A TEMPO",
                FloorEffect.Brake => "FRENO MAGNETICO",
                FloorEffect.Launcher => "LANCIO VERTICALE",
                FloorEffect.Electric => "SCARICA",
                FloorEffect.Slippery => "SUPERFICIE SCIVOLOSA",
                FloorEffect.Propulsion => "SPINTA",
                FloorEffect.Disruptor => "CAMPO ANTISCUDO",
                FloorEffect.Fragile => "PAVIMENTO FRAGILE",
                FloorEffect.Alarm => "ALLARME",
                _ => ""
            };
            return metres == 0 ? label : $"{label}   /   {metres} m   /   Salta o cambia corsia";
        }

        private void UpdateJourney()
        {
            if (!run.ShowingResult && !paused)
            {
                if (input.PausePressed && Time.timeScale > 0f)
                {
                    beforePause = Time.timeScale;
                    Time.timeScale = 0f;
                    ready = navigationReleased = false;
                    paused = true;
                    input.EnableResultInput();
                }
                return;
            }
            if (!ready) { ready = true; return; }
            if (paused && CanEquip)
            {
                if (input.MenuPressed && Session != null) { Leave(false); return; }
                if (input.RetryPressed || input.MenuPressed) { ConfirmJourney(); return; }
                var axis = input.ResultAxes;
                if (axis.sqrMagnitude < .09f) navigationReleased = true;
                if (navigationReleased && axis.sqrMagnitude > .36f)
                {
                    navigationReleased = false;
                    if (Mathf.Abs(axis.y) > Mathf.Abs(axis.x))
                        selectedSocket = (selectedSocket + (axis.y > 0 ? 8 : 1)) % 9;
                    else ChangeModule(selectedSocket, axis.x > 0 ? 1 : -1);
                }
                return;
            }
            if (input.MenuPressed) { Leave(false); return; }
            if (input.RetryPressed) { ConfirmJourney(); return; }
            if (run.VictorySaved && !Session.Completed && transitionError == null && Application.isFocused)
            {
                countdown -= Time.unscaledDeltaTime;
                if (countdown <= 0f) ConfirmJourney();
            }
        }

        private void OnDestroy()
        {
            if (paused) Time.timeScale = beforePause;
        }

        private void ConfirmJourney()
        {
            if (loading) return;
            if (paused)
            {
                paused = false;
                ready = false;
                Time.timeScale = beforePause;
                input.ResumeGameplay();
                return;
            }
            if (!run.Won)
            {
                try { Leave(true); }
                catch (System.Exception ex) when (CampaignSession.Recoverable(ex)) { transitionError = ex.Message; }
                if (!loading && transitionError == null) transitionError = "Caricamento non disponibile.";
                return;
            }
            if (!run.VictorySaved)
            {
                run.SaveVictory();
                countdown = 5f;
                return;
            }
            if (Session.Completed) { Leave(false); return; }
            try
            {
                loading = GameBootstrap.ReloadCourse(Session.Open(), Session);
                if (!loading) transitionError = "Caricamento non disponibile.";
            }
            catch (System.Exception ex) when (CampaignSession.Recoverable(ex))
            {
                transitionError = ex.Message;
            }
        }

        private void Leave(bool retry, bool fresh = false)
        {
            if (loading)
            {
                return;
            }
            if (retry && run.Corridor?.Route != null)
            {
                loading = fresh ? run.Corridor.NewCourse() : run.Corridor.ReplayCourse();
                return;
            }
            loading = true;
            if (GameBootstrap.Instance == null)
            {
                SceneManager.LoadSceneAsync(retry ? SceneIds.GameplayName : SceneIds.BootstrapName);
            }
            else if (retry)
            {
                GameBootstrap.Instance.LoadGameplay();
            }
            else
            {
                GameBootstrap.Instance.LoadMainMenu();
            }
        }

        private void DrawCourse(float width, float height)
        {
            var course = run.Corridor;
            if (course == null || !course.HasEndpoints)
            {
                return;
            }

            float barWidth = Mathf.Min(510f, width - 374f);
            float barY = height - 52f;
            if (barWidth < 260f)
            {
                barWidth = Mathf.Min(400f, width - 28f);
                barY -= 48f;
            }

            var stage = course.Route?.Level.Plan.Stage;
            float progress = course.Progress;
            int number = course.CurrentSegmentNumber;
            float remaining = Mathf.Max(0f, course.FinishX - transform.position.x);
            var split = course.Split;
            string meter = $"START     {number:00}/{course.PlannedSegmentCount:00}    {Mathf.FloorToInt(progress * 100f)}%    {Mathf.CeilToInt(remaining)} m     FINISH";
            if (split != null && (split.Pending || split.Selected.HasNext))
            {
                int min = Mathf.CeilToInt(split.ShortestFinish - transform.position.x);
                meter = $"START    {Mathf.FloorToInt(progress * 100f)}%    {split.Selected.Region.Fork.Id}    {min}–{Mathf.CeilToInt(remaining)} m";
            }
            GUI.Box(new Rect(14f, barY, barWidth, 40f), meter);
            float length = barWidth - 24f;
            Color previous = GUI.color;
            GUI.color = new Color(0.35f, 0.41f, 0.47f);
            GUI.DrawTexture(new Rect(26f, barY + 27f, length, 4f), Texture2D.whiteTexture);
            GUI.color = stage?.Visual switch
            {
                "copper" => new Color(1f, .68f, .37f),
                "mint" => new Color(.36f, .92f, .69f),
                "violet" => new Color(.78f, .69f, 1f),
                _ => new Color(.24f, .84f, .91f)
            };
            GUI.DrawTexture(new Rect(26f, barY + 27f, progress * length, 4f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(23f + progress * length, barY + 24f, 6f, 10f), Texture2D.whiteTexture);
            GUI.color = previous;

            const float lengthMeters = SegmentLayoutProfile.Columns * SegmentLayoutProfile.CellSize;
            var arena = course.ActiveArena;
            if (arena != null)
            {
                string message = arena.State.Phase == Corridor.ArenaPhase.Cleared
                    ? "EXIT OPEN    /    Move forward to resume cruise"
                    : $"{arena.Title}    /    HP {arena.Integrity:0.#} of {arena.Maximum:0.#}    /    " +
                        (arena.Charging ? "DODGE   /   Shot locked" : "Manual drive   /   Fire forward");
                GUI.Box(new Rect(14f, barY - 38f, Mathf.Min(700f, width - 28f), 30f), message);
            }
            else if (split != null && transform.position.x >= split.ForkStart - 12f &&
                     transform.position.x < split.ForkStart + SplitJourney.Length)
            {
                string message;
                if (!split.Pending)
                    message = $"{(char)('A' + split.Choice)}   /   {split.Selected.Path.Variant.Enter}";
                else if (split.IsVertical)
                {
                    float until = split.JumpMark - transform.position.x;
                    string hint = until > 1f ? $"Jump in {Mathf.CeilToInt(until)} m" :
                        until >= -.5f ? "JUMP NOW" : "Landing";
                    message = $"{split.Directions}   /   {hint}";
                }
                else
                {
                    char letter = (char)('A' + split.PreviewChoice(transform.position.z));
                    message = $"{split.Directions}   /   [{letter}] {Mathf.Max(0, Mathf.CeilToInt(split.CommitX - transform.position.x))} m";
                }
                GUI.Box(new Rect(14f, barY - 38f, barWidth, 30f), message);
            }
            else if (course.Route != null && number > 0 && number < course.Route.Count &&
                     (course.Route.IsArena(number - 1) ||
                      (course.Route.IsArena(number) && remaining <= (course.Route.Count - number - .5f) * lengthMeters + 12f)))
            {
                GUI.Box(new Rect(14f, barY - 38f, barWidth, 30f), "ARENA AHEAD    /    Manual drive after entry");
            }
            else if (number == 1 && input != null)
            {
                string hint = course.Route == null ? $"LAUNCH    /    Seed {course.RunSeed}    /    Tier {course.RunTier}" :
                    $"LAUNCH    /    Level {course.Route.Level.Plan.Level}    /    Seed {course.RunSeed}    /    Tier {course.RunTier}";
                if (stage != null)
                {
                    string numberText = stage.Series.Continuous ? stage.Index.ToString() : $"{stage.Index}/{stage.Series.Stages.Count}";
                    hint = $"STAGE {numberText}   /   {stage.Theme}   /   {stage.Sector}   /   Reach the finish";
                }
                if (!Debug.isDebugBuild)
                {
                    hint += "\n" + input.Prompts.Text;
                }
                float wide = Mathf.Min(700f, width - 28f);
                float lines = Debug.isDebugBuild ? 28f : 88f;
                GUI.Box(new Rect(14f, barY - lines - 6f, wide, lines), hint);
            }
            else if (number == course.PlannedSegmentCount)
            {
                GUI.Box(new Rect(14f, barY - 38f, barWidth, 30f), "FINISH   /   Cross the checkered line");
            }
        }

        private static readonly string[] SocketNames =
        {
            "Frontale", "Avanti sinistra", "Sinistra", "Dietro sinistra",
            "Posteriore", "Dietro destra", "Destra", "Avanti destra"
        };
        private static readonly string[] ModuleNames = { "Libero", "Plasma", "Laser", "Onda", "Missile a ricerca" };

        private void ChangeModule(int slot, int direction)
        {
            selectedSocket = slot;
            if (slot == RingArsenal.Count) { weapon.ApplyPreset(direction > 0); return; }
            int first = slot == 0 ? 1 : 0;
            int count = ModuleNames.Length - first;
            int choice = ((int)weapon.Equipped(slot) - first + direction + count) % count;
            weapon.Equip(slot, (RingWeapon)(choice + first));
        }

        private void DrawArsenal(float width, float height)
        {
            bool pad = input.Prompts.UsingGamepad;
            var previous = GUI.color;
            GUI.color = new Color(.018f, .039f, .065f, .95f);
            GUI.DrawTexture(new Rect(0, 0, width, height), Texture2D.whiteTexture);
            GUI.color = previous;
            GUI.BeginGroup(new Rect((width - 710) / 2, (height - 608) / 2, 710, 608));
            var text = new GUIStyle(GUI.skin.label) { fontSize = 17, alignment = TextAnchor.MiddleLeft };
            var button = new GUIStyle(GUI.skin.button) { fontSize = 17 };
            GUI.Label(new Rect(15, 2, 680, 38), "PAUSA    /    ANELLO DI COMBATTIMENTO", text);
            GUI.Label(new Rect(15, 39, 680, 30), pad ? "Stick sinistro per scegliere aggancio e arma" :
                "Su e giù per scegliere l’aggancio, sinistra e destra per cambiare arma", text);
            for (int i = 0; i <= RingArsenal.Count; i++)
            {
                float y = 81 + i * 46;
                if (selectedSocket == i)
                {
                    GUI.color = new Color(.07f, .28f, .36f);
                    GUI.DrawTexture(new Rect(0, y, 710, 42), Texture2D.whiteTexture);
                    GUI.color = previous;
                }
                bool preset = i == RingArsenal.Count;
                string label = preset ? "Assetto di prova" : $"{i+1:00}   {SocketNames[i]}";
                GUI.Label(new Rect(14, y, 208, 42), label, text);
                if (preset)
                {
                    if (GUI.Button(new Rect(224, y+3, 224, 36), "<   Base", button)) ChangeModule(i, -1);
                    if (GUI.Button(new Rect(454, y+3, 242, 36), "Completo   >", button)) ChangeModule(i, 1);
                    continue;
                }
                if (GUI.Button(new Rect(224, y+3, 56, 36), "<", button)) ChangeModule(i, -1);
                if (GUI.Button(new Rect(640, y+3, 56, 36), ">", button)) ChangeModule(i, 1);
                var kind = weapon.Equipped(i);
                var gun = weapon.Arsenal.Gun(kind);
                GUI.Label(new Rect(297, y, 178, 42), ModuleNames[(int)kind], text);
                if (gun != null) GUI.Label(new Rect(470, y, 170, 42),
                    $"DMG {gun.Damage:0.##}  /  {gun.FireInterval:0.##} s", text);
            }
            GUI.Label(new Rect(14, 499, 690, 35), "Per questo livello. Il comando di fuoco attiva tutti i moduli.", text);
            if (GUI.Button(new Rect(14, 549, 332, 45), pad ? "Riprendi   [Sud]" : "Riprendi   [Invio]", button))
                ConfirmJourney();
            if (Session != null && GUI.Button(new Rect(354, 549, 342, 45),
                pad ? "Menu   [Est]" : "Menu   [Esc]", button)) Leave(false);
            GUI.EndGroup();
        }

        private void DrawJourney(float width, float height)
        {
            bool pad = input != null && input.Prompts.UsingGamepad;
            string confirm = pad ? "   [Sud]" : "   [Invio]";
            string back = pad ? "   [Est]" : "   [Esc]";
            var session = Session;
            var stage = run.Corridor.Route.Level.Plan.Stage;
            var color = GUI.color;
            GUI.color = new Color(.02f, .04f, .07f, .9f);
            GUI.DrawTexture(new Rect(0, 0, width, height), Texture2D.whiteTexture);
            GUI.color = color;
            string title, detail, action;
            if (paused)
            {
                title = "In pausa";
                detail = $"Uscendo ripartirai dall'inizio della tappa con {session.EntryLives} vite.";
                action = "Riprendi";
            }
            else if (!run.Won)
            {
                title = run.IsGameOver ? "Vite esaurite" : "Partita interrotta";
                detail = $"Puoi riprovare lo stesso percorso con {session.EntryLives} vite.";
                if (transitionError != null) detail += "\n" + transitionError;
                action = "Riprova la tappa";
            }
            else if (!run.VictorySaved)
            {
                title = "Traguardo raggiunto";
                detail = $"Salvataggio fallito. Uscendo perderai questa vittoria.\n{run.SaveError}";
                action = "Riprova a salvare";
            }
            else if (session.Completed)
            {
                title = "Campagna conclusa";
                detail = $"Hai superato tutte le tappe della campagna.   /   Seed {session.Plan.Seed}";
                action = "Menu principale";
            }
            else
            {
                title = "Tappa superata";
                detail = $"Prossima tappa  {session.Position}    /    Vite  {session.EntryLives}    /    Progressi salvati";
                if (transitionError != null) detail += "\n" + transitionError;
                action = transitionError == null ? $"Continua tra {Mathf.Max(1, Mathf.CeilToInt(countdown))} s" : "Riprova a caricare";
            }
            GUI.BeginGroup(new Rect(width / 2 - 310, height / 2 - 175, 620, 350));
            GUI.Box(new Rect(0, 0, 620, 350), "");
            var label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 17, wordWrap = true };
            GUI.Label(new Rect(15, 13, 590, 34), (session.Continuous ? "SERIE CONTINUA" : "CAMPAGNA") +
                $"    /    TAPPA {stage.Index}    /    VITE {run.RemainingLives}    /    {run.ElapsedSeconds:0.0} s", label);
            GUI.Label(new Rect(15, 53, 590, 50), title, new GUIStyle(label) { fontSize = 29 });
            GUI.Label(new Rect(26, 107, 568, 98), detail, label);
            var button = new GUIStyle(GUI.skin.button) { fontSize = 18 };
            if (GUI.Button(new Rect(42, 212, 536, 52), action + confirm, button)) ConfirmJourney();
            if (!session.Completed && GUI.Button(new Rect(42, 275, 536, 47), "Menu principale" + back, button))
                Leave(false);
            GUI.EndGroup();
        }

        private static void DrawHint(Rect box, string warning, string timer)
        {
            if (string.IsNullOrEmpty(timer) && string.IsNullOrEmpty(warning)) return;
            GUI.Box(box, string.IsNullOrEmpty(warning) ? timer : string.IsNullOrEmpty(timer)
                ? warning : $"{warning}   ·   {timer}");
        }

        private void OnGUI()
        {
            if (run == null || health == null)
            {
                return;
            }
            int oldDepth = GUI.depth;
            GUI.depth = -5;
            var saved = GUI.matrix;
            float scale = Mathf.Clamp(Mathf.Min(Screen.width / 1280f, Screen.height / 720f), 0.65f, 2f);
            if (paused && CanEquip) scale = Mathf.Min(scale, Mathf.Min(Screen.width / 730f, Screen.height / 630f));
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float width = Screen.width / scale;
            float height = Screen.height / scale;
            if (paused && CanEquip) DrawArsenal(width, height);
            else if (Session != null && (paused || run.ShowingResult))
            {
                DrawJourney(width, height);
            }
            else if (!run.ShowingResult)
            {
                DrawCourse(width, height);
                Rect deviceBox = new Rect(width * .5f - 325, 162, 650, 34);
                if (mechanism != null && !mechanism.Disabled)
                    DrawHint(deviceBox, Warnings ? mechanism.Cue : null, Timers ? mechanism.Clock : null);
                else if (gate != null)
                    DrawHint(deviceBox, Warnings ? gate.Cue : null, Timers ? gate.Clock : null);
                string surface = motor?.Contact?.Message ?? string.Empty;
                if (motor != null && motor.AlarmRemaining > 0f)
                    surface += $"   ALLARME {motor.AlarmRemaining:0.0} s";
                if (health.ShieldSuppressed)
                    surface += $"   CAMPO ANTISCUDO {health.SuppressionRemaining:0.0} s";
                else if (health.SuppressionEnded)
                    surface += health.Shield == null || health.Shield.IsDepleted ? "   CAMPO TERMINATO" : "   SCUDO RIATTIVATO";
                if (health.Shield != null)
                    surface += $"   SCUDO {health.Shield.CurrentCapacity:0.#}/{health.Shield.MaximumCapacity:0.#}";
                var bonuses = run.Bonuses;
                if (bonuses != null)
                {
                    float laser = bonuses.Inventory.Get(SphereCorridor.Progression.BonusKind.Laser);
                    float spread = bonuses.Inventory.Get(SphereCorridor.Progression.BonusKind.Spread);
                    float broadside = bonuses.Inventory.Get(BonusKind.Broadside);
                    if (laser > 0 || spread > 0 || broadside > 0 || bonuses.Message.Length > 0)
                        GUI.Box(new Rect(width * .5f - 215f, height - 263f, 430f, 32f),
                            $"{bonuses.Message}    LASER {laser:0}    OBLIQUO {spread:0}   LATO {broadside:0}");
                }
                if (surface.Length > 0)
                    GUI.Box(new Rect(width * .5f - 300f, height - 184f, 600f, 32f), surface);
                if (Warnings && breach != null)
                    GUI.Box(new Rect(width * .5f - 215f, height - 304f, 430f, 32f),
                        breach.Side < 0 ? "BRECCIA LATO VICINO  /  RISCHIO CADUTA" : "BRECCIA LATO LONTANO  /  RISCHIO CADUTA");
                var port = motor == null ? null : motor.Station;
                if (port != null && (port.Available || port.Cycle.Attached))
                {
                    var cycle = port.Cycle;
                    string kind = cycle.Kind == StationKind.Fixed ? "FISSA" : "MOBILE";
                    string side = port.Side > 0 ? "ALTO" : "BASSO";
                    string hint;
                    if (cycle.State == StationState.Ready)
                        hint = port.InRange(transform.position, motor.IsGrounded)
                            ? $"[{input.Prompts.Interact}] AGGANCIA" : "AVVICINATI ALLA PARETE";
                    else if (cycle.State == StationState.Releasing) hint = "SGANCIO";
                    else if (cycle.State == StationState.Aligning) hint = "AGGANCIO";
                    else hint = (cycle.CanShoot ? "ESPOSTA" : "COPERTA") +
                        $"   [{input.Prompts.Fire}] FUOCO   [{input.Prompts.Interact}] SGANCIA";
                    string travel = cycle.Kind == StationKind.Rail ? $" · {cycle.MetresLeft:0.0} m" : "";
                    GUI.Box(new Rect(width * .5f - 280f, 104f, 560f, 54f),
                        $"VESPA · {kind} · {side} · {cycle.Left:0.0} s{travel}\n{hint}");
                }
                else if (Warnings && enemyCue != null)
                    GUI.Box(new Rect(width * .5f - 230f, 104f, 460f, 34f), enemyCue);
                if (exterior != null && (Warnings || Timers))
                {
                    string side = exterior.Side > 0 ? "ALTO" : "BASSO";
                    string notice = exterior.WarningLeft > 0 ? "RAFFICA IN ARRIVO" : "FUOCO IN CORSO";
                    DrawHint(new Rect(width * .5f - 230f, 64f, 460f, 34f),
                        Warnings ? $"VESPA  /  {side}  /  {notice}" : null,
                        Timers && exterior.WarningLeft > 0 ? $"Raffica fra {exterior.WarningLeft:0.0} s" : null);
                }
                Rect floorBox = new Rect(width * .5f - 325f, height - 222f, 650f, 34f);
                if (press != null)
                {
                    string cue = press.Phase == ClosingWallPhase.Warning ? "PARETI IN CHIUSURA   /   FRENA"
                        : press.Phase == ClosingWallPhase.Opening ? "RIAPERTURA   /   ATTENDI"
                        : "PERICOLO DI SCHIACCIAMENTO   /   ATTENDI";
                    DrawHint(floorBox, Warnings ? cue : null, Timers ? press.Clock : null);
                }
                else if (ahead != null)
                    DrawHint(floorBox, Warnings ? FloorWarning() : null, Timers ? ahead.Clock : null);
                string status = health.HasSpawnProtection ? "  |  PROTECTED" : string.Empty;
                GUI.Box(new Rect(width - 334, height - 52, 320, 34),
                    $"LIVES  {run.RemainingLives}   |   HULL  {health.CurrentHealth:0.##}/{health.MaximumHealth:0.##}{status}");
            }
            else
            {
                bool pad = input != null && input.Prompts.UsingGamepad;
                var corridor = run.Corridor;
                Color tint = GUI.color;
                GUI.color = new Color(0.02f, 0.04f, 0.07f, 0.78f);
                GUI.DrawTexture(new Rect(0f, 0f, width, height), Texture2D.whiteTexture);
                GUI.color = tint;
                GUILayout.BeginArea(new Rect(width * 0.5f - 245, height * 0.5f - 163, 490, 326), GUI.skin.box);
                GUILayout.Space(10);
                GUILayout.Label(run.Won ? "LEVEL COMPLETE" :
                    run.IsGameOver ? "GAME OVER    /    0 LIVES" : "RUN INTERRUPTED");
                if (!run.Won)
                {
                    GUILayout.Label(run.LastCause);
                }
                GUILayout.Label($"Time {run.ElapsedSeconds:0.0} s    /    Lives {run.RemainingLives}    /    Hull {health.CurrentHealth:0.##}");
                if (corridor != null)
                {
                    if (corridor.Route != null)
                        GUILayout.Label($"Level {corridor.Route.Level.Plan.Level}    /    Run {corridor.Route.Identity.Substring(0, 16)}");
                    int progress = run.Won ? 100 : Mathf.FloorToInt(corridor.Progress * 100f);
                    GUILayout.Label($"Segment {corridor.CurrentSegmentNumber}/{corridor.PlannedSegmentCount}    /    {corridor.CurrentSegmentId}    /    {progress}%");
                    GUILayout.Label($"Seed {corridor.RunSeed}    /    Gen {corridor.GeneratorVersion}    /    Content {corridor.ContentVersion}    /    Tier {corridor.RunTier}");
                }
                GUILayout.Space(12);
                string repeat = run.Won ? "Replay same seed" : "Retry same seed";
                string confirm = pad ? "   [South]" : "   [Enter]";
                if (GUILayout.Button(repeat + (selectNew ? "" : confirm), GUILayout.Height(42)))
                    Leave(true);
                if (corridor?.Route != null)
                {
                    if (GUILayout.Button("New seed  /  same level" + (selectNew ? confirm : ""), GUILayout.Height(42)))
                        Leave(true, true);
                    GUILayout.Label(pad ? "Left stick up / down to select" : "Up / down arrows to select");
                }
                if (GUILayout.Button(pad ? "Main menu   [East]" : "Main menu   [Esc]", GUILayout.Height(38)))
                {
                    Leave(false);
                }
                GUILayout.EndArea();
            }
            GUI.matrix = saved;
            GUI.depth = oldDepth;
        }
    }
}

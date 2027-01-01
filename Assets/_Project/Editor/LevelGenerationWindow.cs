using System;
using System.Text;
using System.Linq;
using System.IO;
using SphereCorridor.Corridor.Generation;
using SphereCorridor.Corridor.Grid;
using UnityEditor;
using UnityEngine;

namespace SphereCorridor.Editor
{
    /// <summary>Read-only budget and ticket inspector. Never loads a scene or writes a run asset.</summary>
    public sealed class LevelGenerationWindow : EditorWindow
    {
        private const string Folder = "Assets/_Project/Definitions/Generation/";
        [SerializeField] private SegmentLayoutProfile layout;
        [SerializeField] private TraversalProfile traversal;
        [SerializeField] private bool checkTraversal = true;
        [SerializeField] private bool graphPreview;
        [SerializeField] private JunctionProfile junctions;
        private GeneratedGraph graph;
        private bool inspectAlternative;
        private int areaIndex, branchIndex;
        private int alternativeDetail = 1;
        private ComposedSegment matrix;
        private string PreviewHash => graph == null ? current.RunHash : graph.GraphHash;
        private GeneratedLevel current;
        private string fileStatus;
        private int step;
        private bool showPassage = true;
        [SerializeField] private LevelGenerationProfile profile;
        [SerializeField] private int level = 5;
        [SerializeField] private int tier = 1;
        [SerializeField] private int seed = 2201;
        [SerializeField] private int detail = 1;
        private Vector2 scroll;
        private string report;
        private string error;
        private string summary;
        private string graphSummary;

        [MenuItem("Tools/Sphere Corridor/Generation/Level Preview")]
        private static void Open()
        {
            GetWindow<LevelGenerationWindow>("Level Preview");
        }

        private void OnEnable()
        {
            if (junctions == null) junctions = AssetDatabase.LoadAssetAtPath<JunctionProfile>(Folder + "StandardJunctions.asset");
            if (profile == null) profile = AssetDatabase.LoadAssetAtPath<LevelGenerationProfile>(Folder + "StandardLevel.asset");
            if (layout == null) layout = AssetDatabase.LoadAssetAtPath<SegmentLayoutProfile>(Folder + "StandardLayout.asset");
            if (traversal == null) traversal = AssetDatabase.LoadAssetAtPath<TraversalProfile>(Folder + "StandardTraversal.asset");
            Refresh();
        }

        private void OnGUI()
        {
            EditorGUILayout.HelpBox("Anteprima generata in memoria. I tempi stimati si riferiscono alla crociera con la sfera base. Visuale e combattimento richiedono una prova in gioco.", MessageType.Info);
            EditorGUI.BeginChangeCheck();
            profile = (LevelGenerationProfile)EditorGUILayout.ObjectField("Profilo", profile,
                typeof(LevelGenerationProfile), false);
            layout = (SegmentLayoutProfile)EditorGUILayout.ObjectField("Griglia", layout,
                typeof(SegmentLayoutProfile), false);
            checkTraversal = EditorGUILayout.Toggle("Verifica manovre", checkTraversal);
            if (checkTraversal) traversal = (TraversalProfile)EditorGUILayout.ObjectField("Manovre", traversal,
                typeof(TraversalProfile), false);
            graphPreview = EditorGUILayout.Toggle("G5 · anteprima grafo", graphPreview);
            if (graphPreview)
                junctions = (JunctionProfile)EditorGUILayout.ObjectField("Raccordi", junctions, typeof(JunctionProfile), false);
            level = EditorGUILayout.IntField("Livello", level);
            tier = EditorGUILayout.IntSlider("Fascia", tier, 0, 3);
            seed = EditorGUILayout.IntField("Seed", seed);
            detail = EditorGUILayout.IntField("Dettaglio tratto", detail);
            if (EditorGUI.EndChangeCheck())
            {
                report = null;
                error = fileStatus = null;
                current = null;
                graph = null;
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Calcola anteprima")) Refresh();
            if (profile != null && GUILayout.Button("Profilo")) Selection.activeObject = profile;
            if (profile != null && profile.Hazards != null && GUILayout.Button("Catalogo"))
                Selection.activeObject = profile.Hazards;
            if (layout != null && GUILayout.Button("Griglia")) Selection.activeObject = layout;
            if (report != null && GUILayout.Button("Copia rapporto")) EditorGUIUtility.systemCopyBuffer = report;
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Apri e verifica JSON")) OpenRecording();
            if (current != null && GUILayout.Button("Esporta JSON")) SaveRecording();
            if (current != null && GUILayout.Button("Copia ID partita"))
                EditorGUIUtility.systemCopyBuffer = PreviewHash;
            EditorGUILayout.EndHorizontal();
            if (fileStatus != null) EditorGUILayout.HelpBox(fileStatus, MessageType.Info);
            if (error != null) EditorGUILayout.HelpBox(error, MessageType.Error);
            if (report == null) return;
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.LabelField($"ID {PreviewHash.Substring(0, 16)}    ·    Base {current.LayoutHash.Substring(0, 16)}",
                EditorStyles.boldLabel);
            if (graph != null)
            {
                GUILayout.Label(graphSummary, EditorStyles.wordWrappedLabel);
                if (graph.HasFork)
                {
                    bool showB = EditorGUILayout.Toggle("Esamina un ramo", inspectAlternative);
                    int area = graph.Regions.Count == 1 ? 0 :
                        EditorGUILayout.IntSlider("Bivio", areaIndex + 1, 1, graph.Regions.Count) - 1;
                    var region = graph.Regions[area];
                    int branch = EditorGUILayout.IntSlider("Uscita (1 = A)", branchIndex + 1, 1, region.Branches.Count) - 1;
                    var selected = region.Branches[branch];
                    int number = showB && selected.Count > 1 ?
                        EditorGUILayout.IntSlider("Tratto del ramo", alternativeDetail, 1, selected.Count) : 1;
                    if (showB != inspectAlternative || number != alternativeDetail || area != areaIndex || branch != branchIndex)
                    {
                        areaIndex = area;
                        branchIndex = branch;
                        inspectAlternative = showB;
                        alternativeDetail = number;
                        matrix = showB ? selected[number - 1].Ordinary : current.Segments[detail - 1];
                        step = matrix.Placements.Count;
                    }
                }
            }
            DrawMatrix();
            if (!inspectAlternative) GUILayout.Label(summary, EditorStyles.wordWrappedLabel);
            EditorGUILayout.EndScrollView();
        }

        private static bool Recoverable(Exception ex) =>
            ex is ArgumentException || ex is InvalidOperationException || ex is IOException ||
            ex is UnauthorizedAccessException || ex is InvalidDataException;

        private void OpenRecording()
        {
            string path = EditorUtility.OpenFilePanel("Apri un livello di Sphere Corridor", "", "json");
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                if (new FileInfo(path).Length > GeneratedLevel.MaxFileBytes)
                    throw new InvalidDataException("Il file supera il limite di 16 MiB.");
                Refresh(File.ReadAllText(path, new UTF8Encoding(false, true)));
            }
            catch (Exception ex) when (Recoverable(ex))
            {
                fileStatus = null;
                error = ex.Message;
            }
        }

        private void SaveRecording()
        {
            string path = EditorUtility.SaveFilePanel("Esporta livello", "",
                $"Sphere-Corridor-L{level}-T{tier}-{seed}-{PreviewHash.Substring(0, 12)}", "json");
            if (string.IsNullOrEmpty(path)) return;
            fileStatus = error = null;
            try
            {
                if (!string.Equals(Path.GetExtension(path), ".json", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Usa l'estensione .json.");
                string json = graph == null ? current.ToJson() : GraphRecording.ToJson(graph);
                // Inspector edits outside this window may have changed the definitions.
                if (graph == null) GeneratedLevel.Load(json, profile, layout, checkTraversal ? traversal : null);
                else GraphRecording.Load(json, profile, layout, traversal, junctions);
                File.WriteAllText(path, json, new UTF8Encoding(false));
                fileStatus = $"Livello esportato in {path}";
            }
            catch (Exception ex) when (Recoverable(ex))
            {
                error = ex.Message;
            }
        }

        private void Refresh(string json = null)
        {
            fileStatus = error = null;
            try
            {
                if (checkTraversal && traversal == null) throw new InvalidOperationException("Seleziona un profilo di manovra.");
                if (checkTraversal && Math.Abs(Time.fixedDeltaTime - traversal.PhysicsStep) > .00001f)
                    throw new InvalidOperationException("Il passo di fisica del profilo differisce dal progetto.");
                var rules = checkTraversal ? traversal : null;
                int inspect = Math.Max(1, detail);
                bool useGraph = json == null ? graphPreview : GraphRecording.Version(json) >= 2;
                GeneratedGraph candidate = null;
                if (useGraph)
                    candidate = json == null
                        ? GeneratedGraph.Generate(profile, layout, rules, junctions, level, tier, seed, inspect)
                        : GraphRecording.Load(json, profile, layout, rules, junctions, inspect);
                var result = candidate?.Main ?? (json == null
                    ? GeneratedLevel.Generate(profile, layout, rules, level, tier, seed, inspect)
                    : GeneratedLevel.Load(json, profile, layout, rules, inspect));
                string text = Describe(profile, layout, rules, result, out string description, out var selected);
                // Replace a previous preview only after the entire recording has been checked.
                graphPreview = useGraph;
                graph = candidate;
                inspectAlternative = false;
                areaIndex = branchIndex = 0;
                alternativeDetail = 1;
                current = result;
                matrix = selected;
                graphSummary = graph == null ? null : DescribeGraph(graph);
                report = graph == null ? text : graphSummary + "\nID GRAFO " + graph.GraphHash +
                    "\n\nPIANO BASE G1\n" + text;
                if (graph != null) description = "PIANO BASE G1 · esclude i raccordi e B\n" + description;
                summary = description;
                level = result.Plan.Level;
                tier = result.Plan.Tier;
                seed = result.Plan.Seed;
                detail = result.Audit.Number;
                step = matrix.Placements.Count;
                scroll = Vector2.zero;
                if (json != null) fileStatus = graph == null ? "Registrazione v1 verificata." : "Grafo e varianti verificati.";
            }
            catch (Exception ex) when (Recoverable(ex))
            {
                error = ex.Message + (current == null ? "" : " Resta visibile l'ultima anteprima valida.");
            }
        }

        private static string DescribeGraph(GeneratedGraph g)
        {
            var b = new StringBuilder();
            b.AppendLine($"G6   {g.Regions.Count} bivi   ·   {g.Graph.Nodes.Count} nodi, {g.Graph.Edges.Count} archi");
            b.AppendLine($"Rischio effettivo {g.UniqueSpent}/{g.UniqueRisk}, di cui {g.ExtraRisk} nei raccordi. Arene escluse.");
            if (g.Bend != null)
            {
                var road = g.Main.Segments[g.Main.Segments.Count - 1];
                b.AppendLine($"{road.SegmentId} · S specchio {g.Bend.Mirror} · {g.Bend.TravelLength:F1} m su 40 m · raggio stimato {g.Bend.MinimumRadius:F1} m");
                b.AppendLine($"Rischio {road.Spent}/{road.Budget} · candidati esclusi per la curva {road.CurveSkips}");
            }
            foreach (var area in g.Regions)
            {
                b.AppendLine($"{area.Fork.Id} → {area.Join.Id}   {area.TemplateId} dopo {area.First} tratti   +{area.ForkRisk} / +{area.JoinRisk}");
                for (int i = 0; i < area.Branches.Count; ++i)
                {
                    long risk = 0, unspent = 0, excess = 0;
                    foreach (var n in area.Branches[i]) { risk += n.OrdinaryBudget; unspent += n.Ordinary.Remaining; excess += n.Ordinary.Overrun; }
                    var v = area.Variants[i];
                    var shape = v.Geometry.ReturnShape;
                    b.AppendLine($"{(char)('A' + i)}   {area.Branches[i].Count} tratti   ·   speso {risk-unspent+excess}/{risk}, extra {excess}   ·   {v.Id}" +
                        $"   ·   {shape.TravelLength:F1} m su {shape.ProjectedLength} m   ·   pendenza max {shape.MaximumGrade:P0}");
                }
            }
            return b.ToString();
        }

        private void DrawMatrix()
        {
            int count = matrix.Placements.Count;
            EditorGUILayout.LabelField($"{(inspectAlternative ? $"F{areaIndex+1:D2} / {(char)('A'+branchIndex)}" : "Base")} · Tratto {matrix.Index + 1}   ·   X verso il traguardo →", EditorStyles.boldLabel);
            if (count > 0) step = EditorGUILayout.IntSlider("Inserimenti visibili", step, 0, count);
            showPassage = EditorGUILayout.Toggle("Percorso finale", showPassage);
            int balance = matrix.Budget;
            for (int i = 0; i < step; i++) balance -= matrix.Placements[i].Rule.Cost;

            const int columns = SegmentLayoutProfile.Columns;
            const int lanes = SegmentLayoutProfile.Lanes;
            const int height = 23;
            float cell = Mathf.Clamp((position.width - 64f) / columns, 23f, 42f);
            var area = GUILayoutUtility.GetRect(cell * (columns + 1), height * (lanes + 3));
            var style = new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter, fontSize = 11 };
            style.normal.textColor = Color.white;
            Rect Tile(int x, int lane) => new Rect(area.x + (x + 1) * cell,
                area.y + (lanes + 1 - lane) * height, cell - 1, height - 1);

            void Cell(int x, int lane, Color color, string text, string hint)
            {
                Rect rect = Tile(x, lane);
                EditorGUI.DrawRect(rect, color);
                GUI.Label(rect, new GUIContent(text, hint), style);
            }

            var wall = new Color(.21f, .28f, .36f);
            var safe = new Color(.13f, .29f, .44f);
            var vacant = new Color(.13f, .16f, .21f);
            var route = new Color(.07f, .36f, .32f);
            for (int x = 0; x < columns; x++)
            {
                GUI.Label(Tile(x, lanes + 1), x.ToString(), EditorStyles.centeredGreyMiniLabel);
                Cell(x, lanes, wall, "M", "Parete lontana");
                Cell(x, -1, wall, "M", "Parete vicina");
                bool protectedColumn = x < matrix.EntryColumns || x >= columns - matrix.ExitColumns;
                for (int lane = 0; lane < lanes; lane++)
                {
                    bool path = showPassage && (lane == matrix.Passage[x] || lane == matrix.Passage[x] + 1);
                    string marker = "•";
                    if (path && checkTraversal)
                    {
                        for (int j = x + 1; j <= x + traversal.ShiftColumns && j < columns; j++)
                        {
                            int delta = matrix.Passage[j] - matrix.Passage[x];
                            if (delta == 0) continue;
                            marker = delta > 0 ? "↑" : "↓";
                            break;
                        }
                    }
                    Cell(x, lane, path ? route : protectedColumn ? safe : vacant,
                        path ? marker : protectedColumn ? "=" : "", $"[{x},{lane}]");
                }
            }

            for (int lane = 0; lane < lanes; lane++)
                GUI.Label(Tile(-1, lane), lane.ToString(), EditorStyles.centeredGreyMiniLabel);
            for (int i = 0; i < step; i++)
            {
                var placement = matrix.Placements[i];
                int x = placement.Column;
                int lane = placement.Lane;
                string tooltip = $"#{i + 1}  {placement.Rule.Id}  [{x},{lane}]  {placement.QuarterTurns * 90}°";
                var accent = i == step - 1 ? new Color(.66f, .31f, .06f) : new Color(.35f, .29f, .52f);
                if (placement.Rule.Source is BoundaryTileDefinition panel)
                {
                    if (panel.Kind == BoundaryKind.Reflector)
                    {
                        Cell(x, lane == 0 ? -1 : lanes, accent, "R", tooltip + " · riflettore");
                        continue;
                    }
                    if (panel.IsClosingWall)
                    {
                        tooltip = $"#{i + 1}  {panel.StableId}  X{x} · frena e attendi la riapertura";
                        Cell(x, -1, accent, (i + 1).ToString(), tooltip);
                        Cell(x, lanes, accent, (i + 1).ToString(), tooltip);
                        for (int j = 0; j < lanes / 2; j++)
                        {
                            Cell(x, j, accent, ">", tooltip);
                            Cell(x, lanes - 1 - j, accent, "<", tooltip);
                        }
                        continue;
                    }
                    for (int col = x; col < x + placement.Rule.Length; col++)
                        Cell(col, lane == 0 ? -1 : lanes, accent, panel.ExposesEdge ? "!" : (i + 1).ToString(),
                            tooltip + (panel.ExposesEdge ? " · uscita letale" : " · ingresso colpi"));

                    if (panel.LatchDepth > 0f) Cell(x, lane, accent, "+", tooltip);
                    continue;
                }

                var rect = placement.Footprint;
                for (int column = rect.xMin; column < rect.xMax; column++)
                {
                    for (int row = rect.yMin; row < rect.yMax; row++)
                    {
                        string marker = column == x && row == lane ? (i + 1).ToString() : "+";
                        if (placement.Rule.Source is FloorTileDefinition tile) marker = tile.Symbol + marker;
                        if (placement.Rule.Source is SegmentPlaceableDefinition device && device.IsDevice)
                        {
                            marker = device.Device switch
                            {
                                Mechanism.Spikes => "P", Mechanism.HingedPlate => row == rect.yMin ? "↑" : "X",
                                Mechanism.PulseFence => "~", Mechanism.Reflector => "R",
                                Mechanism.SwitchFence => column == rect.xMin && (row == 2 || row == 3)
                                    ? "ON" : column == rect.xMax - 1 ? "~" : "·",
                                Mechanism.RisingSaw => "LV", Mechanism.SlidingSaw => "LO",
                                Mechanism.Roller => "O", _ => "N"
                            };
                        }
                        if (showPassage && matrix.Traversal.Action != Crossing.Drive &&
                            column == matrix.Traversal.Column && row >= matrix.Passage[column] &&
                            row <= matrix.Passage[column] + 1)
                            marker = matrix.Traversal.Action == Crossing.Wait ? "A" : matrix.Traversal.Action == Crossing.Jump ? "S" : "T";
                        Cell(column, row, accent, marker, tooltip);
                    }
                }
            }
            GUILayout.Label($"Spesa visibile {matrix.Budget - balance}/{matrix.Budget}   ·   " +
                "M parete   = zona protetta   • passaggio finale   + estensione   V vuoto   E scarica   G ghiaccio   >> spinta   F fragile   Ø a tempo   D antiscudo   A allarme   ↑↓ cambio corsia   S salto   T tiro   R riflettore   P punte   X schiacciamento   ~ campo   ON piastra   LV/LO lame   O rullo   N nube", EditorStyles.wordWrappedLabel);
            if (step > 0)
            {
                var last = matrix.Placements[step - 1];
                GUILayout.Label($"#{step}  {last.Rule.Id}  [{last.Column},{last.Lane}]    " +
                    $"{last.PositionCount} posizioni ammesse    costo {last.Rule.Cost}", EditorStyles.wordWrappedLabel);
            }
            EditorGUILayout.Space();
        }

        private static string Describe(LevelGenerationProfile profile, SegmentLayoutProfile layout,
            TraversalProfile traversal, GeneratedLevel generated, out string summary, out ComposedSegment matrix)
        {
            var plan = generated.Plan;
            var selection = generated.Audit;
            int detail = selection.Number;
            var rows = new StringBuilder();
            var log = new StringBuilder();
            var breakdown = new StringBuilder();
            int firstRow = (detail - 1) / 30 * 30;
            matrix = null;
            int unused = 0;
            rows.AppendLine(firstRow == 0 ? "Partenza  ·  rischio 0" : "…");
            foreach (var segment in generated.Segments)
            {
                int number = segment.Index + 1;
                bool selected = number == detail;
                int budget = segment.Budget;
                int remaining = budget;
                if (selected) AppendPool(log, selection, plan, number);

                int anchors = 0;
                float movement = 0, combat = 0, speed = 0, environment = 0, resource = 0;
                breakdown.Append($"\n{number:00} [{budget}]");
                foreach (var placement in segment.Placements)
                {
                    anchors++;
                    remaining = Math.Max(0, remaining - placement.Rule.Cost);
                    var draw = placement.Draw;
                    string target = placement.IsWallPair ? $"X{placement.Column} entrambe le pareti" : placement.IsWall
                        ? $"X{placement.Column} {(placement.Lane == 0 ? "vicina" : "lontana")}"
                        : $"[{placement.Column},{placement.Lane}] {placement.QuarterTurns * 90}°";
                    if (segment.IsFlyby && placement.Rule.Exterior != null)
                        target += $" · Raider {segment.FlybySpeed:F2} m/s · fuoco continuo";
                    breakdown.Append($"  {draw.Rule.Id}({draw.Rule.Cost}) {target}");
                    if (selected)
                    {
                        var v = draw.Rule.Pressure;
                        movement += v.Movement;
                        combat += v.Combat;
                        speed += v.Speed;
                        environment += v.Environment;
                        resource += v.Resource;
                        log.AppendLine($"#{anchors}   {draw.Rule.Id}   {target}    −{draw.Rule.Cost}   residuo {remaining}");
                        log.AppendLine((draw.IsRequired ? $"Richiesto da {draw.RequiredBy}   " :
                            $"Tipo {draw.Ticket} su 0–{draw.TotalWeight - 1}   ") +
                            $"posizione {placement.PositionTicket} su 0–{placement.PositionCount - 1}");
                    }
                }

                unused += remaining;
                breakdown.Append($"   residuo {remaining} · extra {segment.Overrun}");
                bool visible = number > firstRow && number <= firstRow + 30;
                if (visible) rows.AppendLine($"{number:00}    {segment.Spent}/{budget} punti    " +
                    $"{anchors} elementi    residuo {remaining}    extra {segment.Overrun}");
                if (selected)
                {
                    matrix = segment;
                    if (segment.Reward != null)
                        log.AppendLine($"Bonus {segment.Reward.Label} su {segment.Placements[segment.RewardIndex].Rule.Id}");
                    var blueprint = matrix.CreateBlueprint();
                    try
                    {
                        if (!blueprint.IsValid(out string reason)) throw new InvalidOperationException(reason);
                    }
                    finally
                    {
                        UnityEngine.Object.DestroyImmediate(blueprint);
                    }
                    if (traversal != null)
                    {
                        var action = matrix.Traversal;
                        log.AppendLine($"\nMANOVRE v{traversal.Version}   ·   crociera {traversal.Cruise:0.##} m/s   ·   cambio corsia {traversal.ShiftColumns} colonne");
                        log.AppendLine($"Ingombro con margine ±{traversal.Extent:0.00} m   ·   preavviso e arresto {traversal.StopDistance:0.00} m su {traversal.VisibleDistance:0.##} m ipotizzati");
                        log.AppendLine(action.Action switch
                        {
                            Crossing.Wait when matrix.Placements.Any(p => p.Rule.Source is SegmentPlaceableDefinition device &&
                                device.Device == Mechanism.SwitchFence) => $"Colonna {action.Column}. Passa sulla piastra centrale per spegnere il campo.",
                            Crossing.Wait => $"Colonna {action.Column}. Frena al segnale e attendi la riapertura completa.",
                            Crossing.Jump => $"Salto sulla colonna {action.Column}. Tieni premuto. Stacco tra {traversal.Extent + traversal.Cruise * traversal.JumpWindow:0.00} e {traversal.Extent:0.00} m prima del bordo.",
                            Crossing.Fire => $"Colonna {action.Column}. Tieni premuto il tiro base per {action.Shots} colpi, in asse da {Math.Floor(traversal.VisibleDistance / SegmentLayoutProfile.CellSize) * SegmentLayoutProfile.CellSize:0} m dal centro.",
                            _ => "Passaggio a terra. Nessun salto o tiro richiesto per superare la geometria."
                        });
                        for (int x = 1; x < matrix.Passage.Count; x++)
                            if (matrix.Passage[x] != matrix.Passage[x - 1])
                                log.AppendLine($"Colonne {x - traversal.ShiftColumns}–{x}   spostamento dalla coppia {matrix.Passage[x - 1]}/{matrix.Passage[x - 1]+1} alla coppia {matrix.Passage[x]}/{matrix.Passage[x]+1}");
                        log.AppendLine("Prove scartate, inclusi i controlli ripetuti");
                        log.AppendLine($"Ingombro {selection.Rejections(TraversalRejection.Occupied)}   raccordo {selection.Rejections(TraversalRejection.Connector)}   preavviso {selection.Rejections(TraversalRejection.Warning)}");
                        log.AppendLine($"Pressioni sovrapposte {selection.Rejections(TraversalRejection.Pressure)}   manovra impossibile {selection.Rejections(TraversalRejection.Route)}");
                    }
                    else log.AppendLine("M4.2 · verifica solo geometrica.");
                    log.AppendLine(remaining == 0 ? "Budget esaurito." : "Nessun candidato ammesso.");
                    if (remaining > 0) AppendExclusions(log, selection, plan);
                    log.AppendLine($"Pressioni sommate   movimento {movement:0.##}   combattimento {combat:0.##}   " +
                        $"velocità {speed:0.##}   ambiente {environment:0.##}   risorse {resource:0.##}");
                }
                if (plan.MidBossAfter == number)
                {
                    if (visible) rows.AppendLine("Arena intermedia  ·  riservata");
                    breakdown.Append("\nArena intermedia");
                }
            }
            if (firstRow + 30 < plan.Budgets.Count)
                rows.AppendLine("… Cambia il tratto di dettaglio per vedere le altre righe.");
            else
            {
                if (plan.FinalBoss) rows.AppendLine("Arena finale  ·  riservata");
                rows.AppendLine("Arrivo  ·  rischio 0");
            }
            if (plan.FinalBoss) breakdown.Append("\nArena finale");
            breakdown.AppendLine("\nArrivo");

            long spent = generated.SpentRisk;
            summary = $"{profile.ProfileId} v{profile.ProfileVersion}   generatore {LevelBudgetPlan.GeneratorVersion}" +
                $"   catalogo {profile.Hazards.ContentVersion}   griglia v{layout.LayoutVersion}   {profile.Remainder}\n" +
                $"Livello {plan.Level}    fascia {plan.Tier}    seed {plan.Seed}\n" +
                $"{plan.Budgets.Count} tratti ordinari    {plan.SegmentCount} segmenti totali\n" +
                $"Grafo    {generated.Graph.Nodes.Count} nodi    {generated.Graph.Edges.Count} archi\n" +
                $"Rischio {plan.TotalRisk}    speso {spent}    extra {generated.OverrunRisk}    residuo {unused}    oltre tetto {plan.CappedRisk}\n\n" +
                log + "\n" + rows;
            return summary + $"\nID PARTITA {generated.RunHash}\nID PERCORSO {generated.LayoutHash}\n" +
                "\nESTRAZIONI PER TRATTO   [budget]   elemento(costo)\nPartenza" + breakdown;
        }

        private static void AppendPool(StringBuilder log, SegmentAudit selection, LevelBudgetPlan plan, int number)
        {
            log.AppendLine($"TRATTO {number}   ·   Primo sorteggio   ·   {plan.Budgets[number - 1]} punti");
            long sum = 0;
            for (int i = 0; i < plan.Rules.Count; i++)
            {
                selection.Initial(i, out int weight);
                if (plan.Rules[i].Cost > 0) sum += weight;
            }
            log.AppendLine($"Somma pesi {sum}");
            for (int i = 0; i < plan.Rules.Count; i++)
            {
                var rule = plan.Rules[i];
                var reason = selection.Initial(i, out int weight);
                string chance = weight > 0 && rule.Cost == 0 ? $"peso {weight} · estrazione dopo i pericoli" :
                    weight > 0 ? $"peso {weight}   {100d * weight / sum:F1}%" : Explain(reason);
                log.AppendLine($"{rule.Id}    {rule.Length}×{rule.Width}    costo {rule.Cost}    {chance}");
                if (rule.Exterior != null)
                    log.AppendLine($"   Raider da L{rule.Exterior.FlybyFrom} · {rule.Exterior.FlybyPercent}% sui rettilinei senza rotaia · senza preavviso");
                if (rule.Weapon != null)
                    log.AppendLine($"   {rule.Weapon.StableId}   HP {rule.Stats[ElementParameter.Integrity]:0.##}   " +
                        $"danno {rule.Stats[ElementParameter.Damage]:0.##}   preavviso {rule.Stats[ElementParameter.Warning]:0.##} s");
            }
            log.AppendLine();
        }

        private static void AppendExclusions(StringBuilder log, SegmentAudit selection, LevelBudgetPlan plan)
        {
            for (int i = 0; i < plan.Rules.Count; i++)
                log.AppendLine($"{plan.Rules[i].Id}   {Explain(selection.Final(i))}");
        }

        private static string Explain(HazardExclusion reason) => reason switch
        {
            HazardExclusion.Level => "livello insufficiente",
            HazardExclusion.Tier => "fascia insufficiente",
            HazardExclusion.Weight => "peso nullo",
            HazardExclusion.Cost => "costo oltre il residuo",
            HazardExclusion.Quota => "quota raggiunta",
            HazardExclusion.Cooldown => "intervallo di riuso",
            HazardExclusion.Dependency => "dipendenza non disponibile",
            HazardExclusion.Space => "nessuna posizione compatibile",
            _ => "ammesso"
        };
    }
}

using System;
using System.Linq;
using SphereCorridor.Corridor;
using SphereCorridor.Corridor.Generation;
using SphereCorridor.Corridor.Grid;
using UnityEditor;
using UnityEngine;
using Stat = SphereCorridor.Corridor.Generation.ElementParameter;

namespace SphereCorridor.Editor
{
    /// <summary>The parameter list is produced by the same schema as generation and combat.</summary>
    internal sealed class ElementBalancePanel
    {
        private int selected;
        private int level = 10;
        private int comparison = 30;
        private Vector2 scroll;
        private string check;
        private static readonly string[] Formulas = { "Costante", "Lineare", "A gradini", "Quadratica" };

        private static string Label(Stat key) => key switch
        {
            Stat.BaseRisk => "Rischio base", Stat.Weight => "Peso", Stat.Quota => "Limite per segmento",
            Stat.Cooldown => "Pausa in segmenti", Stat.DropPercent => "Rilascio (%)",
            Stat.Integrity => "Integrità", Stat.Damage => "Danno base", Stat.ContactDamage => "Danno da contatto",
            Stat.Detection => "Attivazione (m)", Stat.Warning => "Preavviso (s)", Stat.FireInterval => "Intervallo (s)",
            Stat.ShotSpeed => "Velocità colpo (m/s)", Stat.ShotLifetime => "Durata colpo o traccia (s)",
            Stat.BeamRange => "Portata laser (m)", Stat.BurstSize => "Colpi per raffica",
            Stat.LaunchSpeed => "Lancio (m/s)", Stat.SpeedFactor => "Fattore velocità",
            Stat.TurnRate => "Virata (°/s)", Stat.TrackingTime => "Inseguimento (s)",
            Stat.SlowTime => "Frenata (s)", Stat.LockTime => "Blocco (s)",
            Stat.BurstSpacing => "Pausa raffica (s)", Stat.PatrolRadius => "Raggio pattuglia (m)",
            Stat.HuntReach => "Spazio iniziale riservato (m)",
            Stat.HuntSpeed => "Velocità di caccia (m/s)",
            Stat.HuntAlert => "Tempo di allerta (s)",
            Stat.HuntMemory => "Memoria visiva (s)",
            Stat.TailSpeed => "Inseguimento dopo il sorpasso (m/s)",
            Stat.RamAttempts => "Cariche per incontro",
            Stat.RamRecovery => "Recupero dopo mancato impatto (s)",
            Stat.PhaseThreshold => "Soglia fase II (quota integrità)",
            Stat.PhasePause => "Cambio fase (s)",
            Stat.PhaseRadius => "Raggio fase II (fattore)",
            Stat.RepairCharges => "Riparazioni disponibili",
            Stat.RepairSeconds => "Tempo di riparazione (s)",
            Stat.RamSpeed => "Velocità di carica (m/s)",
            Stat.RamWarning => "Preavviso carica (s)",
            Stat.PatrolSpeed => "Frequenza pattuglia (rad/s)", Stat.MinimumShotDistance => "Tiro minimo (m)",
            Stat.TravelTime => "Tempo corsa (s)", Stat.HoldTime => "Tenuta (s)",
            Stat.ClosedTime => "Chiusura (s)", Stat.OpenTime => "Apertura (s)", Stat.Grip => "Aderenza",
            Stat.SpeedGain => "Spinta (m/s)", Stat.Duration => "Durata effetto (s)",
            Stat.SoundRadius => "Raggio sonoro (m)", Stat.Amount => "Quantità", _ => key.ToString()
        };

        internal void Draw(CorridorRunDefinition run)
        {
            if (run == null || run.LevelProfile == null || run.LevelProfile.Hazards == null ||
                run.LevelProfile.Hazards.Bonuses == null || run.Arena == null)
            {
                EditorGUILayout.HelpBox("Controlla i collegamenti di StandardRun.", MessageType.Error);
                return;
            }
            var catalog = run.LevelProfile.Hazards;
            var rules = catalog.Entries;
            var bonuses = catalog.Bonuses.Entries;
            var names = rules.Select(r => r?.Id ?? "?").Concat(new[] { "mid_guardian", "final_guardian" })
                .Concat(bonuses.Select(b => "Bonus / " + b?.Id)).ToArray();
            int previous = selected;
            selected = EditorGUILayout.Popup("Elemento", Mathf.Clamp(selected, 0, names.Length - 1), names);
            int first = Math.Max(1, EditorGUILayout.IntField("Livello A", level));
            int second = Math.Max(1, EditorGUILayout.IntField("Livello B", comparison));
            if (selected != previous || first != level || second != comparison) check = null;
            level = first;
            comparison = second;
            if (previous != selected) scroll = Vector2.zero;
            scroll = EditorGUILayout.BeginScrollView(scroll);
            try
            {
                UnityEngine.Object asset;
                string path;
                Func<int, bool, ElementStats> resolve;
                HazardRule hazard = null;
                int surcharge = 0, secondSurcharge = 0;
                if (selected < rules.Count)
                {
                    asset = catalog;
                    hazard = rules[selected];
                    resolve = hazard.Preview;
                    path = $"rules.Array.data[{selected}].modifiers";
                    secondSurcharge = surcharge = hazard.Weapon?.RiskBonus ?? 0;
                    string size = hazard.Source is BoundaryTileDefinition wall && wall.IsClosingWall
                        ? "Due lati, una sola estrazione" : $"{hazard.Length} × {hazard.Width} celle";
                    GUILayout.Label($"Disponibile da L{hazard.MinimumLevel} · fascia {hazard.MinimumTier} · {size}");
                    if (hazard.RequiredHazards.Count > 0)
                        GUILayout.Label("Richiede " + string.Join(", ", hazard.RequiredHazards));
                }
                else if (selected < rules.Count + 2)
                {
                    bool final = selected == rules.Count + 1;
                    asset = run;
                    path = final ? "arena.finalModifiers" : "arena.midModifiers";
                    resolve = (n, original) => run.Arena.Resolve(final, n, original);
                    surcharge = run.Arena.PatrolAt(final, level).Weapon.RiskBonus;
                    secondSurcharge = run.Arena.PatrolAt(final, comparison).Weapon.RiskBonus;
                    GUILayout.Label($"A · {run.Arena.HullAt(final, level).StableId}    B · {run.Arena.HullAt(final, comparison).StableId}");
                    GUILayout.Label("La presenza del guardiano segue la programmazione delle arene.");
                }
                else
                {
                    int i = selected - rules.Count - 2;
                    asset = catalog.Bonuses;
                    path = $"entries.Array.data[{i}].modifiers";
                    resolve = bonuses[i].Resolve;
                    GUILayout.Label($"Disponibile da L{bonuses[i].MinimumLevel} · {bonuses[i].Label}");
                }

                var baseline = resolve(level, true);
                bool exterior = hazard?.Exterior != null;
                var keys = baseline.Parameters.Where(k => !exterior ||
                    (k != Stat.MinimumShotDistance && k != Stat.ContactDamage && k != Stat.DropPercent))
                    .OrderBy(k => k).ToArray();
                string Caption(Stat key) => exterior && key == Stat.PatrolSpeed ? "Velocità di volo (m/s)" :
                    exterior && key == Stat.FireInterval ? "Inizio raffiche (s)" : Label(key);
                if (exterior)
                    GUILayout.Label($"Varco riservato · lato alto {hazard.Exterior.FarPercent}% · lato basso {100 - hazard.Exterior.FarPercent}%");
                var data = new SerializedObject(asset);
                if (hazard != null)
                {
                    var choices = rules.Where(x => x != null && x.Id != hazard.Id)
                        .Select(x => x.Id).OrderBy(id => id, StringComparer.Ordinal).ToArray();
                    DrawRequirements(data.FindProperty($"rules.Array.data[{selected}].requiredHazards"), choices);
                }
                var list = data.FindProperty(path);
                DrawModifiers(list, keys, Caption);
                if (data.ApplyModifiedProperties()) check = null;
                if (GUILayout.Button(hazard == null ? "Salva modificatori" : "Salva requisiti e modificatori")) AssetDatabase.SaveAssetIfDirty(asset);
                var left = resolve(level, false);
                var right = resolve(comparison, false);
                EditorGUILayout.Space();
                GUILayout.Label("Valori per livello", EditorStyles.boldLabel);
                Row("Parametro", $"Base L{level}", $"L{level}", $"L{comparison}");
                foreach (var key in keys)
                    Row(Caption(key), Format(baseline, key), Format(left, key), Format(right, key));
                if (left.Has(Stat.BaseRisk) && (hazard == null || hazard.Weapon != null))
                    Row("Totale con arma", Total(baseline), Total(left),
                        ((long)right.Integer(Stat.BaseRisk) + secondSurcharge).ToString());
                string Total(ElementStats stats) => ((long)stats.Integer(Stat.BaseRisk) + surcharge).ToString();
                if (hazard != null)
                {
                    ExplainEligibility(run, hazard, left);
                    if (level != comparison) ExplainEligibility(run, hazard, right);
                }
                EditorGUILayout.HelpBox("La base include il peso originale al livello A. I valori sono calcolati anche prima dello sblocco. Le tabelle tematiche intervengono dopo questo calcolo.", MessageType.Info);
                if (GUILayout.Button("Verifica entrambi i livelli · fascia 1 · seed 5"))
                {
                    foreach (int test in new[] { level, comparison })
                    {
                        var route = run.GeneratePlayable(test, 1, 5);
                        run.Arena.ExtraRisk(route.Level.Plan);
                        run.Arena.Resolve(false, test);
                        run.Arena.Resolve(true, test);
                    }
                    check = "Generazione riuscita. La selezione casuale può escludere l’elemento.";
                }
                if (!string.IsNullOrEmpty(check)) EditorGUILayout.HelpBox(check, MessageType.Info);
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException || ex is OverflowException)
            {
                check = null;
                EditorGUILayout.HelpBox(ex.Message, MessageType.Error);
            }
            finally { EditorGUILayout.EndScrollView(); }
        }

        private static void DrawRequirements(SerializedProperty list, string[] ids)
        {
            GUILayout.Label("Requisiti nello stesso segmento", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Ogni elemento elencato è obbligatorio. Il gruppo può superare il rischio previsto.", MessageType.Info);
            var used = Enumerable.Range(0, list.arraySize).Select(i => list.GetArrayElementAtIndex(i).stringValue).ToArray();
            for (int i = 0; i < used.Length; ++i)
            {
                string current = used[i];
                var options = ids.Where(id => id == current || !used.Contains(id)).ToArray();
                int index = Array.IndexOf(options, current);
                if (index < 0 || used.Count(id => id == current) > 1)
                    EditorGUILayout.HelpBox($"Requisito non valido o ripetuto [{current}]", MessageType.Error);
                EditorGUILayout.BeginHorizontal();
                int picked = EditorGUILayout.Popup($"Richiede {i + 1}", index, options);
                bool remove = GUILayout.Button("Rimuovi", GUILayout.Width(95));
                EditorGUILayout.EndHorizontal();
                if (remove)
                {
                    list.DeleteArrayElementAtIndex(i);
                    return;
                }
                if (picked >= 0 && picked != index)
                {
                    list.GetArrayElementAtIndex(i).stringValue = options[picked];
                    return;
                }
            }
            var free = new[] { "Aggiungi…" }.Concat(ids.Except(used)).ToArray();
            int add = EditorGUILayout.Popup("Nuovo requisito", 0, free);
            if (add <= 0) return;
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).stringValue = free[add];
        }

        private static void ExplainEligibility(CorridorRunDefinition run, HazardRule hazard, ElementStats stats)
        {
            if (stats.Level < hazard.MinimumLevel)
                EditorGUILayout.HelpBox($"L{stats.Level} · Elemento ancora bloccato.", MessageType.Info);
            if (hazard.Exterior != null &&
                (stats[Stat.Detection] < run.Traversal.StopDistance + 1 ||
                 stats[Stat.Detection] > run.Traversal.VisibleDistance || stats[Stat.Warning] < run.Traversal.ReactionSeconds))
                EditorGUILayout.HelpBox($"L{stats.Level} · Spazio di frenata o preavviso insufficiente. Passaggio escluso.", MessageType.Error);
            if (stats.Walls != null && !run.Traversal.CanStopBefore(stats.Walls))
                EditorGUILayout.HelpBox($"L{stats.Level} · La frenata richiede più spazio. Il generatore escluderà la coppia.", MessageType.Error);
            if (hazard.Source is SegmentPlaceableDefinition item && item.Sentry != null && !item.Sentry.Specialist &&
                !run.Traversal.CanDodge(item.Sentry, hazard.Weapon, stats))
                EditorGUILayout.HelpBox($"L{stats.Level} · Schivata non dimostrata. Il generatore escluderà il nemico.", MessageType.Error);
        }

        private static string Format(ElementStats stats, Stat key) => stats.Has(key) ? stats[key].ToString("0.####") : "—";

        private static void Row(string label, string basis, string a, string b)
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(205));
            GUILayout.Label(basis, GUILayout.Width(90));
            GUILayout.Label(a, GUILayout.Width(90));
            GUILayout.Label(b, GUILayout.Width(90));
            EditorGUILayout.EndHorizontal();
        }

        private static void DrawModifiers(SerializedProperty list, Stat[] keys, Func<Stat, string> caption)
        {
            var labels = keys.Select(caption).ToArray();
            GUILayout.Label("Modificatori di livello", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Gli incrementi si sommano. Le percentuali si calcolano sul valore di base. La crescita si ferma al livello limite.", MessageType.Info);
            for (int i = 0; i < list.arraySize; i++)
            {
                var row = list.GetArrayElementAtIndex(i);
                SerializedProperty Field(string name) => row.FindPropertyRelative(name);
                EditorGUILayout.BeginHorizontal();
                Field("enabled").boolValue = EditorGUILayout.Toggle($"Attivo · {i + 1}", Field("enabled").boolValue);
                bool remove = GUILayout.Button("Rimuovi", GUILayout.Width(95));
                EditorGUILayout.EndHorizontal();
                if (remove)
                {
                    list.DeleteArrayElementAtIndex(i);
                    break;
                }
                int index = Array.IndexOf(keys, (Stat)Field("parameter").intValue);
                int next = EditorGUILayout.Popup("Parametro", index, labels);
                if (next >= 0) Field("parameter").intValue = (int)keys[next];
                else EditorGUILayout.HelpBox("Seleziona un parametro applicabile.", MessageType.Error);
                var formula = Field("formula");
                formula.intValue = EditorGUILayout.Popup("Formula", formula.intValue, Formulas);
                EditorGUILayout.PropertyField(Field("amount"), new GUIContent("Incremento (+ o −)"));
                EditorGUILayout.PropertyField(Field("percent"), new GUIContent("In percentuale"));
                EditorGUILayout.PropertyField(Field("startLevel"), new GUIContent("Livello iniziale"));
                if (formula.intValue == (int)GrowthFormula.Constant)
                    GUILayout.Label("L’incremento si applica subito dal livello iniziale.");
                else
                    GUILayout.Label("La crescita parte da zero al livello iniziale.");
                if (formula.intValue != (int)GrowthFormula.Constant)
                    EditorGUILayout.PropertyField(Field("capLevel"), new GUIContent("Livello limite"));
                if (formula.intValue == (int)GrowthFormula.Steps)
                    EditorGUILayout.PropertyField(Field("stepLevels"), new GUIContent("Livelli per gradino"));
                EditorGUILayout.Space();
            }
            if (!GUILayout.Button("Aggiungi modificatore")) return;
            int slot = list.arraySize;
            list.arraySize = slot + 1;
            var added = list.GetArrayElementAtIndex(slot);
            added.FindPropertyRelative("enabled").boolValue = false;
            added.FindPropertyRelative("parameter").intValue = (int)keys[0];
            added.FindPropertyRelative("formula").intValue = (int)GrowthFormula.Steps;
            added.FindPropertyRelative("startLevel").intValue = 1;
            added.FindPropertyRelative("capLevel").intValue = 21;
            added.FindPropertyRelative("stepLevels").intValue = 5;
            added.FindPropertyRelative("amount").floatValue = 1;
            added.FindPropertyRelative("percent").boolValue = false;
        }
    }
}

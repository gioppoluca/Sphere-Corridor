using System;
using System.IO;
using System.Linq;
using SphereCorridor.Corridor;
using SphereCorridor.Corridor.Generation;
using UnityEditor;
using UnityEngine;

namespace SphereCorridor.Editor
{
    /// <summary>Inspect or verify a series without changing the gameplay scene or recording.</summary>
    public sealed class CampaignPreviewWindow : EditorWindow
    {
        [SerializeField] private CorridorRunDefinition run;
        [SerializeField] private int length = 6, tier = 1, seed = 2201, mood, stage = 1;
        [SerializeField] private bool continuous;
        private CampaignPlan plan;
        private string detail, error;
        private Vector2 scroll;

        [MenuItem("Tools/Sphere Corridor/Generation/Campaign Preview")]
        public static void Open() => GetWindow<CampaignPreviewWindow>("Campaign Preview");

        private void OnEnable()
        {
            if (run == null) run = AssetDatabase.LoadAssetAtPath<CorridorRunDefinition>(
                "Assets/_Project/Definitions/Generation/StandardRun.asset");
        }

        private void OnGUI()
        {
            EditorGUI.BeginChangeCheck();
            run = (CorridorRunDefinition)EditorGUILayout.ObjectField("Partita", run, typeof(CorridorRunDefinition), false);
            continuous = EditorGUILayout.Toggle("Serie continua", continuous);
            length = EditorGUILayout.IntField(continuous ? "Indice della tappa" : "Numero di tappe", length);
            tier = EditorGUILayout.IntSlider("Fascia", tier, 0, 3);
            seed = EditorGUILayout.IntField("Seed della serie", seed);
            var ids = run == null || run.Campaign == null ? Array.Empty<string>() : run.Campaign.MoodIds;
            if (ids.Length > 0) mood = EditorGUILayout.Popup("Atmosfera", Mathf.Clamp(mood, 0, ids.Length - 1), ids);
            if (EditorGUI.EndChangeCheck()) { plan = null; detail = error = null; }
            if (ids.Length == 0)
            {
                EditorGUILayout.HelpBox("Assegna un profilo campagna con almeno un’atmosfera.", MessageType.Error);
                return;
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Calcola piano")) Try(() => SetPlan(continuous ?
                CampaignPlan.AtIndex(run, length, tier, ids[mood], seed) :
                CampaignPlan.Create(run, length, tier, ids[mood], seed)));
            if (GUILayout.Button("Apri e verifica JSON")) Try(() =>
            {
                string path = EditorUtility.OpenFilePanel("Piano campagna", "", "json");
                if (string.IsNullOrEmpty(path)) return;
                var loaded = CampaignPlan.Load(run, File.ReadAllText(path));
                continuous = loaded.Continuous;
                length = continuous ? loaded.Stages[0].Index : loaded.Stages.Count;
                tier = loaded.Tier;
                mood = Array.IndexOf(ids, loaded.Mood);
                seed = loaded.Seed;
                SetPlan(loaded);
            });
            if (plan != null && GUILayout.Button("Esporta JSON")) Try(() =>
            {
                string path = EditorUtility.SaveFilePanel("Piano campagna", "", "Campaign-" + seed, "json");
                if (!string.IsNullOrEmpty(path)) File.WriteAllText(path, plan.ToJson(true));
            });
            EditorGUILayout.EndHorizontal();
            if (error != null) EditorGUILayout.HelpBox(error, MessageType.Error);
            if (plan == null) return;
            GUILayout.Label($"Piano {plan.Identity.Substring(0, 16)}   ·   {plan.Mood}   ·   fascia {plan.Tier}", EditorStyles.boldLabel);
            int next = continuous || length == 1 ? plan.Stages[0].Index : EditorGUILayout.IntSlider("Tappa", stage, 1, length);
            if (stage != next) { stage = next; detail = null; scroll = Vector2.zero; }
            if (GUILayout.Button("Genera e verifica la tappa")) Try(() =>
            {
                var route = plan.Open(stage);
                detail = $"ID {route.Identity.Substring(0, 16)}   ·   {route.Graph.Nodes.Count} nodi   ·   " +
                    $"{route.Graph.Edges.Count} archi   ·   {route.Graph.Nodes.Sum(n => (long)n.OrdinaryBudget)} punti ordinari su tutti i rami";
            });
            if (detail != null) GUILayout.Label(detail, EditorStyles.wordWrappedLabel);
            if (!continuous && GUILayout.Button("Copia comandi F12"))
                EditorGUIUtility.systemCopyBuffer = $"campaign.plan {length} {tier} {plan.Mood} {seed}\ncampaign.play {stage}";
            scroll = EditorGUILayout.BeginScrollView(scroll);
            int page = (stage - plan.Stages[0].Index) / 12;
            foreach (var s in plan.Stages.Skip(page * 12).Take(12))
            {
                GUILayout.Label((s.Index == stage ? "▶  " : "") + plan.Describe(s.Index), EditorStyles.wordWrappedLabel);
                if (s.Junctions.Count > 0)
                    GUILayout.Label(string.Join("   ·   ", s.Junctions), EditorStyles.wordWrappedLabel);
                EditorGUILayout.Space();
            }
            EditorGUILayout.EndScrollView();
        }

        private void SetPlan(CampaignPlan value)
        {
            plan = value;
            stage = plan.Stages[0].Index;
            scroll = Vector2.zero;
            detail = null;
        }

        private void Try(Action action)
        {
            error = null;
            try { action(); }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException ||
                ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException)
            {
                detail = null;
                error = ex.Message;
            }
        }
    }
}

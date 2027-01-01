using System;
using SphereCorridor.Combat;
using SphereCorridor.Corridor;
using SphereCorridor.Progression;
using UnityEditor;
using UnityEngine;

namespace SphereCorridor.Editor
{
    /// <summary>Edits the actual serialized rows. No import step or generated copy.</summary>
    public sealed class WeaponTableWindow : EditorWindow
    {
        private const string Root = "Assets/_Project/Definitions/";
        private static readonly string[] Tabs = { "Armi", "Bonus", "Elementi" };
        private static readonly string[] Guns =
        {
            "stableId", "damage", "fireInterval", "minimumWarning", "riskBonus", "fireMode", "burstShotCount",
            "burstShotInterval", "projectileSpeed", "projectileLifetime", "instantBeam", "beamRange",
            "extras.bonus", "extras.percent", "damageType", "projectilePrefab", "trajectory", "beamMaterial",
            "pattern", "turnRate", "trackingTime", "slowTime", "lockTime", "rays",
            "waveWidth", "acquisitionRange", "acquisitionAngle", "tracer"
        };
        private static readonly string[] GunLabels =
        {
            "Arma", "Danno", "Intervallo s", "Avviso s", "+ Rischio", "Modalità", "Colpi",
            "Pausa s", "Velocità", "Durata s", "Laser", "Portata m", "+ Danno", "+ %", "Tipo danno",
            "Prefab", "Traiettoria", "Materiale", "Schema", "Virata °/s", "Inseguimento s", "Frenata s", "Blocco s", "Raggi",
            "Fronte onda m", "Aggancio m", "Semicono °", "Traccia"
        };
        private static readonly string[] Items =
            { "id", "amount", "capacity", "levelTransfer", "minimumLevel", "weight", "label", "model" };
        private static readonly string[] ItemLabels =
            { "Bonus", "Quantità", "Limite", "Al traguardo", "Da livello", "Peso", "Etichetta", "Modello" };
        private readonly ElementBalancePanel elements = new ElementBalancePanel();
        private int tab;
        private Vector2 scroll;
        private string result;

        [MenuItem("Tools/Sphere Corridor/Bilanciamento")]
        private static void Open() => GetWindow<WeaponTableWindow>("Bilanciamento");

        private void OnGUI()
        {
            var weapons = AssetDatabase.LoadAssetAtPath<WeaponTable>(Root + "Combat/WeaponTable.asset");
            var bonuses = AssetDatabase.LoadAssetAtPath<BonusCatalog>(Root + "Generation/StandardBonuses.asset");
            if (weapons == null || bonuses == null)
            {
                EditorGUILayout.HelpBox("Controlla WeaponTable e StandardBonuses.", MessageType.Error);
                return;
            }
            if (Application.isPlaying)
            {
                EditorGUILayout.HelpBox("Esci da Play Mode per modificare i parametri.", MessageType.Info);
                return;
            }
            tab = GUILayout.Toolbar(tab, Tabs);
            if (tab == 2)
            {
                elements.Draw(AssetDatabase.LoadAssetAtPath<CorridorRunDefinition>(Root + "Generation/StandardRun.asset"));
                return;
            }
            bool gun = tab == 0;
            EditorGUILayout.HelpBox(gun
                ? "Intervallo tra salve in secondi. Pausa tra colpi della raffica. Per il laser la durata regola la traccia e i metri regolano la portata."
                : "Keep Remaining trasferisce il saldo. Discard lo azzera. La riparazione si consuma al contatto.",
                MessageType.Info);
            var data = new SerializedObject(gun ? (UnityEngine.Object)weapons : bonuses);
            var rows = data.FindProperty(gun ? "rows" : "entries");
            var keys = gun ? Guns : Items;
            var labels = gun ? GunLabels : ItemLabels;
            scroll = EditorGUILayout.BeginScrollView(scroll);
            for (int i = -1; i < rows.arraySize; i++)
            {
                var row = i < 0 ? null : rows.GetArrayElementAtIndex(i);
                EditorGUILayout.BeginHorizontal();
                for (int j = 0; j < keys.Length; j++)
                {
                    string key = keys[j];
                    var width = GUILayout.Width(j == 0 || (gun ? j >= 14 : j == 3 || j >= 6) ? 170 : 90);
                    if (i < 0) GUILayout.Label(labels[j], EditorStyles.boldLabel, width);
                    else if (j == 0) GUILayout.Label(row.FindPropertyRelative(key).stringValue, width);
                    else
                    {
                        bool inactive = gun && ((j == 6 || j == 7) && row.FindPropertyRelative("fireMode").intValue != 1 ||
                            j == 8 && row.FindPropertyRelative("instantBeam").boolValue ||
                            (j == 11 || j == 17) && !row.FindPropertyRelative("instantBeam").boolValue);
                        if (gun && j > 18)
                        {
                            var pattern = (ShotPattern)row.FindPropertyRelative("pattern").intValue;
                            inactive = j <= 20 ? pattern != ShotPattern.Seeker :
                                j <= 22 ? pattern != ShotPattern.Web :
                                j == 23 ? pattern != ShotPattern.Radial :
                                j == 24 ? pattern != ShotPattern.Wave :
                                j <= 26 && pattern != ShotPattern.Seeker;
                        }
                        bool consumed = !gun && (j == 2 || j == 3) &&
                            row.FindPropertyRelative("kind").intValue == (int)BonusKind.Repair;
                        if (inactive || consumed) GUILayout.Label("—", width);
                        else EditorGUILayout.PropertyField(row.FindPropertyRelative(key), GUIContent.none, false, width);
                    }
                }
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndScrollView();
            if (!gun)
            {
                EditorGUILayout.PropertyField(data.FindProperty("spreadDegrees"), new GUIContent("Angolo tiro obliquo"));
                EditorGUILayout.PropertyField(data.FindProperty("growthPerLevel"), new GUIContent("Incremento %"));
                EditorGUILayout.PropertyField(data.FindProperty("maximumChance"), new GUIContent("Massimo %"));
            }
            if (data.ApplyModifiedProperties()) result = null;
            if (GUILayout.Button("Verifica tabelle e livello di prova"))
            {
                try
                {
                    if (!weapons.IsValid(out var issue)) throw new InvalidOperationException(issue);
                    var run = AssetDatabase.LoadAssetAtPath<CorridorRunDefinition>(Root + "Generation/StandardRun.asset");
                    run.GeneratePlayable(19, 1, 5);
                    result = "Verifica superata sul livello 19, fascia 1, seed 5.";
                }
                catch (Exception ex) { result = ex.Message; }
            }
            if (!string.IsNullOrEmpty(result)) EditorGUILayout.HelpBox(result, MessageType.Info);
            if (GUILayout.Button("Salva entrambe le tabelle"))
            {
                AssetDatabase.SaveAssetIfDirty(weapons);
                AssetDatabase.SaveAssetIfDirty(bonuses);
            }
        }
    }
}

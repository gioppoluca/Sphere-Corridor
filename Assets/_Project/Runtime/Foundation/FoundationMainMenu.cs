using System;
using System.IO;
using SphereCorridor.Corridor;
using SphereCorridor.Movement;
using SphereCorridor.Progression;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SphereCorridor.Foundation
{
    /// <summary>New settings and a saved journey are deliberately separate.</summary>
    public sealed class FoundationMainMenu : MonoBehaviour
    {
        private enum Row { Mode, Resume, Tier, Mood, Length, Seed, Start, Single, Quit }
        private static readonly string[] Tiers = { "Facile", "Normale", "Difficile", "Esperto" };
        [SerializeField] private CorridorRunDefinition run;
        private SphereCorridorInputActions controls;
        private CampaignSave slot;
        private CampaignSession saved;
        private string[] moods;
        private int tier = 1, mood, length = 6;
        private string seed = "2201", error;
        private Row selected;
        private bool continuous, loading, released, confirming, recover, accept, pad;
        private bool editingSeed, clearFocus;
        private string Mode => continuous ? "Serie continua" : "Campagna";
        private bool CanResume => moods.Length > 0 && (saved != null ? !saved.Completed : slot.HasBackup);
        private static string Mood(string id) => id switch
        {
            "balanced" => "Equilibrata", "tense" => "Tesa", "calm" => "Calma", _ => id
        };

        private void Awake()
        {
            controls = new SphereCorridorInputActions();
            moods = run != null && run.Campaign != null ? run.Campaign.MoodIds : Array.Empty<string>();
            ReadSlot();
        }

        private void OnEnable() => controls.UI.Enable();
        private void OnDisable() => controls.UI.Disable();
        private void OnDestroy() => controls.Dispose();

        private void ReadSlot()
        {
            saved = null;
            selected = Row.Mode;
            error = null;
            slot = new CampaignSave(Path.Combine(Application.persistentDataPath, "Progress", "Current"), continuous);
            if (moods.Length == 0) { error = "Profilo campagna mancante."; return; }
            if (!slot.Exists) return;
            try
            {
                saved = CampaignSession.Read(run, slot);
                if (!saved.Completed) selected = Row.Resume;
            }
            catch (Exception ex) when (CampaignSession.Recoverable(ex))
            {
                error = "Impossibile riprendere. " + ex.Message;
            }
        }

        private void Update()
        {
            if (loading) return;
            var ui = controls.UI;
            if (ui.Cancel.WasPressedThisFrame())
            {
                confirming = false;
                clearFocus = true;
                selected = Row.Mode;
                return;
            }
            var axis = ui.Navigate.ReadValue<Vector2>();
            if (axis.sqrMagnitude < .09f) released = true;
            if (released && axis.sqrMagnitude > .36f)
            {
                pad = ui.Navigate.activeControl?.device is UnityEngine.InputSystem.Gamepad;
                released = false;
                clearFocus = true;
                if (confirming) accept = !accept;
                else if (Mathf.Abs(axis.y) >= Mathf.Abs(axis.x))
                {
                    int count = (int)Row.Quit + 1;
                    do selected = (Row)(((int)selected + (axis.y > 0 ? -1 : 1) + count) % count);
                    while ((selected == Row.Resume && !CanResume) || (continuous && selected == Row.Length) ||
                        (moods.Length == 0 && selected >= Row.Resume && selected <= Row.Start));
                }
                else Change(selected, axis.x > 0 ? 1 : -1);
            }
            if (ui.Submit.WasPressedThisFrame())
            {
                pad = ui.Submit.activeControl?.device is UnityEngine.InputSystem.Gamepad;
                if (confirming) Confirm(accept);
                else if (editingSeed && selected == Row.Seed)
                {
                    clearFocus = true;
                    selected = Row.Start;
                }
                else Activate(selected);
            }
        }

        private void Change(Row row, int direction)
        {
            switch (row)
            {
                case Row.Mode:
                    continuous = !continuous;
                    ReadSlot();
                    selected = Row.Mode;
                    break;
                case Row.Tier: tier = (tier + direction + Tiers.Length) % Tiers.Length; break;
                case Row.Mood: mood = (mood + direction + moods.Length) % moods.Length; break;
                case Row.Length: length = Mathf.Clamp(length + direction, 1, 99); break;
                case Row.Seed:
                    int.TryParse(seed, out int n);
                    seed = Mathf.Clamp(n + direction, 0, 999999999).ToString();
                    break;
            }
        }

        private void Activate(Row row)
        {
            if (loading) return;
            clearFocus = true;
            selected = row;
            switch (row)
            {
                case Row.Single:
                    loading = true;
                    if (GameBootstrap.Instance != null) GameBootstrap.Instance.LoadGameplay();
                    else SceneManager.LoadSceneAsync(SceneIds.GameplayName);
                    break;
                case Row.Quit:
                    if (GameBootstrap.Instance != null) GameBootstrap.Instance.QuitApplication();
                    else Application.Quit();
                    break;
                case Row.Resume:
                    if (!CanResume) return;
                    if (saved != null) Play(false, false);
                    else Ask(true);
                    break;
                case Row.Start:
                    if (!int.TryParse(seed, out _)) { error = "Inserisci un seed numerico."; return; }
                    if (slot.Exists) Ask(false);
                    else Play(true, false);
                    break;
                case Row.Seed:
                    clearFocus = true;
                    seed = UnityEngine.Random.Range(1, 1000000000).ToString();
                    break;
                default: Change(row, 1); break;
            }
        }

        private void Ask(bool backup)
        {
            recover = backup;
            confirming = true;
            accept = false;
        }

        private void Confirm(bool yes)
        {
            confirming = false;
            if (yes) Play(!recover, true);
        }

        private void Play(bool create, bool overwrite)
        {
            try
            {
                if (create)
                    saved = CampaignSession.Start(run, slot, length, tier, moods[mood], int.Parse(seed), overwrite);
                else if (overwrite) saved = CampaignSession.Read(run, slot, true);
                if (saved.Completed) { error = null; return; }
                loading = GameBootstrap.ReloadCourse(saved.Open(), saved);
                error = loading ? null : "Caricamento non disponibile. Riprova.";
            }
            catch (Exception ex) when (CampaignSession.Recoverable(ex))
            {
                error = ex.Message;
            }
        }

        private static void Fill(Rect area, Color color)
        {
            var old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = old;
        }

        private static void Text(Rect rect, string value, int size, bool accent = false)
        {
            var style = new GUIStyle(GUI.skin.label) { fontSize = size, alignment = TextAnchor.MiddleLeft, wordWrap = true };
            style.normal.textColor = accent ? new Color(.37f, .9f, .91f) : Color.white;
            GUI.Label(rect, value, style);
        }

        private bool Button(Row row, Rect area, string title, bool enabled = true)
        {
            GUI.enabled = enabled;
            bool hit = GUI.Button(area, (selected == row && enabled ? ">  " : "") + title,
                new GUIStyle(GUI.skin.button) { fontSize = 17 });
            GUI.enabled = true;
            return hit;
        }

        private void Selector(Row row, float y, string title, string value)
        {
            if (row == Row.Seed)
            {
                if (GUI.Button(new Rect(662, y, 137, 42), "Seed casuale")) Activate(Row.Seed);
            }
            else Text(new Rect(662, y, 150, 42), title, 17);
            if (Button(row, new Rect(810, y, 52, 42), "<"))
            {
                selected = row;
                Change(row, -1);
            }
            if (row == Row.Seed)
            {
                var rect = new Rect(870, y, 166, 42);
                if (Event.current.type == EventType.MouseDown && rect.Contains(Event.current.mousePosition))
                    selected = Row.Seed;
                GUI.SetNextControlName("CampaignSeed");
                seed = GUI.TextField(rect, seed, 9, new GUIStyle(GUI.skin.textField)
                    { fontSize = 18, alignment = TextAnchor.MiddleCenter });
            }
            else Text(new Rect(888, y, 154, 42), value, 18, selected == row);
            if (Button(row, new Rect(1044, y, 52, 42), ">"))
            {
                selected = row;
                Change(row, 1);
            }
        }

        private void OnGUI()
        {
            if (clearFocus)
            {
                GUI.FocusControl(null);
                clearFocus = false;
            }
            var previous = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(.023f, .046f, .078f));
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1280 * scale) / 2,
                (Screen.height - 720 * scale) / 2, 0), Quaternion.identity, Vector3.one * scale);
            Text(new Rect(144, 30, 600, 66), "SPHERE  CORRIDOR", 37, true);
            Fill(new Rect(148, 105, 984, 2), new Color(.21f, .7f, .75f));
            if (loading) Text(new Rect(148, 180, 760, 70), "Caricamento in corso…", 24);
            else if (confirming)
            {
                Text(new Rect(250, 210, 790, 60), Mode, 28, true);
                Text(new Rect(250, 270, 790, 76), recover ?
                    "Ripristinare la copia precedente? Sostituirà il salvataggio attuale." :
                    "Iniziare una nuova partita? Sostituirà i progressi salvati in questa modalità.", 21);
                if (GUI.Button(new Rect(250, 380, 360, 58), accept ? "Annulla" : ">  Annulla")) Confirm(false);
                else if (GUI.Button(new Rect(630, 380, 360, 58), (accept ? ">  " : "") +
                    (recover ? "Ripristina copia" : "Sostituisci e inizia"))) Confirm(true);
            }
            else DrawMenu();
            editingSeed = GUI.GetNameOfFocusedControl() == "CampaignSeed";
            GUI.matrix = previous;
        }

        private void DrawMenu()
        {
            if (Button(Row.Mode, new Rect(760, 39, 372, 50), "<     " + Mode + "     >")) Activate(Row.Mode);
            Fill(new Rect(148, 143, 436, 410), new Color(.052f, .103f, .15f));
            Fill(new Rect(620, 143, 512, 410), new Color(.052f, .103f, .15f));
            Text(new Rect(182, 160, 370, 45), "PROGRESSI   /   " + Mode.ToUpperInvariant(), 17, true);
            string state = saved == null ? (slot.Exists ? "Dati da verificare" : "Nessuna partita salvata") :
                saved.Completed ? "Campagna conclusa" : "Tappa " + saved.Position;
            Text(new Rect(182, 214, 380, 55), state, 26);
            string details = saved == null ? "I progressi si salvano a inizio tappa.\nOgni modalità ha il proprio salvataggio." :
                $"{Tiers[saved.Plan.Tier]}   /   {Mood(saved.Plan.Mood)}\nSeed  {saved.Plan.Seed}\n\nTappe superate  {saved.Cleared}" +
                (saved.Completed ? "" : $"\nVite all'ingresso  {saved.EntryLives}");
            Text(new Rect(182, 272, 364, 148), details, 18);
            if (Button(Row.Resume, new Rect(182, 471, 366, 53), saved == null && slot.HasBackup ?
                "Recupera copia precedente" : "Riprendi", CanResume)) Activate(Row.Resume);

            Text(new Rect(662, 160, 430, 45), "NUOVA PARTITA", 17, true);
            if (moods.Length > 0)
            {
                Selector(Row.Tier, 213, "Difficoltà", Tiers[tier]);
                Selector(Row.Mood, 265, "Atmosfera", Mood(moods[mood]));
                if (!continuous) Selector(Row.Length, 317, "Tappe", length.ToString());
                else Text(new Rect(662, 317, 432, 42), "Progressione continua", 18);
                Selector(Row.Seed, 369, "Seed", seed);
                Text(new Rect(662, 416, 436, 51), run.Campaign.CarryLives(tier) ?
                    "Mantieni le vite rimaste, inclusi i bonus." :
                    $"Ogni tappa inizia con {run.StartingLives} vite.", 17, true);
                if (Button(Row.Start, new Rect(662, 471, 434, 53), continuous ? "Nuova serie" : "Nuova campagna"))
                    Activate(Row.Start);
            }
            if (Button(Row.Single, new Rect(148, 571, 436, 44), "Start Run   /   Partita singola")) Activate(Row.Single);
            if (Button(Row.Quit, new Rect(934, 571, 198, 44), "Esci")) Activate(Row.Quit);
            Text(new Rect(148, 624, 980, 78), error ?? (pad ?
                "Stick per scegliere e modificare   /   Sud per confermare o generare un seed   /   Est per annullare" :
                "Frecce per scegliere e modificare   /   Invio per confermare o generare un seed   /   Esc per annullare"), 16);
        }
    }
}

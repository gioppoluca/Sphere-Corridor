using SphereCorridor.Movement;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SphereCorridor.Editor
{
    /// <summary>Play Mode harness for the input API, kept out of the player build.</summary>
    [CustomEditor(typeof(PlayerInputReader))]
    public sealed class PlayerInputReaderEditor : UnityEditor.Editor
    {
        public override bool RequiresConstantRepaint() => Application.isPlaying;

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var reader = (PlayerInputReader)target;
            if (!Application.isPlaying || !reader.isActiveAndEnabled || reader.Bindings == null)
            {
                EditorGUILayout.HelpBox("Enter Play Mode to inspect and remap Player controls.", MessageType.Info);
                return;
            }

            EditorGUILayout.HelpBox(reader.Prompts.Text, MessageType.None);
            if (reader.IsRebinding)
            {
                EditorGUILayout.HelpBox("Focus Game view and press a control. Esc cancels. Timeout 10 s.", MessageType.Info);
                if (GUILayout.Button("Cancel"))
                {
                    reader.CancelRebind();
                }

                return;
            }

            foreach (InputAction action in reader.Bindings.Map.actions)
            {
                EditorGUILayout.LabelField(action.name, EditorStyles.boldLabel);
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    InputBinding binding = action.bindings[i];
                    if (binding.isComposite)
                    {
                        continue;
                    }

                    string label = $"{binding.groups} {binding.name}   {action.GetBindingDisplayString(i)}";
                    if (GUILayout.Button(label))
                    {
                        reader.BeginRebind(action, i);
                        GUIUtility.ExitGUI();
                    }
                }
            }

            if (GUILayout.Button("Restore all Player defaults") &&
                EditorUtility.DisplayDialog("Reset controls", "Clear local Player remaps?", "Reset", "Cancel"))
            {
                reader.Bindings.RestoreDefaults();
            }
        }
    }
}

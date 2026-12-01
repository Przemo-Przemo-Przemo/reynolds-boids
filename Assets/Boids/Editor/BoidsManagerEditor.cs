using UnityEditor;
using UnityEngine;

// Inspektor BoidsManagera z sekcją "Presety": wczytaj / zapisz / nowy preset / szybki wybór.
[CustomEditor(typeof(BoidsManager))]
public class BoidsManagerEditor : Editor
{
    private const string LastPresetKey = "BoidsManagerEditor.LastPreset";
    private BoidsPreset selected;

    private void OnEnable()
    {
        string path = EditorPrefs.GetString(LastPresetKey, "");
        if (!string.IsNullOrEmpty(path)) selected = AssetDatabase.LoadAssetAtPath<BoidsPreset>(path);
    }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        var manager = (BoidsManager)target;

        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("Presety", EditorStyles.boldLabel);

        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUI.BeginChangeCheck();
            selected = (BoidsPreset)EditorGUILayout.ObjectField("Preset", selected, typeof(BoidsPreset), false);
            if (EditorGUI.EndChangeCheck()) Remember(selected);

            using (new EditorGUI.DisabledScope(selected == null))
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Wczytaj preset"))
                {
                    BoidsPresetUtility.Apply(selected, manager);
                }

                if (GUILayout.Button("Zapisz do presetu") &&
                    EditorUtility.DisplayDialog("Nadpisać preset?",
                        $"Zapisać obecne współczynniki do \"{selected.name}\"? Poprzednie wartości presetu zostaną nadpisane.",
                        "Zapisz", "Anuluj"))
                {
                    BoidsPresetUtility.Store(manager, selected);
                }
            }

            if (GUILayout.Button("Nowy preset z obecnych wartości…"))
            {
                var created = BoidsPresetUtility.CreatePresetFrom(manager);
                if (created != null)
                {
                    selected = created;
                    Remember(created);
                }
            }

            // Szybkie wczytanie dowolnego presetu z projektu
            BoidsPreset[] all = BoidsPresetUtility.FindAllPresets();
            if (all.Length > 0)
            {
                EditorGUILayout.Space(4);
                EditorGUILayout.LabelField("Szybkie wczytanie:", EditorStyles.miniBoldLabel);
                foreach (var preset in all)
                {
                    if (preset == null) continue;
                    string label = string.IsNullOrEmpty(preset.description) ? preset.name : $"{preset.name}  –  {preset.description}";
                    if (GUILayout.Button(label, EditorStyles.miniButton))
                    {
                        selected = preset;
                        Remember(preset);
                        BoidsPresetUtility.Apply(preset, manager);
                    }
                }
            }

            if (Application.isPlaying)
            {
                EditorGUILayout.HelpBox("W trakcie gry visualRange/protectedRange zadziałają po restarcie, a boidCount/boundsSize przy następnym spawnie.", MessageType.Info);
            }
        }
    }

    private static void Remember(BoidsPreset preset)
    {
        EditorPrefs.SetString(LastPresetKey, preset != null ? AssetDatabase.GetAssetPath(preset) : "");
    }
}

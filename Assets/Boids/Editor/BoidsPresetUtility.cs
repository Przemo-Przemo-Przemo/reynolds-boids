using System.IO;
using UnityEditor;
using UnityEngine;

// Kopiowanie współczynników między BoidsManagerem a presetem (pola dopasowane po nazwie, z Undo).
public static class BoidsPresetUtility
{
    public const string PresetFolder = "Assets/Boids/Presets";

    // Preset -> BoidsManager
    public static void Apply(BoidsPreset preset, BoidsManager manager)
    {
        CopyMatching(preset, manager, "Wczytaj preset " + preset.name);
    }

    // BoidsManager -> preset
    public static void Store(BoidsManager manager, BoidsPreset preset)
    {
        CopyMatching(manager, preset, "Zapisz do presetu " + preset.name);
        AssetDatabase.SaveAssetIfDirty(preset);
    }

    // Nowy asset presetu z obecnych wartości managera (okno "Zapisz jako")
    public static BoidsPreset CreatePresetFrom(BoidsManager manager)
    {
        if (!AssetDatabase.IsValidFolder(PresetFolder)) Directory.CreateDirectory(PresetFolder);

        string path = EditorUtility.SaveFilePanelInProject(
            "Nowy preset boidów", "NowyPreset", "asset", "Zapisz obecne współczynniki jako preset", PresetFolder);
        if (string.IsNullOrEmpty(path)) return null;

        return CreatePresetAt(manager, path);
    }

    public static BoidsPreset CreatePresetAt(BoidsManager manager, string path)
    {
        var preset = ScriptableObject.CreateInstance<BoidsPreset>();
        AssetDatabase.CreateAsset(preset, path);
        Store(manager, preset);
        EditorGUIUtility.PingObject(preset);
        return preset;
    }

    public static BoidsPreset[] FindAllPresets()
    {
        string[] guids = AssetDatabase.FindAssets("t:BoidsPreset");
        var presets = new BoidsPreset[guids.Length];
        for (int i = 0; i < guids.Length; i++)
        {
            presets[i] = AssetDatabase.LoadAssetAtPath<BoidsPreset>(AssetDatabase.GUIDToAssetPath(guids[i]));
        }
        return presets;
    }

    // Kopiuje każde pole z "from", które istnieje (o tej samej nazwie i typie) w "to"
    private static void CopyMatching(Object from, Object to, string undoName)
    {
        var src = new SerializedObject(from);
        var dst = new SerializedObject(to);

        SerializedProperty it = src.GetIterator();
        bool enterChildren = true;
        while (it.NextVisible(enterChildren))
        {
            enterChildren = false;
            if (it.name == "m_Script" || it.name == "description") continue;

            SerializedProperty target = dst.FindProperty(it.name);
            if (target != null && target.propertyType == it.propertyType)
            {
                dst.CopyFromSerializedProperty(it);
            }
        }

        // Każda operacja jako osobny krok Undo (Ctrl+Z cofa tylko ją)
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(undoName);
        dst.ApplyModifiedProperties();
        EditorUtility.SetDirty(to);
        Undo.IncrementCurrentGroup();
    }
}

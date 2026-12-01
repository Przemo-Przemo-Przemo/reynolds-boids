using UnityEditor;
using UnityEngine;

// Inspektor presetu z przyciskiem do zastosowania go w BoidsManagerze ze sceny.
[CustomEditor(typeof(BoidsPreset))]
public class BoidsPresetEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EditorGUILayout.Space(10);
        var manager = Object.FindAnyObjectByType<BoidsManager>();

        using (new EditorGUI.DisabledScope(manager == null))
        {
            if (GUILayout.Button(manager != null ? "Zastosuj do BoidsManagera w scenie" : "Brak BoidsManagera w scenie"))
            {
                BoidsPresetUtility.Apply((BoidsPreset)target, manager);
                Selection.activeObject = manager;
            }
        }
    }
}

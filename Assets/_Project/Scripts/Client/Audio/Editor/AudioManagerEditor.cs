using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(AudioManager))]
public sealed class AudioManagerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EditorGUILayout.Space();
        using (new EditorGUI.DisabledScope(!Application.isPlaying))
        {
            if (GUILayout.Button("Test: play Explosion (2D)")) AudioManager.Play2D(Sfx.Explosion);
        }
        if (!Application.isPlaying) EditorGUILayout.HelpBox("Test button works in Play mode.", MessageType.None);
    }
}
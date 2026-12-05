using UnityEditor;
using UnityEngine;
 
[CustomEditor(typeof(WeaponBase), true)]
public sealed class WeaponBaseEditor : Editor
{
    public override bool RequiresConstantRepaint() => Application.isPlaying;
 
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
 
        var weapon = (WeaponBase)target;
 
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Maintenance & faults (testing)", EditorStyles.boldLabel);
 
        if (!Application.isPlaying || !weapon.IsSpawned)
        {
            EditorGUILayout.HelpBox("Works in Play mode on a weapon of the built train.", MessageType.Info);
            return;
        }
 
        WeaponModifiers m = weapon.Modifiers;
        EditorGUILayout.LabelField("Aim speed", $"{m.AimSpeed * 100f:0}%");
        EditorGUILayout.LabelField("Fire rate", $"{m.FireRate * 100f:0}%");
        EditorGUILayout.LabelField("Reload speed", $"{m.ReloadSpeed * 100f:0}%  ({weapon.ReloadDuration:0.0} s)");
        EditorGUILayout.LabelField("Extra spread", $"+{m.ExtraSpread:0.0}°");
 
        WeaponFault faults = weapon.Faults;
        WeaponFault edited = (WeaponFault)EditorGUILayout.EnumFlagsField("Faults", faults);
        if (edited != faults) weapon.DebugSetFaults(edited);
    }
}
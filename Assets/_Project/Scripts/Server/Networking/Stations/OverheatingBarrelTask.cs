using UnityEngine;
 
public sealed class OverheatingBarrelTask : WeaponMaintenanceTask
{
    [Header("Overheating Barrel")]
    [Tooltip("Fire rate lost at full strength. GDD: 50%.")]
    [SerializeField, Range(0f, 1f)] private float _maxSlowdown = 0.5f;
 
    private void Reset() => SetDefaults("Overheating Barrel", MinigameType.TimingHold, 3);
 
    protected override string ActionVerb => "Cool";
 
    public override void ModifyWeapon(ref WeaponModifiers modifiers) =>
        modifiers.FireRate *= 1f - _maxSlowdown * Severity;
}
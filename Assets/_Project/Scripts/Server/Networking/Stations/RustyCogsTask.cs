using UnityEngine;
 
public sealed class RustyCogsTask : WeaponMaintenanceTask
{
    [Header("Rusty Cogs")]
    [Tooltip("Aim speed lost at full strength. GDD: 50%.")]
    [SerializeField, Range(0f, 1f)] private float _maxSlowdown = 0.5f;
 
    private void Reset() => SetDefaults("Rusty Cogs", MinigameType.Rhythm, 3);
 
    protected override string ActionVerb => "Oil";

    protected override Sfx DueRepeatSound => Sfx.TurretSqueak;
 
    public override void ModifyWeapon(ref WeaponModifiers modifiers) =>
        modifiers.AimSpeed *= 1f - _maxSlowdown * Severity;
}
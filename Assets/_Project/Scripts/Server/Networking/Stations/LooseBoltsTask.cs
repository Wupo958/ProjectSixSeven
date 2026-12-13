using UnityEngine;
 
public sealed class LooseBoltsTask : WeaponMaintenanceTask
{
    [Header("Loose Bolts")]
    [Tooltip("Reload speed lost at full strength. GDD: 50% (reloading takes twice as long).")]
    [SerializeField, Range(0f, 0.9f)] private float _maxSlowdown = 0.5f;
 
    private void Reset() => SetDefaults("Loose Bolts", MinigameType.Pendulum, 5);
 
    protected override string ActionVerb => "Tighten";

    protected override Sfx DueRepeatSound => Sfx.BoltsClatter;
 
    public override void ModifyWeapon(ref WeaponModifiers modifiers) =>
        modifiers.ReloadSpeed *= 1f - _maxSlowdown * Severity;
}
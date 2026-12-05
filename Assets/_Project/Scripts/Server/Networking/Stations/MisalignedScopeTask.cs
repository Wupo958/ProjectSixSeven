using UnityEngine;
 
public sealed class MisalignedScopeTask : WeaponMaintenanceTask
{
    [Header("Misaligned Scope")]
    [Tooltip("Extra spread (degrees) at full strength. GDD: \"X°\", still to be balanced.")]
    [SerializeField, Min(0f)] private float _maxExtraSpread = 5f;
 
    private void Reset() => SetDefaults("Misaligned Scope", MinigameType.Align, 3);
 
    protected override string ActionVerb => "Align";
 
    public override void ModifyWeapon(ref WeaponModifiers modifiers) =>
        modifiers.ExtraSpread += _maxExtraSpread * Severity;
}
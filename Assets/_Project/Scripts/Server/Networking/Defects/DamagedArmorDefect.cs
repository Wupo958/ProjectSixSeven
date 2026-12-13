using UnityEngine;
 
public sealed class DamagedArmorDefect : Defect
{
    [Header("Damaged armor")]
    [Tooltip("Damage the wagon takes while this is active, as a multiple (1.5 = +50 %).")]
    [SerializeField, Min(1f)] private float _damageMultiplier = 1.5f;
 
    private void Reset() => SetDefaults("Damaged Armor", MinigameType.Mash, 10);
 
    public override int ModifyIncomingDamage(int damage) => Mathf.RoundToInt(damage * _damageMultiplier);
}
 
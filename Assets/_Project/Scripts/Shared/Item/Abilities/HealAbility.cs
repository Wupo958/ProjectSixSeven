using UnityEngine;
 
[CreateAssetMenu(menuName = "PCCMT/Abilities/Heal", fileName = "Ability_Heal")]
public sealed class HealAbility : ItemAbility
{
    [Tooltip("HP restored. 0 = no healing.")]
    [SerializeField, Min(0)] private int _amount = 25;
 
    [Tooltip("Removes every status effect from the target.")]
    [SerializeField] private bool _clearStatusEffects = true;
 
    public override bool CanUseOn(GameObject user, GameObject target)
    {
        PlayerHealth health = target != null ? target.GetComponent<PlayerHealth>() : null;
        if (health == null || health.IsDead) return false;
 
        StatusEffectReceiver effects = target.GetComponent<StatusEffectReceiver>();
 
        bool canHeal = _amount > 0 && health.Health < health.MaxHealth;
        bool canClear = _clearStatusEffects && effects != null && effects.Count > 0;
        return canHeal || canClear;
    }
 
    public override void Execute(GameObject user, GameObject target)
    {
        if (_amount > 0) target.GetComponent<PlayerHealth>().Heal(_amount);
 
        StatusEffectReceiver effects = target.GetComponent<StatusEffectReceiver>();
        if (_clearStatusEffects && effects != null) effects.ClearAll();
    }
}
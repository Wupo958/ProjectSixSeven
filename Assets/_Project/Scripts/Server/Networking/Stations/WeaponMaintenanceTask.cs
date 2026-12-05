using UnityEngine;
 
public abstract class WeaponMaintenanceTask : MaintenanceTask
{
    [Header("Weapon")]
    [Tooltip("Empty = the weapon on the same wagon half.")]
    [SerializeField] private WeaponBase _weapon;
 
    protected WeaponBase Weapon => _weapon;
 
    protected override void Awake()
    {
        base.Awake();
 
        if (_weapon == null)
        {
            Wagonhalf half = GetComponentInParent<Wagonhalf>();
            _weapon = half != null ? half.GetComponentInChildren<WeaponBase>(true) : GetComponentInParent<WeaponBase>();
        }
 
        if (_weapon != null) _weapon.AddModifierSource(this);
        else Debug.LogWarning($"{name}: no weapon found on this wagon half, so this task has no effect.", this);
    }
 
    protected virtual void OnDestroy()
    {
        if (_weapon != null) _weapon.RemoveModifierSource(this);
    }
 
    public abstract void ModifyWeapon(ref WeaponModifiers modifiers);
}
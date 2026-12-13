using UnityEngine;
 
public sealed class WeaponFaultDefect : Defect, IWeaponFaultSource
{
    [Header("Weapon fault")]
    [Tooltip("What stops working on this half's weapons while the defect is active.")]
    [SerializeField] private WeaponFault _fault = WeaponFault.PitchLocked;
 
    public WeaponFault ActiveFaults => IsBroken ? _fault : WeaponFault.None;
 
    private void Reset() => SetDefaults("Jammed Elevation", MinigameType.Mash, 10);
 
    protected override void OnActivated() => Refresh();
    protected override void OnRepaired() => Refresh();
 
    private void Refresh()
    {
        if (IsServer) WeaponFaults.RefreshHalf(this);
    }
}
 
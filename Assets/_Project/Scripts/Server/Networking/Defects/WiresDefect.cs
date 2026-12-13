using UnityEngine;
using UnityEngine.Events;
 
public sealed class WiresDefect : Defect, IWeaponFaultSource
{
    [Header("Broken function (active effect)")]
    [Tooltip("What stops working on this half's weapons while the wires are ripped. None on halves without a weapon.")]
    [SerializeField] private WeaponFault _fault = WeaponFault.TriggerJammed;
 
    [Tooltip("Every machine, when the wires rip. For functions other than weapons.")]
    [SerializeField] private UnityEvent _onFunctionLost;
 
    [Tooltip("Every machine, when the wires are reconnected.")]
    [SerializeField] private UnityEvent _onFunctionRestored;
 
    public WeaponFault ActiveFaults => IsBroken ? _fault : WeaponFault.None;
 
    private void Reset() => SetDefaults("Ripped Wires", MinigameType.Wires, 3);
 
    protected override string ActionVerb => "Reconnect";
 
    protected override void OnActivated()
    {
        _onFunctionLost?.Invoke();
        if (IsServer) WeaponFaults.RefreshHalf(this);
    }
 
    protected override void OnRepaired()
    {
        _onFunctionRestored?.Invoke();
        if (IsServer) WeaponFaults.RefreshHalf(this);
    }
}
 
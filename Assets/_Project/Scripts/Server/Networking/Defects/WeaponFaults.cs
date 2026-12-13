using UnityEngine;
 
public interface IWeaponFaultSource
{
    WeaponFault ActiveFaults { get; }
}
 
public static class WeaponFaults
{
    public static void RefreshHalf(Component member)
    {
        Wagonhalf half = member.GetComponentInParent<Wagonhalf>();
        Transform root = half != null ? half.transform : member.transform.parent;
        if (root == null) return;
 
        WeaponFault faults = WeaponFault.None;
        foreach (IWeaponFaultSource source in root.GetComponentsInChildren<IWeaponFaultSource>(true))
            faults |= source.ActiveFaults;
 
        foreach (WeaponBase weapon in root.GetComponentsInChildren<WeaponBase>(true))
            weapon.SetFaultsServer(faults);
    }
}
 
using System;
using Unity.Netcode;
using UnityEngine;
 
public struct WeaponState : INetworkSerializable, IEquatable<WeaponState>
{
    public ulong Occupant;
    public float Pitch;
    public float Yaw;
    public int Loaded;
    public int AmmoItemId;  
    public int Faults;      
 
    public static WeaponState Empty => new WeaponState
    {
        Occupant = WeaponBase.NoOccupant,
        AmmoItemId = ItemRegistry.Empty,
    };
 
    public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
    {
        s.SerializeValue(ref Occupant);
        s.SerializeValue(ref Pitch);
        s.SerializeValue(ref Yaw);
        s.SerializeValue(ref Loaded);
        s.SerializeValue(ref AmmoItemId);
        s.SerializeValue(ref Faults);
    }
 
    public bool Equals(WeaponState o) =>
        Occupant == o.Occupant && Pitch == o.Pitch && Yaw == o.Yaw &&
        Loaded == o.Loaded && AmmoItemId == o.AmmoItemId && Faults == o.Faults;
}
 
[RequireComponent(typeof(NetworkObject))]
public sealed class TrainWeapons : NetworkBehaviour
{
    public static TrainWeapons Instance { get; private set; }
 
    [Tooltip("Seconds until an ammo's Impact Effect is removed again.")]
    [SerializeField] private float _impactEffectLifetime = 5f;
 
    private readonly NetworkList<WeaponState> _states = new NetworkList<WeaponState>();
    private WeaponBase[] _weapons = new WeaponBase[0];
 
    public bool HasState(int i) => i >= 0 && i < _states.Count;
    public WeaponState Get(int i) => _states[i];
 
    public override void OnNetworkSpawn()
    {
        Instance = this;
        if (IsServer) NetworkManager.OnClientDisconnectCallback += OnClientLeft;
        Rebind();
    }
 
    public override void OnNetworkDespawn()
    {
        if (IsServer && NetworkManager != null) NetworkManager.OnClientDisconnectCallback -= OnClientLeft;
        if (Instance == this) Instance = null;
    }
 
    public void Rebind()
    {
        _weapons = GetComponentsInChildren<WeaponBase>(true);
        for (int i = 0; i < _weapons.Length; i++) _weapons[i].Bind(this, i);
 
        if (IsSpawned && IsServer)
        {
            _states.Clear();
            for (int i = 0; i < _weapons.Length; i++) _states.Add(WeaponState.Empty);
        }
    }
 
    // ----- server RPCs (called through WeaponBase) ---------------------------
 
    [ServerRpc(RequireOwnership = false)]
    public void MountServerRpc(int i, ServerRpcParams p = default)
    {
        if (!HasState(i)) return;
        WeaponState s = _states[i];
        if (s.Occupant != WeaponBase.NoOccupant) return;
        s.Occupant = p.Receive.SenderClientId;
        _states[i] = s;
    }
 
    [ServerRpc(RequireOwnership = false)]
    public void DismountServerRpc(int i, ServerRpcParams p = default)
    {
        if (!HasState(i)) return;
        WeaponState s = _states[i];
        if (s.Occupant != p.Receive.SenderClientId) return;
        s.Occupant = WeaponBase.NoOccupant;
        _states[i] = s;
    }
 
    [ServerRpc(RequireOwnership = false)]
    public void SetAimServerRpc(int i, Vector2 aim, ServerRpcParams p = default)
    {
        if (!HasState(i)) return;
        WeaponState s = _states[i];
        if (s.Occupant != p.Receive.SenderClientId) return;
        s.Pitch = aim.x;
        s.Yaw = aim.y;
        _states[i] = s;
    }
 
    [ServerRpc(RequireOwnership = false)]
    public void LoadAmmoServerRpc(int i, int ammoItemId)
    {
        if (!HasState(i) || _weapons[i] == null) return;
 
        ItemDefinition ammo = AmmoOf(ammoItemId);
        if (ammo == null || !_weapons[i].CanLoad(ammo)) return;
 
        WeaponState s = _states[i];
        int rounds = s.AmmoItemId == ammoItemId ? s.Loaded : 0;
        s.Loaded = Mathf.Min(_weapons[i].Capacity, rounds + _weapons[i].RoundsPerLoad);
        s.AmmoItemId = ammoItemId;
        _states[i] = s;
        ReloadClientRpc(i);
    }
 
    [ServerRpc(RequireOwnership = false)]
    public void FireServerRpc(int i, ServerRpcParams p = default)
    {
        if (!HasState(i) || _weapons[i] == null) return;
        WeaponState s = _states[i];
        if (s.Occupant != p.Receive.SenderClientId || s.Loaded <= 0) return;
        if ((s.Faults & (int)WeaponFault.TriggerJammed) != 0) return;
 
        s.Loaded -= 1;
        _states[i] = s;
        _weapons[i].FireShot(AmmoOf(s.AmmoItemId), s.Occupant);
        ShotClientRpc(i);
    }

    [ClientRpc]
    private void ShotClientRpc(int i)
    {
        if (i >= 0 && i < _weapons.Length && _weapons[i] != null)
            AudioManager.PlayWeapon(_weapons[i].Definition, false, _weapons[i].SoundPosition);
    }

    [ClientRpc]
    private void ReloadClientRpc(int i)
    {
        if (i >= 0 && i < _weapons.Length && _weapons[i] != null)
            AudioManager.PlayWeapon(_weapons[i].Definition, true, _weapons[i].SoundPosition);
    }
 
    // ----- impacts ---------------------------------------------------------------
 
    public void PlayImpact(ItemDefinition ammo, Vector3 position, float scale)
    {
        if (!IsServer || ammo == null || ammo.ImpactEffect == null || ItemRegistry.Active == null) return;
        ImpactClientRpc(ItemRegistry.Active.IdOf(ammo), position, scale);
    }

    [ClientRpc]
    private void ImpactClientRpc(int ammoItemId, Vector3 position, float scale)
    {
        ItemDefinition ammo = AmmoOf(ammoItemId);
        if (ammo == null || ammo.ImpactEffect == null) return;

        GameObject effect = Instantiate(ammo.ImpactEffect, position, Quaternion.identity);
        effect.transform.localScale = Vector3.one * scale;
        Destroy(effect, _impactEffectLifetime);
    }
 
    private static ItemDefinition AmmoOf(int itemId) =>
        ItemRegistry.Active != null ? ItemRegistry.Active.Get(itemId) : null;
 
    private void OnClientLeft(ulong clientId)
    {
        for (int i = 0; i < _states.Count; i++)
        {
            if (_states[i].Occupant != clientId) continue;
            WeaponState s = _states[i];
            s.Occupant = WeaponBase.NoOccupant;
            _states[i] = s;
        }
    }
 
    // ----- faults (set by WeaponFaultDefect) -------------------------------------------
 
    public void SetFaults(int i, int faults)
    {
        if (!IsServer || !HasState(i)) return;
        WeaponState s = _states[i];
        if (s.Faults == faults) return;
        s.Faults = faults;
        _states[i] = s;
    }
 
    [ServerRpc(RequireOwnership = false)]
    public void DebugSetFaultsServerRpc(int i, int faults) => SetFaults(i, faults);
}
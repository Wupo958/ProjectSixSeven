using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
 
public sealed class PlayerItemAbilities : NetworkBehaviour
{
    private const int Primary = 0;
    private const int Secondary = 1;
 
    [Tooltip("Thickness of the aim ray for Looked At abilities.")]
    [SerializeField] private float _aimRadius = 0.15f;
 
    [Tooltip("Extra metres the server allows on top of an ability's Range, because positions arrive a little late.")]
    [SerializeField] private float _rangeTolerance = 1.5f;
 
    private PlayerInventory _inventory;
    private PlayerInteractor _interactor;
    private FirstPersonController _controller;
    private PlayerHealth _health;
 
    private readonly Dictionary<ItemAbility, float> _ownerReadyAt = new Dictionary<ItemAbility, float>();
    private readonly Dictionary<ItemAbility, float> _serverReadyAt = new Dictionary<ItemAbility, float>();
 
    private readonly RaycastHit[] _hits = new RaycastHit[16];
 
    private int _holdSlot = -1;
    private ItemAbility _holdAbility;
    private GameObject _holdTarget;
    private float _heldFor;
    private readonly bool[] _needsRelease = new bool[2];
 
    public string Hint { get; private set; } = string.Empty;
 
    public bool IsHolding => _holdSlot >= 0;
 
    private void Awake()
    {
        _inventory = GetComponentInChildren<PlayerInventory>();
        _interactor = GetComponentInChildren<PlayerInteractor>();
        _controller = GetComponent<FirstPersonController>();
        _health = GetComponent<PlayerHealth>();
    }
 
    // ----- owner -------------------------------------------------------------
 
    private void Update()
    {
        if (!IsOwner) return;
 
        Hint = string.Empty;
 
        ItemDefinition item = _inventory != null ? _inventory.Held : null;
        if (item == null || !CanAct())
        {
            CancelHold();
            return;
        }
 
        Mouse mouse = Mouse.current;
        string primary = Handle(item.PrimaryAbility, Primary, "LMB", mouse != null && mouse.leftButton.isPressed);
        string secondary = Handle(item.SecondaryAbility, Secondary, "RMB", mouse != null && mouse.rightButton.isPressed);
 
        if (_holdSlot == Primary) Hint = primary;
        else if (_holdSlot == Secondary) Hint = secondary;
        else Hint = string.IsNullOrEmpty(primary) ? secondary
                  : string.IsNullOrEmpty(secondary) ? primary
                  : primary + "   " + secondary;
    }
 
    private bool CanAct()
    {
        if (_interactor != null && _interactor.Busy) return false;  
        if (_controller != null && (_controller.ControlSuspended || _controller.InputBlocked)) return false;  
        return true;
    }
 
    private string Handle(ItemAbility ability, int slot, string button, bool down)
    {
        if (!down)
        {
            _needsRelease[slot] = false;
            if (_holdSlot == slot) CancelHold();
        }
 
        if (ability == null) return string.Empty;
 
        GameObject target = FindTarget(ability);
        if (target == null || !ability.CanUseOn(gameObject, target))
        {
            if (_holdSlot == slot) CancelHold();
            return string.Empty;
        }
 
        string label = ability.HoldTime > 0f
            ? $"Hold [{button}] {ability.DisplayName}"
            : $"[{button}] {ability.DisplayName}";
 
        float wait = CooldownLeft(_ownerReadyAt, ability);
        if (wait > 0f) return $"{label} ({wait:0.0}s)";
 
        if (!down || _needsRelease[slot]) return label;
        if (_holdSlot >= 0 && _holdSlot != slot) return label;   
 
        if (_holdSlot != slot || _holdAbility != ability || _holdTarget != target)
        {
            _holdSlot = slot;
            _holdAbility = ability;
            _holdTarget = target;
            _heldFor = 0f;
        }
 
        _heldFor += Time.deltaTime;
        if (_heldFor < ability.HoldTime)
            return $"{ability.DisplayName}  {Mathf.FloorToInt(_heldFor / ability.HoldTime * 100f)}%";
 
        CancelHold();
        _needsRelease[slot] = true;
        _ownerReadyAt[ability] = Time.time + ability.Cooldown;
        UseServerRpc(slot, target.GetComponent<NetworkObject>());
        return label;
    }
 
    private void CancelHold()
    {
        _holdSlot = -1;
        _holdAbility = null;
        _holdTarget = null;
        _heldFor = 0f;
    }
 
    private GameObject FindTarget(ItemAbility ability)
    {
        if (ability.Target == ItemAbility.Targeting.Self) return gameObject;
 
        Transform eye = _interactor != null ? _interactor.RayOrigin : null;
        if (eye == null) return null;
 
        int count = Physics.SphereCastNonAlloc(eye.position, _aimRadius, eye.forward, _hits, ability.Range, ~0, QueryTriggerInteraction.Ignore);
 
        GameObject nearest = null;
        float nearestDistance = float.MaxValue;
 
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = _hits[i];
            if (hit.collider.transform.IsChildOf(transform)) continue;  
            if (hit.distance >= nearestDistance) continue;
 
            nearestDistance = hit.distance;
            NetworkObject networkObject = hit.collider.GetComponentInParent<NetworkObject>();
            nearest = networkObject != null ? networkObject.gameObject : null;
        }
 
        return nearest;
    }
 
    private static float CooldownLeft(Dictionary<ItemAbility, float> readyAt, ItemAbility ability)
    {
        return readyAt.TryGetValue(ability, out float at) ? Mathf.Max(0f, at - Time.time) : 0f;
    }
 
    // ----- server ------------------------------------------------------------
 
    [ServerRpc]
    private void UseServerRpc(int slot, NetworkObjectReference targetReference)
    {
        if (_health != null && _health.IsDead) return;
 
        ItemDefinition item = _inventory != null ? _inventory.Held : null;
        ItemAbility ability = AbilityOf(item, slot);
        if (ability == null || !targetReference.TryGet(out NetworkObject targetObject)) return;
 
        GameObject target = targetObject.gameObject;
        if (!IsAllowedTarget(ability, target) || !ability.CanUseOn(gameObject, target)) return;
 
        if (CooldownLeft(_serverReadyAt, ability) > 0.1f) return;
        _serverReadyAt[ability] = Time.time + ability.Cooldown;
 
        ability.Execute(gameObject, target);
 
        int itemId = ItemRegistry.Active != null ? ItemRegistry.Active.IdOf(item) : ItemRegistry.Empty;
        UsedClientRpc(itemId, slot, targetReference);
    }
 
    private bool IsAllowedTarget(ItemAbility ability, GameObject target)
    {
        if (ability.Target == ItemAbility.Targeting.Self) return target == gameObject;
        if (target == gameObject) return false;
 
        float max = ability.Range + _rangeTolerance;
        return (target.transform.position - transform.position).sqrMagnitude <= max * max;
    }
 
    // ----- every machine -----------------------------------------------------
 
    [ClientRpc]
    private void UsedClientRpc(int itemId, int slot, NetworkObjectReference targetReference)
    {
        ItemDefinition item = ItemRegistry.Active != null ? ItemRegistry.Active.Get(itemId) : null;
        ItemAbility ability = AbilityOf(item, slot);
        if (ability == null) return;
 
        GameObject target = targetReference.TryGet(out NetworkObject targetObject) ? targetObject.gameObject : null;
        ability.PlayFeedback(gameObject, target);
 
        if (IsOwner && _inventory != null && _inventory.Held == item) _inventory.NotifyUsed();
    }
 
    private static ItemAbility AbilityOf(ItemDefinition item, int slot)
    {
        if (item == null) return null;
        return slot == Primary ? item.PrimaryAbility : item.SecondaryAbility;
    }
}
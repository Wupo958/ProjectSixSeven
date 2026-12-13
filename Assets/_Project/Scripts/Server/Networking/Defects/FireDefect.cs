using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;
 
public sealed class FireDefect : Defect
{
    private const int ExplosionEvent = 1;
 
    [Header("Fire - damage over time")]
    [SerializeField, Min(0.1f)] private float _tickInterval = 2f;
 
    [Tooltip("Damage to its wagon per tick.")]
    [SerializeField, Min(0)] private int _wagonDamagePerTick = 5;
 
    [Tooltip("Players within this many metres take damage every tick. 0 = off.")]
    [SerializeField, Min(0f)] private float _playerDamageRadius = 1.5f;
 
    [SerializeField, Min(0)] private int _playerDamagePerTick = 5;
 
    [Header("Fire - spreading")]
    [Tooltip("Spreads on its own to the nearest intact damage point every Spread After seconds. Off: the fire only does damage over time.")]
    [SerializeField] private bool _spreads = true;

    [Tooltip("Seconds until the fire spreads, then again every this many seconds.")]
    [SerializeField, Min(0.1f)] private float _spreadAfter = 20f;
 
    [Tooltip("Only damage points within this many metres can catch it.")]
    [SerializeField, Min(0f)] private float _spreadRange = 4f;
 
    [Header("Fire - stored ammo")]
    [Tooltip("Seconds burning until explosive things in this half's Storage Area blow up. Again every this many seconds while burning.")]
    [SerializeField, Min(0.1f)] private float _explodeAfter = 10f;
 
    [Tooltip("Wagon damage per storage slot with explosives (GDD: 10 per storage slot used for ammunition).")]
    [FormerlySerializedAs("_damagePerStoredItem")]
    [SerializeField, Min(0)] private int _damagePerSlot = 10;
 
    [SerializeField, Min(0f)] private float _explosionRadius = 4f;
    [SerializeField, Min(0)] private int _explosionPlayerDamage = 40;
 
    [Tooltip("Optional, e.g. FX_Explosion. Shown on every machine at the Storage Area.")]
    [SerializeField] private GameObject _explosionEffect;
 
    [Header("Hooks (fire alarm)")]
    [Tooltip("Every machine, when the fire starts.")]
    [SerializeField] private UnityEvent _onIgnited;
 
    [Tooltip("Every machine, when it's put out.")]
    [SerializeField] private UnityEvent _onExtinguished;
 
    private StorageArea _storage;
    private readonly List<WorldItem> _explosiveItems = new List<WorldItem>();
    private readonly List<ItemSourceBox> _explosiveBoxes = new List<ItemSourceBox>();
 
    private float _nextTick;
    private float _nextSpread;
    private float _nextExplosionCheck;
    protected override Sfx ActiveLoopSound => Sfx.FireAlarm;
 
    private void Reset() => SetDefaults("Fire", MinigameType.Mash, 15);
 
    private void Awake()
    {
        Wagonhalf half = GetComponentInParent<Wagonhalf>();
        _storage = half != null ? half.GetComponentInChildren<StorageArea>(true) : null;
    }
 
    protected override string ActionVerb => "Extinguish";
 
    // ----- active effect -------------------------------------------------------
 
    protected override void OnActivated()
    {
        _onIgnited?.Invoke();
 
        float now = Time.time;
        _nextTick = now + _tickInterval;
        _nextSpread = now + _spreadAfter;
        _nextExplosionCheck = now + _explodeAfter;
    }
 
    protected override void OnRepaired() => _onExtinguished?.Invoke();
 
    protected override void WhileActive(float deltaTime)
    {
        if (!IsServer || Train == null) return;
 
        float now = Time.time;
 
        if (now >= _nextTick)
        {
            _nextTick = now + _tickInterval;
            Train.DamageWagonAt(WagonIndex, _wagonDamagePerTick, transform.position);
            DamagePlayersNear(transform.position, _playerDamageRadius, _playerDamagePerTick);
        }
 
        if (_spreads && now >= _nextSpread)
        {
            _nextSpread = now + _spreadAfter;
            Train.BreakNearestPoint(transform.position, _spreadRange);
        }
 
        if (_storage != null && now >= _nextExplosionCheck)
        {
            _nextExplosionCheck = now + _explodeAfter;
            ExplodeStoredItems();
        }
    }
 
    // ----- stored ammo -------------------------------------------------------------
 
    private void ExplodeStoredItems()
    {
        int slots = _storage.CollectExplosives(_explosiveItems, _explosiveBoxes);
        if (slots == 0) return;
 
        int damage = _damagePerSlot * slots;
 
        foreach (WorldItem item in _explosiveItems)
            if (item.IsSpawned) item.NetworkObject.Despawn();
        foreach (ItemSourceBox box in _explosiveBoxes)
            box.DestroyServer();
 
        _explosiveItems.Clear();
        _explosiveBoxes.Clear();
 
        Vector3 center = _storage.transform.position;
        Train.DamageWagonAt(WagonIndex, damage, center);
        DamagePlayersNear(center, _explosionRadius, _explosionPlayerDamage);
        SendStationEvent(ExplosionEvent);
    }
 
    public override void OnStationEvent(int code)
    {
        if (code != ExplosionEvent || _storage == null) return;
        AudioManager.PlayAt(Sfx.Explosion, _storage.transform.position);
        if (_explosionEffect == null) return;
 
        GameObject effect = Instantiate(_explosionEffect, _storage.transform.position, Quaternion.identity, _storage.transform);
        Destroy(effect, 5f);
    }
 
    // ----- helpers -------------------------------------------------------------------
 
    private static void DamagePlayersNear(Vector3 center, float radius, int damage)
    {
        if (radius <= 0f || damage <= 0 || NetworkManager.Singleton == null) return;
 
        float radiusSqr = radius * radius;
        foreach (NetworkClient client in NetworkManager.Singleton.ConnectedClientsList)
        {
            if (client.PlayerObject == null) continue;
            if ((client.PlayerObject.transform.position - center).sqrMagnitude > radiusSqr) continue;
 
            PlayerHealth health = client.PlayerObject.GetComponent<PlayerHealth>();
            if (health != null) health.ApplyDamage(damage, center, PlayerHealth.EnvironmentAttacker);
        }
    }
}
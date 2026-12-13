using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
 
public sealed class TrainAudio : NetworkBehaviour
{
    public static TrainAudio Instance { get; private set; }
 
    [Header("Alarms")]
    [Tooltip("Lok alarm while its HP is at or below this fraction.")]
    [SerializeField, Range(0f, 1f)] private float _lokAlarmBelow = 0.25f;
 
    [Tooltip("Fuel alarm while the tank is at or below this fraction.")]
    [SerializeField, Range(0f, 1f)] private float _fuelAlarmBelow = 0.15f;
 
    [Tooltip("Alarm on a wagon that is one defect away from being destroyed.")]
    [SerializeField] private bool _wagonAlarms = true;
 
    [SerializeField, Min(0.1f)] private float _checkInterval = 0.5f;
 
    [Header("Wind")]
    [Tooltip("Wind volume at standstill (0..1); full volume at top speed.")]
    [SerializeField, Range(0f, 1f)] private float _windAtStandstill = 0f;
 
    private AudioLoop _lokAlarm;
    private AudioLoop _fuelAlarm;
    private AudioLoop _wind;
    private readonly Dictionary<int, AudioLoop> _wagonAlarmLoops = new Dictionary<int, AudioLoop>();
    private float _nextCheck;
 
    public override void OnNetworkSpawn() => Instance = this;
 
    public override void OnNetworkDespawn()
    {
        StopAll();
        if (Instance == this) Instance = null;
    }
 
    // ----- server -> every machine --------------------------------------------------
 
    public static void PlayAt(Sfx id, Vector3 position)
    {
        if (id != Sfx.None && Instance != null && Instance.IsServer && Instance.IsSpawned)
            Instance.PlayClientRpc(id, position);
    }
 
    [ClientRpc]
    private void PlayClientRpc(Sfx id, Vector3 position) => AudioManager.PlayAt(id, position);
 
    // ----- alarms and wind (every machine) ----------------------------------------------
 
    private void Update()
    {
        if (!IsSpawned) return;
 
        TrainHealth health = TrainHealth.Instance;
        if (health == null || health.IsDead)
        {
            StopAll();
            return;
        }
 
        UpdateWind();
 
        if (Time.time < _nextCheck) return;
        _nextCheck = Time.time + _checkInterval;
 
        Transform lok = health.CarryReference;
 
        bool lokCritical = health.LokMaxHp > 0 && health.LokHp > 0 && health.LokHp <= health.LokMaxHp * _lokAlarmBelow;
        SetLoop(ref _lokAlarm, lokCritical, Sfx.AlarmLokCritical, lok);
 
        LokFuel fuel = LokFuel.Instance;
        SetLoop(ref _fuelAlarm, fuel != null && fuel.Fraction <= _fuelAlarmBelow, Sfx.AlarmFuelLow, lok);
 
        UpdateWagonAlarms(health);
    }
 
    private void UpdateWind()
    {
        TrainMotion motion = TrainMotion.Instance;
        if (_wind == null && AudioManager.HasSound(Sfx.Wind)) _wind = AudioManager.Loop(Sfx.Wind, null);
        if (_wind == null || motion == null || motion.MaxSpeed <= 0f) return;
 
        float speed = Mathf.Clamp01(motion.Speed / motion.MaxSpeed);
        _wind.SetVolume(Mathf.Lerp(_windAtStandstill, 1f, speed));
    }
 
    private void UpdateWagonAlarms(TrainHealth health)
    {
        Trainbuilder builder = Trainbuilder.Instance;
 
        for (int w = 0; w < health.WagonCount; w++)
        {
            bool critical = false;
            if (_wagonAlarms && !health.IsWagonDestroyed(w) && !health.IsDetached(w))
            {
                int defects = health.DefectsOf(w);
                int broken = 0;
                for (int p = 0; p < defects; p++) if (health.IsDefectBroken(w, p)) broken++;
                critical = defects > 1 && broken == defects - 1;
            }
 
            _wagonAlarmLoops.TryGetValue(w, out AudioLoop loop);
            Transform car = builder != null ? builder.GetCar(w + builder.FirstWagonCar) : null;
            SetLoop(ref loop, critical && car != null, Sfx.AlarmWagonCritical, car);
 
            if (loop != null) _wagonAlarmLoops[w] = loop;
            else _wagonAlarmLoops.Remove(w);
        }
    }
 
    private static void SetLoop(ref AudioLoop loop, bool on, Sfx id, Transform at)
    {
        if (on && loop == null) loop = AudioManager.Loop(id, at);
        else if (!on && loop != null)
        {
            loop.Stop();
            loop = null;
        }
    }
 
    private void StopAll()
    {
        _lokAlarm?.Stop();
        _fuelAlarm?.Stop();
        _wind?.Stop();
        _lokAlarm = _fuelAlarm = _wind = null;
 
        foreach (AudioLoop loop in _wagonAlarmLoops.Values) loop.Stop();
        _wagonAlarmLoops.Clear();
    }
}
 
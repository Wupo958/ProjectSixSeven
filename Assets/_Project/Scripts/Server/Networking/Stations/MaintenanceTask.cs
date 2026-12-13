using Unity.Netcode;
using UnityEngine;
using UnityEngine.Events;

public abstract class MaintenanceTask : MinigameStation
{
    [Header("Maintenance")]
    [Tooltip("Seconds until the task is due, picked randomly between Min and Max " +
             "each time (at the start and after every completion).")]
    [SerializeField, Min(0f)] private float _minInterval = 60f;
    [SerializeField, Min(0f)] private float _maxInterval = 120f;
 
    [Tooltip("Seconds after becoming due until the active effect is at full strength.")]
    [SerializeField, Min(0.1f)] private float _rampSeconds = 60f;
 
    [Tooltip("Optional object shown only while the task is due (dripping oil, rattling plate, ...).")]
    [SerializeField] private GameObject _activeVisual;

    [Header("Hooks (e.g. sounds)")]
    [Tooltip("Called on every machine when the task becomes due.")]
    [SerializeField] private UnityEvent _onDue;

    [Tooltip("Called on every machine every Repeat Every seconds while due (squeaking, clattering). 0 = off.")]
    [SerializeField] private UnityEvent _whileDue;
    [SerializeField, Min(0f)] private float _repeatEvery = 0f;

    private float _nextRepeat;
 
    private double _activeSince = -1.0;
    private double _nextDue = -1.0;
 
    protected static double Now => NetworkManager.Singleton != null ? NetworkManager.Singleton.ServerTime.Time : Time.timeAsDouble;
 
    public float Severity => IsActive && _activeSince >= 0.0 ? Mathf.Clamp01((float)((Now - _activeSince) / _rampSeconds)) : 0f;
 
    protected override bool IsAvailable => IsActive && Hub != null;
    protected override string ActionVerb => "Fix";
    protected override Sfx ActivatedSound => Sfx.MaintenanceDue;
    protected virtual Sfx DueRepeatSound => Sfx.None;
 
    protected virtual void Awake()
    {
        if (_activeVisual != null) _activeVisual.SetActive(false);
    }
 
    public override void ApplyStationState(double activeSince)
    {
        _activeSince = activeSince;
        bool active = activeSince >= 0.0;
 
        if (_activeVisual != null) _activeVisual.SetActive(active);
        if (!active && IsServer) ScheduleNext();
 
        if (active && !IsActive)
        {
            _onDue?.Invoke();
            _nextRepeat = Time.time + _repeatEvery;
        }

        SetActiveState(active);
    }
 
    public override string GetPrompt(PlayerInteractor player)
    {
        string prompt = base.GetPrompt(player);
        if (!IsActive || string.IsNullOrEmpty(prompt)) return prompt;
        return $"{prompt}  ({Mathf.RoundToInt(Severity * 100f)}%)";
    }
 
    protected override void Update()
    {
        base.Update();

        if (IsActive && _repeatEvery > 0f && Time.time >= _nextRepeat)
        {
            _nextRepeat = Time.time + _repeatEvery;
            _whileDue?.Invoke();
            AudioManager.PlayAt(DueRepeatSound, transform.position);
        }
 
        if (!IsServer || IsActive || Hub == null || !Hub.IsSpawned || StationIndex < 0) return;
 
        if (_nextDue < 0.0)
        {
            ScheduleNext();
        }
        else if (Now >= _nextDue)
        {
            _nextDue = -1.0;
            Hub.SetActive(StationIndex, true);
        }
    }
 
    private void ScheduleNext() =>
        _nextDue = Now + Random.Range(_minInterval, Mathf.Max(_minInterval, _maxInterval));
 
    protected override void Complete(PlayerInteractor player) => Hub.DeactivateServerRpc(StationIndex);
 
    // ----- testing (MaintenanceTaskEditor) -------------------------------------------
 
    public void DebugSetActive(bool active)
    {
        if (Hub != null && Hub.IsSpawned && StationIndex >= 0) Hub.DebugSetActiveServerRpc(StationIndex, active);
    }
}
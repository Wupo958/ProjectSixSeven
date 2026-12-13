using Unity.Netcode;
using UnityEngine;
using UnityEngine.Events;
 
public sealed class ElectricalPanelDefect : Defect
{
    private const int ZapEvent = 1;
 
    [Header("Zapping (active effect)")]
    [Tooltip("Put on players near the panel when it zaps, e.g. Shocked (a short slow).")]
    [SerializeField] private StatusEffect _zapEffect;
 
    [Tooltip("Reach of a zap around the panel, in metres (flat).")]
    [SerializeField, Min(0f)] private float _zapRadius = 2f;
 
    [Tooltip("How far above and below the panel a zap reaches, in metres.")]
    [SerializeField, Min(0f)] private float _zapHeight = 2f;
 
    [Tooltip("Random seconds between zaps (min, max).")]
    [SerializeField] private Vector2 _zapInterval = new Vector2(4f, 7f);
 
    [Tooltip("Optional, e.g. a small blue FX_Explosion. Shown on every machine at each zap.")]
    [SerializeField] private GameObject _zapVisual;
 
    [Tooltip("Every machine, at each zap (sound, sparks).")]
    [SerializeField] private UnityEvent _onZap;
 
    [Header("Failure")]
    [Tooltip("Put on the player who failed the minigame, e.g. Electrocuted (a heavy slow or stun).")]
    [SerializeField] private StatusEffect _failEffect;
 
    private float _nextZap;

    protected override Sfx ActiveLoopSound => Sfx.PanelBuzz;
 
    private void Reset() => SetDefaults("Electrical Panel", MinigameType.Current, 4);
 
    protected override string ActionVerb => "Fix";
 
    // ----- active: zapping ----------------------------------------------------------------
 
    protected override void OnActivated()
    {
        if (IsServer) ScheduleZap();
    }
 
    protected override void WhileActive(float deltaTime)
    {
        if (!IsServer || Time.time < _nextZap) return;
        ScheduleZap();
 
        if (_zapEffect != null)
        {
            ulong fixer = Holder;
            foreach (NetworkObject player in NearbyPlayers.Around(transform.position, _zapRadius, _zapHeight))
            {
                if (player.OwnerClientId == fixer) continue;
                StatusEffectReceiver receiver = player.GetComponent<StatusEffectReceiver>();
                if (receiver != null) receiver.Apply(_zapEffect);
            }
        }
 
        SendStationEvent(ZapEvent);
    }
 
    private void ScheduleZap() =>
        _nextZap = Time.time + Random.Range(_zapInterval.x, Mathf.Max(_zapInterval.x, _zapInterval.y));
 
    public override void OnStationEvent(int code)
    {
        if (code != ZapEvent) return;
 
        _onZap?.Invoke();
        AudioManager.PlayAt(Sfx.Zap, transform.position);
        if (_zapVisual != null)
        {
            GameObject zap = Instantiate(_zapVisual, transform.position, Quaternion.identity, transform.parent);
            Destroy(zap, 3f);
        }
    }
 
    // ----- failure ---------------------------------------------------------------------------
 
    protected override void OnFailedLocal(PlayerInteractor player)
    {
        if (_failEffect != null && StatusEffectReceiver.Local != null)
            StatusEffectReceiver.Local.RequestApply(_failEffect);
    }
 
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.4f, 0.7f, 1f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, _zapRadius);
    }
}
 
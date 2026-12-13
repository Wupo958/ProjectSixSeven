using Unity.Netcode;
using UnityEngine;
 
public sealed class PipeBurstDefect : Defect
{
    [Header("Steam (active effect)")]
    [Tooltip("Put on players standing in the steam, again and again while they're inside. E.g. a grey Screen Overlay, Duration 1.5, Fade Out 0.5, Stacking = Refresh.")]
    [SerializeField] private StatusEffect _steamEffect;
 
    [Tooltip("Horizontal reach of the steam around the valve, in metres (GDD: roughly 3 x 3 m).")]
    [SerializeField, Min(0f)] private float _steamRadius = 1.5f;
 
    [Tooltip("How far above and below the valve the steam reaches, in metres.")]
    [SerializeField, Min(0f)] private float _steamHeight = 2f;
 
    [Tooltip("Seconds between steam checks. Keep it well below the Steam Effect's Duration.")]
    [SerializeField, Min(0.05f)] private float _checkInterval = 0.25f;
 
    [Header("Failure")]
    [Tooltip("Put on the player who failed the minigame, e.g. Blinded.")]
    [SerializeField] private StatusEffect _failEffect;
 
    private float _nextCheck;
 
    private void Reset() => SetDefaults("Burst Pipe", MinigameType.Valve, 3);
 
    protected override string ActionVerb => "Seal";
    protected override Sfx ActiveLoopSound => Sfx.SteamHiss;
 
    // ----- active: steam -----------------------------------------------------------
 
    protected override void WhileActive(float deltaTime)
    {
        if (!IsServer || _steamEffect == null || Time.time < _nextCheck) return;
        _nextCheck = Time.time + _checkInterval;
 
        foreach (NetworkObject player in NearbyPlayers.Around(transform.position, _steamRadius, _steamHeight))
        {
            StatusEffectReceiver receiver = player.GetComponent<StatusEffectReceiver>();
            if (receiver != null) receiver.Apply(_steamEffect);
        }
    }
 
    // ----- failure: blinded ------------------------------------------------------------
 
    protected override void OnFailedLocal(PlayerInteractor player)
    {
        if (_failEffect != null && StatusEffectReceiver.Local != null)
            StatusEffectReceiver.Local.RequestApply(_failEffect);
    }
 
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.8f, 0.8f, 0.8f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, _steamRadius);
    }
}
 
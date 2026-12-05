using UnityEngine;

public abstract class ItemAbility : ScriptableObject
{
    public enum Targeting
    {
        Self = 0,       
        LookedAt = 1,  
    }
 
    [Tooltip("Shown in the prompt, e.g. \"Heal yourself\".")]
    [SerializeField] private string _displayName = "Use";
 
    [SerializeField] private Targeting _targeting = Targeting.Self;
 
    [Tooltip("Metres from your eyes. Looked At only.")]
    [SerializeField, Min(0f)] private float _range = 3f;
 
    [Tooltip("Seconds the button must be held until it's used. 0 = on click. " +
             "Releasing, looking away or the target becoming invalid cancels it.")]
    [SerializeField, Min(0f)] private float _holdTime = 0f;
 
    [Tooltip("Seconds until it can be used again.")]
    [SerializeField, Min(0f)] private float _cooldown = 1f;
 
    [Tooltip("Optional. Played on every machine at the target when used.")]
    [SerializeField] private AudioClip _sound;
 
    public string DisplayName => _displayName;
    public Targeting Target => _targeting;
    public float Range => _range;
    public float HoldTime => _holdTime;
    public float Cooldown => _cooldown;
 
    public abstract bool CanUseOn(GameObject user, GameObject target);
 
    public abstract void Execute(GameObject user, GameObject target);
 
    public virtual void PlayFeedback(GameObject user, GameObject target)
    {
        GameObject at = target != null ? target : user;
        if (_sound != null && at != null) AudioSource.PlayClipAtPoint(_sound, at.transform.position);
    }
}
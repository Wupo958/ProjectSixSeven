using UnityEngine;
 
public sealed class MusicDirector : MonoBehaviour
{
    [Tooltip("Seconds a crossfade takes.")]
    [SerializeField, Min(0.1f)] private float _fadeSeconds = 2.5f;
 
    [Tooltip("Seconds combat music keeps playing after the last enemy is gone, so short gaps don't flip it back and forth.")]
    [SerializeField, Min(0f)] private float _combatLinger = 6f;
 
    [Tooltip("Seconds a new mood has to last before the music follows. Scene changes and the first enemies appearing then don't start several crossfades at once.")]
    [SerializeField, Min(0f)] private float _settleSeconds = 1f;
 
    [SerializeField, Min(0.1f)] private float _checkInterval = 0.5f;
 
    private enum Mood { None, Calm, Combat, Station }
 
    private AudioSource _current;
    private AudioSource _next;
    private float _currentTarget;   
    private float _nextTarget;
    private Mood _mood = Mood.None;
    private Mood _pending = Mood.None;
    private float _pendingSince;
    private float _lastCombat = float.NegativeInfinity;
    private float _nextCheck;
 
    private void Start()
    {
        _current = CreateSource("Music A");
        _next = CreateSource("Music B");
    }
 
    private AudioSource CreateSource(string sourceName)
    {
        var go = new GameObject(sourceName);
        go.transform.SetParent(transform, false);
        AudioSource source = go.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        source.volume = 0f;
        if (AudioManager.Instance != null) source.outputAudioMixerGroup = AudioManager.Instance.MusicGroup;
        return source;
    }
 
    private void Update()
    {
        if (Time.unscaledTime >= _nextCheck)
        {
            _nextCheck = Time.unscaledTime + _checkInterval;
            Mood mood = CurrentMood();
            if (mood != _pending)
            {
                _pending = mood;
                _pendingSince = Time.unscaledTime;
            }
 
            if (_pending != _mood && Time.unscaledTime - _pendingSince >= _settleSeconds) SwitchTo(_pending);
        }
 
        float step = Mathf.Min(Time.unscaledDeltaTime, 0.05f) / _fadeSeconds;
        _current.volume = Mathf.MoveTowards(_current.volume, _currentTarget, step);
        _next.volume = Mathf.MoveTowards(_next.volume, _nextTarget, step);
        if (_next.isPlaying && _next.volume <= 0f && _nextTarget <= 0f) _next.Stop();
    }
 
    private Mood CurrentMood()
    {
        if (TrainHealth.Instance == null) return Mood.Station;   
 
        if (FindObjectsByType<EnemyBase>(FindObjectsSortMode.None).Length > 0) _lastCombat = Time.unscaledTime;
        return Time.unscaledTime - _lastCombat < _combatLinger ? Mood.Combat : Mood.Calm;
    }
 
    private void SwitchTo(Mood mood)
    {
        _mood = mood;
        Sound sound = MusicFor(mood);
        AudioClip clip = sound != null ? sound.Pick() : null;
 
        if (clip != null && _current.clip == clip && _current.isPlaying)
        {
            _currentTarget = sound.Volume;
            return;
        }
 
        (_current, _next) = (_next, _current);
        _nextTarget = 0f;
 
        if (clip == null)
        {
            _currentTarget = 0f;
            return;
        }
 
        _current.clip = clip;
        _current.volume = 0f;
        _current.Play();
        _currentTarget = sound.Volume;
    }
 
    private static Sound MusicFor(Mood mood)
    {
        AudioLibrary library = AudioManager.Instance != null ? AudioManager.Instance.Library : null;
        if (library == null) return null;
 
        switch (mood)
        {
            case Mood.Combat: return library.CombatMusic;
            case Mood.Station: return library.StationMusic.HasClips ? library.StationMusic : library.CalmMusic;
            default: return library.CalmMusic;
        }
    }
}
 
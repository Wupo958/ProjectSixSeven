using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
 
[DefaultExecutionOrder(-100)]
public sealed class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }
 
    [SerializeField] private AudioLibrary _library;
 
    [Header("Mixer")]
    [SerializeField] private AudioMixer _mixer;
    [SerializeField] private AudioMixerGroup _sfxGroup;
    [SerializeField] private AudioMixerGroup _musicGroup;
 
    [Tooltip("Exposed mixer parameters for the SFX / Music group volumes.")]
    [SerializeField] private string _sfxVolumeParameter = "SfxVolume";
    [SerializeField] private string _musicVolumeParameter = "MusicVolume";
 
    [Header("Voices")]
    [Tooltip("One-shots that can play at once. Further ones are skipped while all are busy.")]
    [SerializeField, Min(4)] private int _voices = 32;
 
    [Tooltip("Within this many metres a 3D sound plays at full volume.")]
    [SerializeField, Min(0.1f)] private float _fullVolumeDistance = 3f;
 
    [Header("Debug")]
    [Tooltip("Logs every sound request and what happened to it (played, empty slot, ...).")]
    [SerializeField] private bool _logRequests;
 
    [Tooltip("Seconds between checks whether the scene has its own Audio Listener.")]
    [SerializeField, Min(0.1f)] private float _listenerCheckInterval = 0.25f;
 
    private readonly List<AudioSource> _pool = new List<AudioSource>();
    private AudioListener _fallbackListener;
    private float _nextListenerCheck;
    private readonly List<AudioLoop> _loops = new List<AudioLoop>();
 
    public AudioLibrary Library => _library;
    public AudioMixerGroup MusicGroup => _musicGroup;
 
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
 
        Instance = this;
        DontDestroyOnLoad(gameObject);
 
        for (int i = 0; i < _voices; i++) _pool.Add(CreateSource($"Voice {i + 1}"));
 
        var listener = new GameObject("Fallback Listener");
        listener.transform.SetParent(transform, false);
        _fallbackListener = listener.AddComponent<AudioListener>();
        GameSettings.Changed += ApplyVolumes;
    }
 
    private void Start() => ApplyVolumes();
 
    private void OnDestroy()
    {
        if (Instance != this) return;
        GameSettings.Changed -= ApplyVolumes;
        Instance = null;
    }
 
    private void ApplyVolumes()
    {
        if (_mixer == null) return;
        _mixer.SetFloat(_sfxVolumeParameter, ToDecibels(GameSettings.SfxVolume));
        _mixer.SetFloat(_musicVolumeParameter, ToDecibels(GameSettings.MusicVolume));
    }
 
    private static float ToDecibels(float volume) => volume <= 0.0001f ? -80f : 20f * Mathf.Log10(volume);
 
    // ----- API -----------------------------------------------------------------------
 
    public static void PlayAt(Sfx id, Vector3 position)
    {
        if (id == Sfx.None || !HasInstance(id.ToString())) return;
        Instance.PlayOneShot(id.ToString(), Instance.Get(id), position, true);
    }
 
    public static void Play2D(Sfx id)
    {
        if (id == Sfx.None || !HasInstance(id.ToString())) return;
        Instance.PlayOneShot(id.ToString(), Instance.Get(id), Vector3.zero, false);
    }
 
    public static void PlayWeapon(WeaponDefinition weapon, bool reload, Vector3 position)
    {
        string label = reload ? "Weapon reload" : "Weapon fire";
        if (!HasInstance(label)) return;
        Sound sound = Instance._library != null ? Instance._library.WeaponSound(weapon, reload) : null;
        Instance.PlayOneShot(label, sound, position, true);
    }

    public static bool HasSound(Sfx id)
    {
        if (Instance == null || Instance._library == null || id == Sfx.None) return false;
        Sound sound = Instance._library.Get(id);
        return sound != null && sound.HasClips;
    }
 
    private static bool s_warnedMissing;
 
    private static bool HasInstance(string label)
    {
        if (Instance != null) return true;
        if (!s_warnedMissing)
        {
            s_warnedMissing = true;
            Debug.LogWarning($"[Audio] {label} requested, but there is no AudioManager. It has to be in the first scene that loads.");
        }
        return false;
    }
 
    private void Log(string message)
    {
        if (_logRequests) Debug.Log("[Audio] " + message, this);
    }
 
    public static AudioLoop Loop(Sfx id, Transform follow)
    {
        if (Instance == null) return null;
 
        if (id == Sfx.None) return null;
        Sound sound = Instance.Get(id);
        if (sound == null || !sound.HasClips)
        {
            Instance.Log($"Loop {id}: {(sound == null ? "no Audio Library assigned" : "slot is empty")}");
            return null;
        }
 
        AudioSource source = Instance.CreateSource($"Loop {id}");
        Instance.Configure(source, sound, follow != null);
        source.clip = sound.Pick();
        source.loop = true;
        if (follow != null) source.transform.position = follow.position;
        source.Play();
        Instance.Log($"Loop {id}: playing {source.clip.name}, volume {source.volume:0.##}, " +
                     $"{(follow != null ? "following " + follow.name : "2D")}, group {GroupName(source)}");
 
        var loop = new AudioLoop(source, follow, sound.Volume);
        Instance._loops.Add(loop);
        return loop;
    }
 
    internal void StopLoop(AudioLoop loop)
    {
        _loops.Remove(loop);
        if (loop.Source != null) Destroy(loop.Source.gameObject);
    }
 
    // ----- playing ---------------------------------------------------------------------
 
    private Sound Get(Sfx id) => id == Sfx.None || _library == null ? null : _library.Get(id);
 
    private void PlayOneShot(string label, Sound sound, Vector3 position, bool spatial)
    {
        if (sound == null) { Log($"{label}: no Audio Library assigned"); return; }
        if (!sound.HasClips) { Log($"{label}: slot is empty"); return; }
 
        AudioSource source = FreeVoice();
        if (source == null) { Log($"{label}: all {_voices} voices busy, skipped"); return; }
 
        Configure(source, sound, spatial);
        source.transform.position = position;
        source.clip = sound.Pick();
        source.loop = false;
        source.Play();
 
        Log($"{label}: playing {source.clip.name}, volume {source.volume:0.##}, pitch {source.pitch:0.##}, " +
            $"{(spatial ? "3D at " + position : "2D")}, group {GroupName(source)}");
    }
 
    private static string GroupName(AudioSource source) =>
        source.outputAudioMixerGroup != null ? source.outputAudioMixerGroup.name : "none (Master)";
 
    private AudioSource FreeVoice()
    {
        foreach (AudioSource source in _pool)
            if (!source.isPlaying) return source;
        return null;
    }
 
    private AudioSource CreateSource(string sourceName)
    {
        var go = new GameObject(sourceName);
        go.transform.SetParent(transform, false);
        AudioSource source = go.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.dopplerLevel = 0f; 
        return source;
    }
 
    private void Configure(AudioSource source, Sound sound, bool spatial)
    {
        source.outputAudioMixerGroup = _sfxGroup;
        source.volume = sound.Volume;
        float pitch = Random.Range(sound.Pitch.x, Mathf.Max(sound.Pitch.x, sound.Pitch.y));
        source.pitch = pitch > 0.01f ? pitch : 1f;  
        source.spatialBlend = spatial ? 1f : 0f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = _fullVolumeDistance;
        source.maxDistance = Mathf.Max(_fullVolumeDistance + 1f, sound.MaxDistance);
    }
 
    private void LateUpdate()
    {
        UpdateFallbackListener();
 
        for (int i = _loops.Count - 1; i >= 0; i--)
        {
            AudioLoop loop = _loops[i];
            if (loop.Source == null) { _loops.RemoveAt(i); continue; }
            if (!loop.Follows) continue;
 
            if (loop.Follow == null) 
            {
                StopLoop(loop);
                continue;
            }
 
            loop.Source.transform.position = loop.Follow.position;
            loop.Source.mute = !loop.Follow.gameObject.activeInHierarchy;
        }
    }
 
    private void UpdateFallbackListener()
    {
        if (Time.unscaledTime < _nextListenerCheck) return;
        _nextListenerCheck = Time.unscaledTime + _listenerCheckInterval;
 
        bool otherListener = false;
        foreach (AudioListener listener in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
        {
            if (listener != _fallbackListener && listener.isActiveAndEnabled)
            {
                otherListener = true;
                break;
            }
        }
 
        if (_fallbackListener.enabled == otherListener) _fallbackListener.enabled = !otherListener;
    }
}
 
public sealed class AudioLoop
{
    internal readonly AudioSource Source;
    internal readonly Transform Follow;
    internal readonly bool Follows;
    private readonly float _baseVolume;
 
    internal AudioLoop(AudioSource source, Transform follow, float baseVolume)
    {
        Source = source;
        Follow = follow;
        Follows = follow != null;
        _baseVolume = baseVolume;
    }
 
    public void SetVolume(float factor)
    {
        if (Source != null) Source.volume = _baseVolume * Mathf.Clamp01(factor);
    }
 
    public void Stop()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.StopLoop(this);
    }
}
 
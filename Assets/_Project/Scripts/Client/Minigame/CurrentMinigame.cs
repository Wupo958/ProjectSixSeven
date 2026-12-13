using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
 
public sealed class CurrentMinigame : MinigameBase
{
    [Header("Input")]
    [SerializeField] private Key _holdKey = Key.Space;
    [SerializeField] private Key _cancelKey = Key.Escape;
 
    [Header("UI")]
    [SerializeField] private TMP_Text _label;
 
    [Tooltip("Image with Image Type = Filled (Horizontal).")]
    [SerializeField] private Image _meter;
 
    [SerializeField] private Image _lamp;
    [SerializeField] private Color _calmColor = new Color(0.3f, 0.9f, 0.4f);
    [SerializeField] private Color _warningColor = new Color(1f, 0.8f, 0.2f);
    [SerializeField] private Color _currentColor = new Color(0.55f, 0.8f, 1f);
    [SerializeField] private Color _offColor = new Color(0.2f, 0.2f, 0.2f);
 
    [Header("Rules")]
    [Tooltip("Random seconds the panel stays calm (min, max).")]
    [SerializeField] private Vector2 _calmTime = new Vector2(1.5f, 3f);
 
    [Tooltip("Seconds of warning before the current comes.")]
    [SerializeField, Min(0.1f)] private float _warningTime = 0.8f;
 
    [Tooltip("Random seconds the current flows (min, max).")]
    [SerializeField] private Vector2 _currentTime = new Vector2(0.8f, 1.4f);
 
    [Header("Audio (optional)")]
    [SerializeField] private AudioSource _audio;
    [SerializeField] private AudioClip _warningClip;
    [SerializeField] private AudioClip _currentClip;
 
    private enum Phase { Calm, Warning, Current }
 
    private Phase _phase;
    private float _phaseEnd;
    private float _progress;  
 
    protected override void OnBegin()
    {
        _progress = 0f;
        Enter(Phase.Calm);
        Refresh(false);
    }
 
    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return;
        if (kb[_cancelKey].wasPressedThisFrame) { Cancel(); return; }
 
        bool holding = kb[_holdKey].isPressed;
 
        if (_phase == Phase.Current)
        {
            if (holding) { Fail(); return; }
        }
        else if (holding)
        {
            _progress += Time.deltaTime / Difficulty;
            if (_progress >= 1f) { Succeed(); return; }
        }
 
        if (Time.time >= _phaseEnd)
            Enter(_phase == Phase.Calm ? Phase.Warning : _phase == Phase.Warning ? Phase.Current : Phase.Calm);
 
        Refresh(holding);
    }
 
    private void Enter(Phase phase)
    {
        _phase = phase;
        _phaseEnd = Time.time + phase switch
        {
            Phase.Calm => Random.Range(_calmTime.x, Mathf.Max(_calmTime.x, _calmTime.y)),
            Phase.Warning => _warningTime,
            _ => Random.Range(_currentTime.x, Mathf.Max(_currentTime.x, _currentTime.y)),
        };
 
        AudioClip clip = phase == Phase.Warning ? _warningClip : phase == Phase.Current ? _currentClip : null;
        if (_audio != null && clip != null) _audio.PlayOneShot(clip);
    }
 
    private void Refresh(bool holding)
    {
        if (_meter != null) _meter.fillAmount = _progress;
 
        if (_lamp != null)
        {
            bool flicker = Mathf.Repeat(Time.time * 10f, 1f) < 0.5f;
            _lamp.color = _phase switch
            {
                Phase.Calm => _calmColor,
                Phase.Warning => flicker ? _warningColor : _offColor,
                _ => flicker ? _currentColor : Color.white,
            };
        }
 
        if (_label == null) return;
        int percent = Mathf.FloorToInt(_progress * 100f);
        _label.text = _phase switch
        {
            Phase.Calm => $"Hold [{_holdKey}] to fix the panel   {percent}%",
            Phase.Warning => holding ? "<color=#FFCC33>Current incoming - let go!</color>" : "Current incoming...",
            _ => "<color=#8CCBFF>CURRENT! Don't touch it!</color>",
        };
    }
}
 
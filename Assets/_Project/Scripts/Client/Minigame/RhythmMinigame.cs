using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
 
public sealed class RhythmMinigame : MinigameBase
{
    [Header("Input")]
    [SerializeField] private Key _tapKey = Key.Space;
    [SerializeField] private Key _cancelKey = Key.Escape;
 
    [Header("UI")]
    [SerializeField] private TMP_Text _label;
    [SerializeField] private Image _lamp;
    [SerializeField] private Color _idleColor = new Color(0.25f, 0.25f, 0.25f);
    [SerializeField] private Color _beatColor = new Color(1f, 0.85f, 0.3f);
    [SerializeField] private Color _tapColor = new Color(0.3f, 0.8f, 1f);
 
    [Header("Sound (optional)")]
    [SerializeField] private AudioSource _audio;
    [SerializeField] private AudioClip _beatClip;
 
    [Header("Rules")]
    [Tooltip("Beats in the first rhythm. Every further rhythm adds one.")]
    [SerializeField, Min(2)] private int _startBeats = 3;
    [Tooltip("The two gap lengths a rhythm is made of (seconds). Keep them clearly different.")]
    [SerializeField] private float _shortGap = 0.35f;
    [SerializeField] private float _longGap = 0.9f;
 
    private enum Phase { Listen, Repeat, Pause }
 
    private Phase _phase;
    private float _phaseStart;
    private int _round;
    private float[] _pattern;        
    private int _nextBeat;
    private readonly List<float> _taps = new List<float>();
    private float _flash;            
    private Color _flashColor;
    private string _pauseMessage;
    private string _dots = string.Empty;  
 
    protected override void OnBegin()
    {
        _round = 0;
        NewPattern();
        Begin(Phase.Listen);
    }
 
    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return;
        if (kb[_cancelKey].wasPressedThisFrame) { Cancel(); return; }
 
        float t = Time.time - _phaseStart;
 
        switch (_phase)
        {
            case Phase.Listen:
                while (_nextBeat < _pattern.Length && t - 0.6f >= _pattern[_nextBeat])
                {
                    Blink(_beatColor, true);
                    AddDot(_nextBeat == 0 ? 0f : _pattern[_nextBeat] - _pattern[_nextBeat - 1]);
                    _nextBeat++;
                    ShowText("Listen...");
                }
                if (_nextBeat >= _pattern.Length && t - 0.6f >= _pattern[_pattern.Length - 1] + 0.6f)
                    Begin(Phase.Repeat);
                break;
 
            case Phase.Repeat:
                if (kb[_tapKey].wasPressedThisFrame)
                {
                    _taps.Add(Time.time);
                    Blink(_tapColor, true);
                    AddDot(_taps.Count == 1 ? 0f : _taps[_taps.Count - 1] - _taps[_taps.Count - 2]);
                    ShowText($"Your turn: tap the rhythm with [{_tapKey}]");
                    if (_taps.Count == _pattern.Length) Judge();
                }
                else if ((_taps.Count > 0 && Time.time - _taps[_taps.Count - 1] > _longGap + 1f) ||
                         (_taps.Count == 0 && t > 6f))
                {
                    Retry("Not quite - listen again");
                }
                break;
 
            case Phase.Pause:
                if (t > 1f) Begin(Phase.Listen);
                break;
        }
 
        _flash = Mathf.Max(0f, _flash - Time.deltaTime * 4f);
        if (_lamp != null) _lamp.color = Color.Lerp(_idleColor, _flashColor, _flash);
    }
 
    private void Judge()
    {
        for (int i = 1; i < _pattern.Length; i++)
        {
            bool shouldBeLong = IsLong(_pattern[i] - _pattern[i - 1]);
            bool wasLong = IsLong(_taps[i] - _taps[i - 1]);
            if (shouldBeLong != wasLong)
            {
                Retry("Wrong rhythm - listen again");
                return;
            }
        }
 
        _round++;
        if (_round >= Difficulty) { Succeed(); return; }
 
        NewPattern();
        _pauseMessage = "Good!";
        Begin(Phase.Pause);
    }
 
    private void Retry(string message)
    {
        _pauseMessage = message;
        Begin(Phase.Pause);
    }
 
    private void Begin(Phase phase)
    {
        _phase = phase;
        _phaseStart = Time.time;
        _nextBeat = 0;
        _taps.Clear();
        if (phase != Phase.Pause) _dots = string.Empty;
 
        ShowText(phase == Phase.Listen ? "Listen..."
               : phase == Phase.Repeat ? $"Your turn: tap the rhythm with [{_tapKey}]"
               : _pauseMessage);
    }
 
    private bool IsLong(float gap) => gap > (_shortGap + _longGap) * 0.5f;
 
    private void AddDot(float gapBefore)
    {
        if (_dots.Length > 0) _dots += IsLong(gapBefore) ? "<space=1.6em>" : "<space=0.3em>";
        _dots += "<b>O</b>";
    }
 
    private void ShowText(string text)
    {
        if (_label == null) return;
        string progress = $"<size=70%>Rhythm {_round + 1}/{Difficulty}   [{_cancelKey}] cancel</size>";
        _label.text = $"{text}  {_dots}\n{progress}";
    }
 
    private void NewPattern()
    {
        int beats = _startBeats + _round;
        _pattern = new float[beats];
        for (int i = 1; i < beats; i++)
            _pattern[i] = _pattern[i - 1] + (Random.value < 0.5f ? _shortGap : _longGap);
    }
 
    private void Blink(Color color, bool sound)
    {
        _flash = 1f;
        _flashColor = color;
        if (sound && _audio != null && _beatClip != null) _audio.PlayOneShot(_beatClip);
    }
}
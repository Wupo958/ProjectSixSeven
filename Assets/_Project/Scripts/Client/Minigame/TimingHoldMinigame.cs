using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
 
public sealed class TimingHoldMinigame : MinigameBase
{
    [Header("Input")]
    [SerializeField] private Key _holdKey = Key.Space;
    [SerializeField] private Key _cancelKey = Key.Escape;
 
    [Header("UI")]
    [SerializeField] private TMP_Text _label;
    [SerializeField] private Image _lamp;
    [SerializeField] private Color _waitColor = new Color(0.25f, 0.25f, 0.25f);
    [SerializeField] private Color _holdColor = new Color(1f, 0.75f, 0.2f);
    [SerializeField] private Color _releaseColor = new Color(0.3f, 0.9f, 0.4f);
    [SerializeField] private Color _mistakeColor = new Color(1f, 0.3f, 0.3f);
 
    [Header("Rules")]
    [Tooltip("Random wait before the hold signal (seconds).")]
    [SerializeField] private Vector2 _waitTime = new Vector2(0.8f, 2f);
    [Tooltip("Random hold time before the release signal (seconds).")]
    [SerializeField] private Vector2 _holdTime = new Vector2(1f, 2.5f);
    [Tooltip("Time to react to each signal (seconds).")]
    [SerializeField] private float _reactionTime = 0.8f;
 
    private enum Phase { Wait, Press, Hold, Release, Mistake, Good }
 
    private Phase _phase;
    private float _phaseStart;
    private float _phaseLength;
    private int _round;
 
    protected override void OnBegin()
    {
        _round = 0;
        Begin(Phase.Wait);
    }
 
    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return;
        if (kb[_cancelKey].wasPressedThisFrame) { Cancel(); return; }
 
        bool down = kb[_holdKey].isPressed;
        float t = Time.time - _phaseStart;
 
        switch (_phase)
        {
            case Phase.Wait:
                if (kb[_holdKey].wasPressedThisFrame) Mistake("Too early!");
                else if (t >= _phaseLength) Begin(Phase.Press);
                break;
 
            case Phase.Press:
                if (down) Begin(Phase.Hold);
                else if (t >= _reactionTime) Mistake("Too slow!");
                break;
 
            case Phase.Hold:
                if (!down) Mistake("Let go too early!");
                else if (t >= _phaseLength) Begin(Phase.Release);
                break;
 
            case Phase.Release:
                if (!down)
                {
                    _round++;
                    if (_round >= Difficulty) { Succeed(); return; }
                    Begin(Phase.Good);
                }
                else if (t >= _reactionTime) Mistake("Let go too late!");
                break;
 
            case Phase.Mistake:
            case Phase.Good:
                if (t >= 1f && !down) Begin(Phase.Wait);
                break;
        }
    }
 
    private void Mistake(string message)
    {
        Begin(Phase.Mistake);
        Show(message, _mistakeColor);
    }
 
    private void Begin(Phase phase)
    {
        _phase = phase;
        _phaseStart = Time.time;
        _phaseLength = phase == Phase.Wait ? Random.Range(_waitTime.x, _waitTime.y)
                     : phase == Phase.Hold ? Random.Range(_holdTime.x, _holdTime.y)
                     : 0f;
 
        switch (phase)
        {
            case Phase.Wait:    Show("Wait for the signal...", _waitColor); break;
            case Phase.Press:   Show($"HOLD [{_holdKey}]!", _holdColor); break;
            case Phase.Hold:    Show("Keep holding...", _holdColor); break;
            case Phase.Release: Show("RELEASE!", _releaseColor); break;
            case Phase.Good:    Show("Good!", _releaseColor); break;
        }
    }
 
    private void Show(string text, Color lamp)
    {
        if (_lamp != null) _lamp.color = lamp;
        if (_label != null)
            _label.text = $"{text}\n<size=70%>Round {Mathf.Min(_round + 1, Difficulty)}/{Difficulty}   [{_cancelKey}] cancel</size>";
    }
}
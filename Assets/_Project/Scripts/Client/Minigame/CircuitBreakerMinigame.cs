using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
 
public sealed class CircuitBreakerMinigame : MinigameBase
{
    [Header("Input")]
    [SerializeField] private Key _cancelKey = Key.Escape;
 
    [Header("UI")]
    [SerializeField] private TMP_Text _label;
 
    [Header("Timing")]
    [Tooltip("Seconds before the first breaker flips.")]
    [SerializeField, Min(0f)] private float _startDelay = 0.8f;
 
    [Tooltip("Seconds between two breakers flipping.")]
    [SerializeField, Min(0.1f)] private float _flipInterval = 0.6f;
 
    [Header("Audio (optional)")]
    [SerializeField] private AudioSource _audio;
    [SerializeField] private AudioClip _flipClip;
 
    private BreakerSwitch[] _switches;
    private readonly List<int> _sequence = new List<int>();
    private readonly List<int> _pool = new List<int>();
    private int _shown;     
    private int _next;      
    private float _nextFlip;
 
 
    private bool Showing => _shown < _sequence.Count;
 
    private void Awake()
    {
        _switches = GetComponentsInChildren<BreakerSwitch>(true);
        for (int i = 0; i < _switches.Length; i++)
        {
            int index = i;
            if (_switches[i].Button != null) _switches[i].Button.onClick.AddListener(() => Click(index));
        }
    }
 
    protected override void OnBegin()
    {
        foreach (BreakerSwitch s in _switches) s.Set(true);
 
        _pool.Clear();
        for (int i = 0; i < _switches.Length; i++) _pool.Add(i);
        _sequence.Clear();
        int count = Mathf.Min(Difficulty, _switches.Length);
        for (int i = 0; i < count; i++)
        {
            int pick = Random.Range(0, _pool.Count);
            _sequence.Add(_pool[pick]);
            _pool.RemoveAt(pick);
        }
 
        _shown = 0;
        _next = 0;
        _nextFlip = Time.time + _startDelay;
        SetLabel("Watch the breakers...");
    }
 
    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null && kb[_cancelKey].wasPressedThisFrame) { Cancel(); return; }
 
        if (!Showing || Time.time < _nextFlip) return;
 
        _switches[_sequence[_shown]].Set(false);
        if (_audio != null && _flipClip != null) _audio.PlayOneShot(_flipClip);
 
        _shown++;
        _nextFlip = Time.time + _flipInterval;
        if (!Showing) SetLabel("Switch them back on in the same order");
    }
 
    private void Click(int index)
    {
        if (Showing || _switches[index].IsOn) return;
 
        if (index != _sequence[_next])
        {
            Fail();   
            return;
        }
 
        _switches[index].Set(true);
        if (_audio != null && _flipClip != null) _audio.PlayOneShot(_flipClip);
 
        _next++;
        if (_next >= _sequence.Count) Succeed();
    }
 
    private void SetLabel(string text)
    {
        if (_label != null) _label.text = text;
    }
}
 
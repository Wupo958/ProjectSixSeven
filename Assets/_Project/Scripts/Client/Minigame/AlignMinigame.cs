using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
 
public sealed class AlignMinigame : MinigameBase
{
    [Header("Input")]
    [SerializeField] private Key _pressKey = Key.Space;
    [SerializeField] private Key _cancelKey = Key.Escape;
 
    [Header("UI")]
    [SerializeField] private TMP_Text _label;
    [Tooltip("Square area the dot drifts in.")]
    [SerializeField] private RectTransform _area;
    [SerializeField] private RectTransform _target;
    [SerializeField] private RectTransform _dot;
    [SerializeField] private Image _dotImage;
    [SerializeField] private Color _outsideColor = new Color(1f, 0.35f, 0.3f);
    [SerializeField] private Color _insideColor = new Color(0.3f, 0.9f, 0.4f);
 
    [Header("Rules")]
    [Tooltip("The dot passes through the middle once every this many seconds.")]
    [SerializeField, Min(0.5f)] private float _alignEvery = 2.5f;
    [Tooltip("How fast the drift direction wanders.")]
    [SerializeField] private float _driftSpeed = 0.5f;
    [Tooltip("Target radius as a share of the area's half-size.")]
    [SerializeField, Range(0.05f, 0.6f)] private float _targetSize = 0.2f;
 
    private float _seedX;
    private float _seedY;
    private float _time;
    private float _cycle;
    private int _hits;
    private bool _inside;
 
    protected override void OnBegin()
    {
        _hits = 0;
        Reseed();
 
        if (_target != null && _area != null)
        {
            float diameter = _area.rect.width * _targetSize;
            _target.sizeDelta = new Vector2(diameter, diameter);
        }
 
        Refresh();
    }
 
    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return;
        if (kb[_cancelKey].wasPressedThisFrame) { Cancel(); return; }
 
        _time += Time.deltaTime * _driftSpeed;
        _cycle += Time.deltaTime;
 
        Vector2 direction = new Vector2(Mathf.PerlinNoise(_seedX, _time) - 0.5f,
                                        Mathf.PerlinNoise(_seedY, _time) - 0.5f);
        if (direction.sqrMagnitude < 0.0001f) direction = Vector2.right;
        float distance = Mathf.Abs(Mathf.Sin(Mathf.PI * _cycle / _alignEvery));
        Vector2 offset = direction.normalized * distance;
        _inside = distance <= _targetSize;
 
        if (_dot != null && _area != null)
            _dot.anchoredPosition = offset * (_area.rect.width * 0.5f - _dot.rect.width * 0.5f);
        if (_dotImage != null) _dotImage.color = _inside ? _insideColor : _outsideColor;
 
        if (kb[_pressKey].wasPressedThisFrame)
        {
            if (_inside)
            {
                _hits++;
                if (_hits >= Difficulty) { Succeed(); return; }
                Reseed();   
            }
            else
            {
                _hits = Mathf.Max(0, _hits - 1);
            }
            Refresh();
        }
    }
 
    private void Reseed()
    {
        _seedX = Random.Range(0f, 100f);
        _seedY = Random.Range(100f, 200f);
        _time = Random.Range(0f, 10f);
        _cycle = _alignEvery * 0.25f;   
    }
 
    private void Refresh()
    {
        if (_label != null)
            _label.text = $"Press [{_pressKey}] when the dot is in the circle\n" +
                          $"<size=70%>{_hits}/{Difficulty}   [{_cancelKey}] cancel</size>";
    }
}
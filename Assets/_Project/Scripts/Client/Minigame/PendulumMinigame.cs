using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
 
public sealed class PendulumMinigame : MinigameBase
{
    [Header("Input")]
    [SerializeField] private Key _tapKey = Key.Space;
    [SerializeField] private Key _cancelKey = Key.Escape;
 
    [Header("UI")]
    [SerializeField] private TMP_Text _label;
    [Tooltip("The bar the marker swings along.")]
    [SerializeField] private RectTransform _track;
    [SerializeField] private RectTransform _zone;
    [SerializeField] private RectTransform _marker;
    [SerializeField] private Image _markerImage;
    [SerializeField] private Color _markerColor = Color.white;
    [SerializeField] private Color _hitColor = new Color(0.3f, 0.9f, 0.4f);
    [SerializeField] private Color _missColor = new Color(1f, 0.3f, 0.3f);
 
    [Header("Rules")]
    [Tooltip("Full swings (left-right-left) per second.")]
    [SerializeField] private float _swingsPerSecond = 0.5f;
    [Tooltip("Width of the middle zone as a share of the bar.")]
    [SerializeField, Range(0.05f, 0.6f)] private float _zoneWidth = 0.3f;
 
    private float _phase;
    private int _hits;
    private int _lastScoredPass = -1;
    private float _flash;
    private Color _flashColor;
 
    protected override void OnBegin()
    {
        _phase = 0f;
        _hits = 0;
        _lastScoredPass = -1;
        _flash = 0f;
 
        if (_zone != null && _track != null)
            _zone.sizeDelta = new Vector2(_track.rect.width * _zoneWidth, _zone.sizeDelta.y);
 
        Refresh();
    }
 
    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return;
        if (kb[_cancelKey].wasPressedThisFrame) { Cancel(); return; }
 
        _phase += Time.deltaTime * _swingsPerSecond * Mathf.PI * 2f;
        float position = Mathf.Sin(_phase);                     
        int pass = Mathf.FloorToInt(_phase / Mathf.PI + 0.5f);    
 
        if (_marker != null && _track != null)
        {
            float half = (_track.rect.width - _marker.rect.width) * 0.5f;
            _marker.anchoredPosition = new Vector2(position * half, _marker.anchoredPosition.y);
        }
 
        if (kb[_tapKey].wasPressedThisFrame)
        {
            bool inZone = Mathf.Abs(position) <= _zoneWidth;  
            if (inZone && pass != _lastScoredPass)
            {
                _lastScoredPass = pass;
                _hits++;
                Flash(_hitColor);
                if (_hits >= Difficulty) { Succeed(); return; }
            }
            else
            {
                _hits = Mathf.Max(0, _hits - 1);
                Flash(_missColor);
            }
            Refresh();
        }
 
        _flash = Mathf.Max(0f, _flash - Time.deltaTime * 4f);
        if (_markerImage != null) _markerImage.color = Color.Lerp(_markerColor, _flashColor, _flash);
    }
 
    private void Flash(Color color)
    {
        _flash = 1f;
        _flashColor = color;
    }
 
    private void Refresh()
    {
        if (_label != null)
            _label.text = $"Tap [{_tapKey}] when the marker is in the middle\n" +
                          $"<size=70%>{_hits}/{Difficulty}   [{_cancelKey}] cancel</size>";
    }
}
 
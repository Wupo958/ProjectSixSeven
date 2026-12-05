using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
 
public sealed class ProgressMinigame : MinigameBase
{
    [Header("Input")]
    [SerializeField] private Key _cancelKey = Key.Escape;
 
    [Header("UI")]
    [SerializeField] private TMP_Text _label;
    [Tooltip("Image Type Filled, Fill Method Radial 360.")]
    [SerializeField] private Image _circle;
    [Tooltip("Shown in the label, e.g. \"Reloading\".")]
    [SerializeField] private string _action = "Reloading";
 
    private float _duration;
    private float _elapsed;
    private int _shownPercent = -1;
 
    protected override void OnBegin()
    {
        _duration = Difficulty / 10f;
        _elapsed = 0f;
        _shownPercent = -1;
        Refresh();
    }
 
    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current[_cancelKey].wasPressedThisFrame)
        {
            Cancel();
            return;
        }
 
        _elapsed += Time.deltaTime;
        Refresh();
        if (_elapsed >= _duration) Succeed();
    }
 
    private void Refresh()
    {
        float fraction = Mathf.Clamp01(_elapsed / Mathf.Max(0.01f, _duration));
        if (_circle != null) _circle.fillAmount = fraction;
 
        int percent = Mathf.FloorToInt(fraction * 100f);
        if (_label == null || percent == _shownPercent) return;
        _shownPercent = percent;
        _label.text = $"{_action}... {percent}%\n<size=70%>[{_cancelKey}] cancel</size>";
    }
}
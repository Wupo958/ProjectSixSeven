using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class HoldMinigame : MinigameBase
{
    [Header("UI")]
    [SerializeField] private TMP_Text _label;
    [SerializeField] private Slider _progressBar;
 
    [Tooltip("Shown in the label: \"Hold [Space] to <action>\".")]
    [SerializeField] private string _action = "pour fuel";
 
    [Header("Rules")]
    [Tooltip("Progress lost per second while not holding (0 = it just pauses). 1 = a full bar per second.")]
    [SerializeField, Min(0f)] private float _drainPerSecond = 0f;

    [Tooltip("Letting go before the bar is full fails the minigame (e.g. a valve blasting steam). Off: letting go just pauses or drains.")]
    [SerializeField] private bool _failOnRelease = false;
 
    private float _progress; // 0..1
    private int _shownPercent = -1;
 
    protected override void OnBegin()
    {
        _progress = 0f;
        _shownPercent = -1;
        Refresh();
    }
 
    private void Update()
    {
        if (GameInput.Get("Pause").WasPressedThisFrame())
        {
            Cancel();
            return;
        }
 
        if (GameInput.Get("MinigameAction").IsPressed())
            _progress += Time.deltaTime / Difficulty;
        else if (_failOnRelease && _progress > 0f)
        {
            Fail();
            return;
        }
        else
            _progress -= _drainPerSecond * Time.deltaTime;
 
        _progress = Mathf.Clamp01(_progress);
        Refresh();
 
        if (_progress >= 1f) Succeed();
    }
 
    private void Refresh()
    {
        if (_progressBar != null) _progressBar.value = _progress;
 
        int percent = Mathf.FloorToInt(_progress * 100f);
        if (_label == null || percent == _shownPercent) return;
 
        _shownPercent = percent;
        _label.text = "Hold " + GameInput.KeyLabel("MinigameAction") + " to " + _action + "   " + percent + "%\n<size=70%>" + GameInput.KeyLabel("Pause") + " cancel</size>";
    }
}
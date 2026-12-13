using System;
using UnityEngine;
 
public enum MinigameType
{
    Mash = 0,
    Driving = 1,
    Refuel = 2,
    Maintenance = 3,
    Rhythm = 4,
    TimingHold = 5,
    Pendulum = 6,
    Align = 7,
    Reload = 8,
    Valve = 9,
    Current = 10,
    CircuitBreaker = 11,
    Wires = 12,
}
 
public abstract class MinigameBase : MonoBehaviour
{
    [SerializeField] private MinigameType _type;
    public MinigameType Type => _type;

    [Tooltip("Frees the cursor while this minigame runs. Only tick it for minigames you click or drag in.")]
    [SerializeField] private bool _usesMouse = false;
    public bool UsesMouse => _usesMouse;
 
    private Action _onSuccess;
    private Action _onCancel;
    private Action _onFail;
 
    protected int Difficulty { get; private set; }
 
    public void Begin(int difficulty, Action onSuccess, Action onCancel, Action onFail = null)
    {
        Difficulty = Mathf.Max(1, difficulty);
        _onSuccess = onSuccess;
        _onCancel = onCancel;
        _onFail = onFail;
 
        gameObject.SetActive(true);
        AudioManager.Play2D(Sfx.MinigameStart);
        OnBegin();
    }
 
    protected abstract void OnBegin();
 
    protected void Succeed()
    {
        Action cb = _onSuccess;
        Close();
        cb?.Invoke();
        AudioManager.Play2D(Sfx.MinigameSuccess);
    }
 
    protected void Cancel()
    {
        Action cb = _onCancel;
        Close();
        cb?.Invoke();
    }

    protected void Fail()
    {
        Action cb = _onFail;
        Close();
        cb?.Invoke();
        AudioManager.Play2D(Sfx.MinigameFail);
    }
 
    private void Close()
    {
        _onSuccess = null;
        _onCancel = null;
        _onFail = null;
        gameObject.SetActive(false);
    }

    public void Abort() => Cancel();
}

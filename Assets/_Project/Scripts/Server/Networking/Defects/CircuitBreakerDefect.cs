using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
 
public sealed class CircuitBreakerDefect : Defect
{
    [Header("Power cut (active effect)")]
    [Tooltip("Lights that go out while this is active. Empty = every Light in this wagon half " +
             "(except effect lights such as fire or explosions).")]
    [SerializeField] private Light[] _lights = new Light[0];
 
    [Tooltip("Every machine, when the power goes out (e.g. switch off control systems).")]
    [SerializeField] private UnityEvent _onPowerLost;
 
    [Tooltip("Every machine, when the power is back.")]
    [SerializeField] private UnityEvent _onPowerRestored;
 
    [Header("Failure")]
    [Tooltip("Most breakers that can flip. Keep it at or below the minigame's number of switches.")]
    [SerializeField, Min(1)] private int _maxBreakers = 10;
 
    private int _extraBreakers;   

    protected override Sfx ActivatedSound => Sfx.PowerDown;
 
    private void Reset() => SetDefaults("Circuit Breaker", MinigameType.CircuitBreaker, 3);
 
    protected override string ActionVerb => "Reset";
 
    protected override int CurrentDifficulty => Mathf.Min(_maxBreakers, base.CurrentDifficulty + _extraBreakers);
 
    // ----- active: power cut ----------------------------------------------------------
 
    protected override void OnActivated()
    {
        _onPowerLost?.Invoke();
        RefreshLights();
    }
 
    protected override void OnRepaired()
    {
        _extraBreakers = 0;
        _onPowerRestored?.Invoke();
        RefreshLights();
    }
 
    private void RefreshLights()
    {
        Wagonhalf half = GetComponentInParent<Wagonhalf>();
        if (half == null) return;
 
        CircuitBreakerDefect[] boxes = half.GetComponentsInChildren<CircuitBreakerDefect>(true);
 
        foreach (CircuitBreakerDefect box in boxes)
            foreach (Light light in box.LightsIn(half)) light.enabled = true;
 
        foreach (CircuitBreakerDefect box in boxes)
        {
            if (!box.IsBroken) continue;
            foreach (Light light in box.LightsIn(half)) light.enabled = false;
        }
    }
 
    private IEnumerable<Light> LightsIn(Wagonhalf half)
    {
        if (_lights.Length > 0)
        {
            foreach (Light light in _lights)
                if (light != null) yield return light;
            yield break;
        }
 
        foreach (Light light in half.GetComponentsInChildren<Light>(true))
        {
            bool effect = light.GetComponent<SimpleFire>() != null || light.GetComponent<SimpleExplosion>() != null;
            if (!effect) yield return light;
        }
    }
 
    // ----- failure: one more breaker next time ---------------------------------------------
 
    public override void OnFailedServer()
    {
        int next = Mathf.Min(_extraBreakers + 1, Mathf.Max(0, _maxBreakers - base.CurrentDifficulty));
        SendStationEvent(next); 
    }
 
    public override void OnStationEvent(int code) => _extraBreakers = code;
}
 
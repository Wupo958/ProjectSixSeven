using UnityEngine;
using UnityEngine.UI;
 
public sealed class BreakerSwitch : MonoBehaviour
{
    [SerializeField] private Button _button;
 
    [Tooltip("Pivot at its bottom centre; it's flipped upside down when the switch is off.")]
    [SerializeField] private RectTransform _handle;
 
    [SerializeField] private Image _lamp;
    [SerializeField] private Color _lampOn = new Color(0.45f, 1f, 0.45f);
    [SerializeField] private Color _lampOff = new Color(0.2f, 0.2f, 0.2f);
 
    public Button Button => _button;
    public bool IsOn { get; private set; }
 
    public void Set(bool on)
    {
        IsOn = on;
        if (_handle != null) _handle.localScale = new Vector3(1f, on ? 1f : -1f, 1f);
        if (_lamp != null) _lamp.color = on ? _lampOn : _lampOff;
    }
}
 
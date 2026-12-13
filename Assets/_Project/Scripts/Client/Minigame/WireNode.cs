using UnityEngine;
 
public sealed class WireNode : MonoBehaviour
{
    public bool IsLeft { get; private set; }
    public int ColorIndex { get; private set; }
    public bool Connected { get; set; }
 
    public void Setup(bool isLeft, int colorIndex)
    {
        IsLeft = isLeft;
        ColorIndex = colorIndex;
        Connected = false;
        Highlight(false);
    }
 
    public void Highlight(bool on) => transform.localScale = Vector3.one * (on ? 1.3f : 1f);
 
    public bool Contains(Vector2 screenPoint, Camera canvasCamera) =>
        RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, screenPoint, canvasCamera);
}
 
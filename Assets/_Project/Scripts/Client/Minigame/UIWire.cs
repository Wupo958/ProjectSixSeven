using UnityEngine;
using UnityEngine.UI;
 
[RequireComponent(typeof(CanvasRenderer))]
public sealed class UIWire : MaskableGraphic
{
    [SerializeField, Min(1f)] private float _thickness = 8f;
    [SerializeField, Range(4, 64)] private int _segments = 24;
 
    private Vector2 _from;
    private Vector2 _to;
    private float _arc;
 
    public float Thickness
    {
        get => _thickness;
        set { _thickness = Mathf.Max(1f, value); SetVerticesDirty(); }
    }
 
    public void SetPoints(Vector2 from, Vector2 to, float arc)
    {
        _from = from;
        _to = to;
        _arc = arc;
        SetVerticesDirty();
    }
 
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if ((_to - _from).sqrMagnitude < 0.01f) return;
 
        Vector2 c1 = _from + Vector2.up * _arc;
        Vector2 c2 = _to + Vector2.up * _arc;
        float half = _thickness * 0.5f;
        Color32 tint = color;
 
        for (int i = 0; i <= _segments; i++)
        {
            float t = i / (float)_segments;
            Vector2 point = Point(_from, c1, c2, _to, t);
 
            Vector2 direction = Tangent(_from, c1, c2, _to, t);
            if (direction.sqrMagnitude < 1e-6f) direction = _to - _from;
            direction.Normalize();
            Vector2 side = new Vector2(-direction.y, direction.x) * half;
 
            vh.AddVert(point - side, tint, Vector4.zero);
            vh.AddVert(point + side, tint, Vector4.zero);
 
            if (i == 0) continue;
            int k = i * 2;
            vh.AddTriangle(k - 2, k - 1, k + 1);
            vh.AddTriangle(k - 2, k + 1, k);
        }
    }
 
    private static Vector2 Point(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
    {
        float u = 1f - t;
        return u * u * u * p0 + 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t * p3;
    }
 
    private static Vector2 Tangent(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
    {
        float u = 1f - t;
        return 3f * u * u * (p1 - p0) + 6f * u * t * (p2 - p1) + 3f * t * t * (p3 - p2);
    }
}
 
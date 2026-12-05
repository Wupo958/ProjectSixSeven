using System.Collections.Generic;
using UnityEngine;
 
public sealed class SimpleFire : MonoBehaviour
{
    [Header("Shape")]
    [Tooltip("Width of the fire at its base, in metres.")]
    [SerializeField, Min(0.05f)] private float _size = 0.5f;
 
    [Tooltip("How high the flames rise, in metres.")]
    [SerializeField, Min(0.05f)] private float _height = 1f;
 
    [SerializeField, Range(3, 20)] private int _puffs = 8;
 
    [Tooltip("Seconds one puff lives from base to top.")]
    [SerializeField, Min(0.1f)] private float _puffLifetime = 0.8f;
 
    [Header("Colours")]
    [SerializeField] private Color _hotColor = new Color(1f, 0.85f, 0.3f);
    [SerializeField] private Color _coolColor = new Color(0.8f, 0.15f, 0.02f);
 
    [Tooltip("Glow strength. Depends on your post-processing (Bloom).")]
    [SerializeField, Min(0f)] private float _glow = 3f;
 
    [Header("Light")]
    [SerializeField, Min(0f)] private float _lightIntensity = 3f;
    [SerializeField, Min(0f)] private float _lightRange = 4f;
 
    private Transform[] _puffTransforms;
    private Material[] _puffMaterials;
    private Vector3[] _puffStarts;
    private float[] _puffAges;
    private Light _light;
    private float _noiseSeed;
 
    private void Awake()
    {
        _puffTransforms = new Transform[_puffs];
        _puffMaterials = new Material[_puffs];
        _puffStarts = new Vector3[_puffs];
        _puffAges = new float[_puffs];
 
        for (int i = 0; i < _puffs; i++)
        {
            GameObject puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            puff.name = "Flame";
            Destroy(puff.GetComponent<Collider>());
 
            Renderer puffRenderer = puff.GetComponent<Renderer>();
            puffRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _puffMaterials[i] = puffRenderer.material;  
            _puffMaterials[i].EnableKeyword("_EMISSION");
 
            puff.transform.SetParent(transform, false);
            _puffTransforms[i] = puff.transform;
 
            _puffAges[i] = _puffLifetime * i / _puffs;
            _puffStarts[i] = RandomBase();
        }
 
        _light = gameObject.AddComponent<Light>();
        _light.type = LightType.Point;
        _light.color = Color.Lerp(_hotColor, _coolColor, 0.5f);
        _light.range = _lightRange;
        _light.shadows = LightShadows.None;
 
        _noiseSeed = Random.value * 100f;
    }
 
    private Vector3 RandomBase()
    {
        Vector2 offset = Random.insideUnitCircle * (_size * 0.35f);
        return new Vector3(offset.x, 0f, offset.y);
    }
 
    private void Update()
    {
        float dt = Time.deltaTime;
 
        for (int i = 0; i < _puffTransforms.Length; i++)
        {
            _puffAges[i] += dt;
            if (_puffAges[i] >= _puffLifetime)
            {
                _puffAges[i] -= _puffLifetime;
                _puffStarts[i] = RandomBase();
            }
 
            float t = _puffAges[i] / _puffLifetime;  
 
            Vector3 position = _puffStarts[i] * (1f - t * 0.7f);
            position.y = t * _height;
            _puffTransforms[i].localPosition = position;
 
            float scale = _size * Mathf.Min(1f, t * 5f) * (1f - t);
            _puffTransforms[i].localScale = Vector3.one * scale;
 
            Color color = Color.Lerp(_hotColor, _coolColor, t);
            _puffMaterials[i].color = color;
            _puffMaterials[i].SetColor("_EmissionColor", color * (_glow * (1f - t * 0.6f)));
        }
 
        float noise = Mathf.PerlinNoise(_noiseSeed, Time.time * 8f);
        _light.intensity = _lightIntensity * (0.7f + 0.6f * noise);
    }
 
    private void OnDestroy()
    {
        if (_puffMaterials == null) return;
        foreach (Material material in _puffMaterials) if (material != null) Destroy(material);
    }
}
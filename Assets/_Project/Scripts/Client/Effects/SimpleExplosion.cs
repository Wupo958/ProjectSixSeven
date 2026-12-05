using System.Collections.Generic;
using UnityEngine;
 
public sealed class SimpleExplosion : MonoBehaviour
{
    [Header("Size and timing")]
    [Tooltip("Roughly how far the fireball reaches, in metres. Match the ammo's Explosion Radius.")]
    [SerializeField, Min(0.1f)] private float _radius = 5f;
 
    [Tooltip("Seconds until everything is gone.")]
    [SerializeField, Min(0.1f)] private float _duration = 0.8f;
 
    [Header("Fireball")]
    [SerializeField, Range(1, 12)] private int _puffs = 6;
    [SerializeField] private Color _hotColor = new Color(1f, 0.9f, 0.5f);
    [SerializeField] private Color _fireColor = new Color(1f, 0.35f, 0.05f);
    [SerializeField] private Color _smokeColor = new Color(0.15f, 0.15f, 0.15f);
 
    [Tooltip("Glow strength at the start. Fades out over the explosion.")]
    [SerializeField, Min(0f)] private float _glow = 4f;
 
    [Header("Light flash")]
    [SerializeField, Min(0f)] private float _lightIntensity = 8f;
 
    [Header("Debris")]
    [SerializeField, Range(0, 30)] private int _debris = 10;
    [SerializeField, Min(0.01f)] private float _debrisSize = 0.15f;
 
    [Header("Sound (optional)")]
    [SerializeField] private AudioClip _sound;
 
    private const float Gravity = 9.81f;
 
    private Transform[] _puffTransforms;
    private Material[] _puffMaterials;
    private float[] _puffSizes;
    private float[] _puffDelays;
 
    private Transform[] _debrisTransforms;
    private Vector3[] _debrisVelocities;
    private Vector3[] _debrisSpins;
    private float[] _debrisSizes;
 
    private readonly List<Material> _materials = new List<Material>();  
 
    private Light _light;
    private float _age;
 
    private void Awake()
    {
        CreatePuffs();
        CreateDebris();
        CreateLight();
 
        if (_sound != null) AudioSource.PlayClipAtPoint(_sound, transform.position);
    }
 
    private void CreatePuffs()
    {
        _puffTransforms = new Transform[_puffs];
        _puffMaterials = new Material[_puffs];
        _puffSizes = new float[_puffs];
        _puffDelays = new float[_puffs];
 
        for (int i = 0; i < _puffs; i++)
        {
            Vector3 offset = i == 0 ? Vector3.zero : Random.insideUnitSphere * (_radius * 0.4f);
            offset.y = Mathf.Abs(offset.y);
 
            Transform puff = CreateShape(PrimitiveType.Sphere, "Puff", offset, out Material material);
            material.EnableKeyword("_EMISSION");
 
            _puffTransforms[i] = puff;
            _puffMaterials[i] = material;
            _puffSizes[i] = _radius * (i == 0 ? 1.2f : Random.Range(0.6f, 1f));
            _puffDelays[i] = i == 0 ? 0f : Random.Range(0f, 0.12f);
        }
    }
 
    private void CreateDebris()
    {
        _debrisTransforms = new Transform[_debris];
        _debrisVelocities = new Vector3[_debris];
        _debrisSpins = new Vector3[_debris];
        _debrisSizes = new float[_debris];
 
        for (int i = 0; i < _debris; i++)
        {
            Transform chunk = CreateShape(PrimitiveType.Cube, "Debris", Vector3.zero, out Material material);
            material.color = _smokeColor;
 
            Vector3 dir = Random.onUnitSphere;
            dir.y = Mathf.Abs(dir.y) + 0.3f;
 
            _debrisTransforms[i] = chunk;
            _debrisVelocities[i] = dir.normalized * (_radius * Random.Range(1.5f, 3f));
            _debrisSpins[i] = Random.insideUnitSphere * 720f;
            _debrisSizes[i] = _debrisSize * Random.Range(0.6f, 1.4f);
        }
    }
 
    private void CreateLight()
    {
        _light = gameObject.AddComponent<Light>();
        _light.type = LightType.Point;
        _light.color = _fireColor;
        _light.range = _radius * 3f;
        _light.intensity = _lightIntensity;
    }
 
    private Transform CreateShape(PrimitiveType type, string shapeName, Vector3 localPosition, out Material material)
    {
        GameObject shape = GameObject.CreatePrimitive(type);
        shape.name = shapeName;
        Destroy(shape.GetComponent<Collider>());
 
        Renderer shapeRenderer = shape.GetComponent<Renderer>();
        shapeRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        material = shapeRenderer.material;  
        _materials.Add(material);
 
        shape.transform.SetParent(transform, false);
        shape.transform.localPosition = localPosition;
        shape.transform.localScale = Vector3.zero;
        return shape.transform;
    }
 
    private void Update()
    {
        float dt = Time.deltaTime;
        _age += dt;
 
        if (_age >= _duration)
        {
            Destroy(gameObject);
            return;
        }
 
        UpdatePuffs();
        UpdateDebris(dt);
 
        _light.intensity = _lightIntensity * Mathf.Clamp01(1f - _age / (_duration * 0.33f));
    }
 
    private void UpdatePuffs()
    {
        for (int i = 0; i < _puffTransforms.Length; i++)
        {
            float life = _duration - _puffDelays[i];
            float t = Mathf.Clamp01((_age - _puffDelays[i]) / life);  
 
            float size = t < 0.2f
                ? 1f - (1f - t / 0.2f) * (1f - t / 0.2f)
                : 1f - Mathf.SmoothStep(0f, 1f, (t - 0.2f) / 0.8f);
            _puffTransforms[i].localScale = Vector3.one * (_puffSizes[i] * size);
 
            Color color = t < 0.3f
                ? Color.Lerp(_hotColor, _fireColor, t / 0.3f)
                : Color.Lerp(_fireColor, _smokeColor, (t - 0.3f) / 0.7f);
 
            Material material = _puffMaterials[i];
            material.color = color;
            material.SetColor("_EmissionColor", color * (_glow * (1f - t)));
        }
    }
 
    private void UpdateDebris(float dt)
    {
        float scale = Mathf.Clamp01((1f - _age / _duration) / 0.3f);
 
        for (int i = 0; i < _debrisTransforms.Length; i++)
        {
            _debrisVelocities[i].y -= Gravity * dt;
 
            Transform chunk = _debrisTransforms[i];
            chunk.localPosition += _debrisVelocities[i] * dt;
            chunk.localRotation *= Quaternion.Euler(_debrisSpins[i] * dt);
            chunk.localScale = Vector3.one * (_debrisSizes[i] * scale);
        }
    }
 
    private void OnDestroy()
    {
        foreach (Material material in _materials) if (material != null) Destroy(material);
    }
}
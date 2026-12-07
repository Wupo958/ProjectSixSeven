using UnityEngine;
 
public sealed class CannonWeapon : WeaponBase
{
    [Tooltip("How fast the view zooms in and out.")]
    [SerializeField] private float _zoomLerp = 8f;
 
    private Camera _gunnerCamera;
    private float _baseFov;
    private float _zoomT;

    private int _hudDegrees = int.MinValue;
    private string _hudText;
 
    //weaponStation hands us the camera it moved onto the gun
    public void AttachCamera(Camera cam)
    {
        _gunnerCamera = cam;
        if (cam != null) _baseFov = cam.fieldOfView;
        _zoomT = 0f;
    }
 
    public void DetachCamera()
    {
        if (_gunnerCamera != null) _gunnerCamera.fieldOfView = _baseFov;
        _gunnerCamera = null;
    }
 
    protected override void HandleGunnerInput(float dt)
    {
        Vector2 aimInput = GameInput.Get("Move").ReadValue<Vector2>();
        Pitch = ClampPitch(Pitch + aimInput.y * PitchSpeed * dt);
        Yaw = ClampYaw(Yaw + aimInput.x * YawSpeed * dt);

        if (GameInput.Get("CannonFire").WasPressedThisFrame())
        {
            TryFire();
        }
 
        UpdateZoom(dt);
    }
 
    private void UpdateZoom(float dt)
    {
        if (_gunnerCamera == null) return;
 
        bool zooming = GameInput.Get("Aim").IsPressed();
        _zoomT = Mathf.Lerp(_zoomT, zooming ? 1f : 0f, 1f - Mathf.Exp(-_zoomLerp * dt));
 
        //200% zoom means half the field of view
        float factor = Mathf.Max(1f, _definition.MaxZoomPercent / 100f);
        _gunnerCamera.fieldOfView = Mathf.Lerp(_baseFov, _baseFov / factor, _zoomT);
    }

    public override string HudReadout
    {
        get
        {
            int degrees = Mathf.RoundToInt(Pitch);
            if (degrees != _hudDegrees)
            {
                _hudDegrees = degrees;
                _hudText = $"Elevation {degrees}°";
            }
            return _hudText;
        }
    }
}

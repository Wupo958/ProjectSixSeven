using System.Collections;
using ProjectSixSeven.Shared;
using Unity.Netcode;
using UnityEngine;
 
[RequireComponent(typeof(CharacterController))]
public sealed class PlayerCarriageAttachment : NetworkBehaviour
{
    [Tooltip("How hard remote copies are pulled toward their networked pose. Higher is snappier.")]
    [SerializeField] private float remoteSmoothing = 15f;
 
    private readonly NetworkVariable<Vector3> _localPosition =
        new NetworkVariable<Vector3>(Vector3.zero,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
 
    private readonly NetworkVariable<float> _localYaw = new NetworkVariable<float>(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
 
    private readonly NetworkVariable<int> _carIndex = new NetworkVariable<int>(-1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
 
    private CharacterController _controller;
    private Transform _carriage;
    private Vector3 _lastCarriagePos;
    private Quaternion _lastCarriageRot;
    private bool _riding;
    private Vector3 _smoothLocal;
    private float _smoothYaw;
    private bool _hasSmooth;
 
    public bool IsRiding => _riding;
 
    public int CarIndex => _carIndex.Value;
 
    public Transform Seat { get; set; }
 
    public Vector3 PublishedLocalPosition => _localPosition.Value;
 
    private void Awake()
    {
        _controller = GetComponent<CharacterController>();
    }
 
    public override void OnNetworkSpawn()
    {
        if (IsOwner)
        {
            StartCoroutine(BoardWhenReady());
        }
    }
 
    private IEnumerator BoardWhenReady()
    {
        while (TrainHealth.Instance == null || !TrainHealth.Instance.IsBuilt)
        {
            yield return null;
        }
        yield return null;
 
        _carIndex.Value = -1;
        _carriage = TrainHealth.Instance.CarryReference;
        Transform anchor = TrainHealth.Instance.GetSpawnAnchor(OwnerClientId);
 
        bool wasEnabled = _controller.enabled;
        _controller.enabled = false;
        transform.SetPositionAndRotation(anchor.position, anchor.rotation);
        _controller.enabled = wasEnabled;
 
        _lastCarriagePos = _carriage.position;
        _lastCarriageRot = _carriage.rotation;
        _riding = true;
    }
 
    private void LateUpdate()
    {
        if (TrainHealth.Instance == null || TrainHealth.Instance.CarryReference == null) return;
 
        Transform current = ResolveCar(_carIndex.Value);
        if (current != _carriage) SwitchCarriage(current);
 
        if (IsOwner)
        {
            if (Seat != null)
            {
                bool wasEnabled = _controller.enabled;
                _controller.enabled = false;
                transform.SetPositionAndRotation(Seat.position, Seat.rotation);
                _controller.enabled = wasEnabled;
                _lastCarriagePos = _carriage.position;
                _lastCarriageRot = _carriage.rotation;
            } else if (_riding) {
                CarryWithCarriage();  
            }
 
            UpdateRiddenCar();
            current = ResolveCar(_carIndex.Value);
            if (current != _carriage) SwitchCarriage(current);
 
            PublishLocalPose();
        }
        else
        {
            ApplyRemotePose();
        }
    }
 
    // ----- which car do we ride? -------------------------------------------------------
 
    private void UpdateRiddenCar()
    {
        if (!_riding || Seat != null) return;
 
        TrainDecoupling decoupling = TrainDecoupling.Instance;
        if (decoupling == null || !decoupling.AnyDetached)
        {
            if (_carIndex.Value != -1) _carIndex.Value = -1;
            return;
        }
 
        int under = decoupling.CarUnder(transform);
        if (under < 0) return;   
 
        int car = decoupling.IsDetachedCar(under) ? under : -1;
        if (car != _carIndex.Value) _carIndex.Value = car;
    }
 
    private static Transform ResolveCar(int carIndex)
    {
        if (carIndex >= 0 && Trainbuilder.Instance != null)
        {
            Transform car = Trainbuilder.Instance.GetCar(carIndex);
            if (car != null) return car;
        }
        return TrainHealth.Instance.CarryReference;
    }
 
    private void SwitchCarriage(Transform next)
    {
        if (next == null) return;
 
        if (_carriage != null && _hasSmooth)
        {
            _smoothLocal = next.InverseTransformPoint(_carriage.TransformPoint(_smoothLocal));
            _smoothYaw += Vector3.SignedAngle(Flatten(next.forward), Flatten(_carriage.forward), Vector3.up);
        }
 
        _carriage = next;
        _lastCarriagePos = _carriage.position;
        _lastCarriageRot = _carriage.rotation;
    }
 
    // ----- carrying --------------------------------------------------------------------
 
    private void CarryWithCarriage()
    {
        Vector3 posNow = _carriage.position;
        Quaternion rotNow = _carriage.rotation;
 
        Quaternion rotDelta = rotNow * Quaternion.Inverse(_lastCarriageRot);
        Vector3 target = posNow + rotDelta * (transform.position - _lastCarriagePos);
 
        transform.position = target;
        Physics.SyncTransforms();
 
        float yawDelta = Vector3.SignedAngle(Flatten(_lastCarriageRot * Vector3.forward),
            Flatten(rotNow * Vector3.forward), Vector3.up);
        transform.Rotate(0f, yawDelta, 0f, Space.World);
 
        _lastCarriagePos = posNow;
        _lastCarriageRot = rotNow;
    }
 
    private void PublishLocalPose()
    {
        _localPosition.Value = _carriage.InverseTransformPoint(transform.position);
        _localYaw.Value = Vector3.SignedAngle(
            Flatten(_carriage.forward), Flatten(transform.forward), Vector3.up);
    }
 
    private void ApplyRemotePose()
    {
        Vector3 target = _localPosition.Value;
        float targetYaw = _localYaw.Value;
 
        if (!_hasSmooth || (target - _smoothLocal).sqrMagnitude > 25f)
        {
            _smoothLocal = target;
            _smoothYaw = targetYaw;
            _hasSmooth = true;
        }
        else
        {
            float t = 1f - Mathf.Exp(-remoteSmoothing * Time.deltaTime);
            _smoothLocal = Vector3.Lerp(_smoothLocal, target, t);
            _smoothYaw = Mathf.LerpAngle(_smoothYaw, targetYaw, t);
        }
 
        Quaternion worldRot = Quaternion.LookRotation(Flatten(_carriage.forward), Vector3.up) * Quaternion.Euler(0f, _smoothYaw, 0f);
        transform.SetPositionAndRotation(_carriage.TransformPoint(_smoothLocal), worldRot);
    }
 
    private static Vector3 Flatten(Vector3 v)
    {
        v.y = 0f;
        return v.sqrMagnitude < 1e-6f ? Vector3.forward : v.normalized;
    }
 
    public void Respawn()
    {
        if (!IsOwner) return;
        StopAllCoroutines();
        StartCoroutine(BoardWhenReady());
    }
}
using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
 
public sealed class TrainDecoupling : NetworkBehaviour
{
    public static TrainDecoupling Instance { get; private set; }
 
    [Header("Coasting")]
    [Tooltip("How fast detached wagons slow down, in m/s lost per second.")]
    [SerializeField, Min(0.1f)] private float _coastBraking = 3f;
 
    [Header("Derailing")]
    [Tooltip("Seconds after decoupling until the wagons derail. Whoever is still on them then dies.")]
    [SerializeField, Min(0f)] private float _derailAfter = 3f;
 
    [Tooltip("Seconds the tipping over takes.")]
    [SerializeField, Min(0.1f)] private float _tipDuration = 1.5f;
 
    [SerializeField, Range(0f, 90f)] private float _tipAngle = 80f;
 
    [Tooltip("How far a wagon slides off to the side and down while tipping, in metres.")]
    [SerializeField] private float _tipSideOffset = 2f;
    [SerializeField] private float _tipDrop = 1.5f;
 
    [Tooltip("Seconds after tipping over until the wagons are removed.")]
    [SerializeField, Min(0f)] private float _removeAfter = 8f;
 
    [Header("Run")]
    [Tooltip("Off: lost wagons (destroyed or decoupled) are back next level. " +
             "On: they're removed from the train layout for the rest of the run.")]
    [SerializeField] private bool _lostForWholeRun = false;
 
    private struct DetachGroup : INetworkSerializeByMemcpy, IEquatable<DetachGroup>
    {
        public int FirstWagon;        
        public double StartTime;      
        public float StartTravelled;   
        public float StartSpeed;
 
        public bool Equals(DetachGroup o) =>
            FirstWagon == o.FirstWagon && StartTime == o.StartTime &&
            StartTravelled == o.StartTravelled && StartSpeed == o.StartSpeed;
    }
 
    private readonly NetworkList<DetachGroup> _groups = new NetworkList<DetachGroup>();
 
    private readonly HashSet<int> _derailed = new HashSet<int>();
    private readonly HashSet<int> _removed = new HashSet<int>();
 
    private static readonly RaycastHit[] s_hits = new RaycastHit[16];
 
    private Trainbuilder _builder;
    private TrainMotion _motion;
 
    private void Awake()
    {
        _builder = GetComponent<Trainbuilder>();
        _motion = GetComponent<TrainMotion>();
    }
 
    public override void OnNetworkSpawn() => Instance = this;
 
    public override void OnNetworkDespawn()
    {
        if (Instance == this) Instance = null;
    }
 
    // ----- queries ---------------------------------------------------------------
 
    public bool AnyDetached => IsSpawned && _groups.Count > 0;
 
    public bool IsDetached(int wagon) => AnyDetached && wagon >= FirstDetached();
 
    public bool IsDetachedCar(int car) => _builder != null && car >= 0 && IsDetached(car - _builder.FirstWagonCar);
 
    public int CarUnder(Transform body)
    {
        if (_builder == null || body == null) return -1;
 
        Vector3 origin = body.position + Vector3.up * 0.5f;
        int count = Physics.RaycastNonAlloc(origin, Vector3.down, s_hits, 2f, ~0, QueryTriggerInteraction.Ignore);
 
        float nearest = float.MaxValue;
        int car = -1;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = s_hits[i];
            if (hit.collider.transform.IsChildOf(body) || hit.distance >= nearest) continue;
            nearest = hit.distance;
            car = _builder.CarIndexOf(hit.collider.transform);
        }
        return car;
    }
 
    // ----- server ------------------------------------------------------------------
 
    public void Decouple(int firstWagon)
    {
        if (!IsServer || TrainHealth.Instance == null || _motion == null) return;
        if (firstWagon < 0 || firstWagon >= TrainHealth.Instance.WagonCount) return;
        if (AnyDetached && firstWagon >= FirstDetached()) return;   // already gone
 
        _groups.Add(new DetachGroup
        {
            FirstWagon = firstWagon,
            StartTime = Now(),
            StartTravelled = _motion.Distance,
            StartSpeed = _motion.Speed,
        });
    }
 
    public void KillPlayersOn(int firstWagon, int endWagon, string cause)
    {
        if (!IsServer || _builder == null || NetworkManager.Singleton == null) return;
 
        int firstCar = firstWagon + _builder.FirstWagonCar;
        int endCar = endWagon + _builder.FirstWagonCar;
 
        foreach (NetworkClient client in NetworkManager.Singleton.ConnectedClientsList)
        {
            NetworkObject player = client.PlayerObject;
            if (player == null) continue;
 
            PlayerCarriageAttachment carriage = player.GetComponent<PlayerCarriageAttachment>();
            int riding = carriage != null ? carriage.CarIndex : -1;
            int under = CarUnder(player.transform);
 
            bool onIt = (riding >= firstCar && riding < endCar) || (under >= firstCar && under < endCar);
            if (!onIt) continue;
 
            PlayerHealth health = player.GetComponent<PlayerHealth>();
            if (health != null) health.Kill(cause);
        }
    }
 
    public void CommitLosses()
    {
        if (!IsServer || !_lostForWholeRun || TrainConfig.Instance == null || TrainHealth.Instance == null) return;
 
        TrainHealth health = TrainHealth.Instance;
        for (int i = health.WagonCount - 1; i >= 0; i--)
        {
            if (health.IsWagonDestroyed(i) || IsDetached(i))
                TrainConfig.Instance.RemoveWagonServerRpc(i);
        }
    }
 
    public void Rebind()
    {
        _derailed.Clear();
        _removed.Clear();
        if (IsSpawned && IsServer) _groups.Clear();
    }
 
    // ----- placement (called by the Trainbuilder every frame) -----------------------
 
    public bool TryGetTravelled(int wagon, out float travelled)
    {
        travelled = 0f;
        if (_motion == null || !TryGetGroup(wagon, out DetachGroup group)) return false;
 
        float t = Elapsed(group);
        float v0 = group.StartSpeed;
        float tc = Mathf.Min(t, v0 / _coastBraking);
        float coast = v0 * tc - 0.5f * _coastBraking * tc * tc;
 
        travelled = Mathf.Min(_motion.Distance, group.StartTravelled + coast);
        return true;
    }
 
    public void AdjustPose(int wagon, ref Vector3 position, ref Quaternion rotation)
    {
        if (!TryGetGroup(wagon, out DetachGroup group)) return;
 
        float k = Mathf.Clamp01((Elapsed(group) - _derailAfter) / _tipDuration);
        if (k <= 0f) return;
        k *= k; 
 
        float side = wagon % 2 == 0 ? 1f : -1f;
        position += rotation * new Vector3(side * _tipSideOffset * k, -_tipDrop * k, 0f);
        rotation *= Quaternion.Euler(0f, 0f, -side * _tipAngle * k);
    }
 
    // ----- derail and remove (every machine) -----------------------------------------
 
    private void Update()
    {
        if (!AnyDetached || TrainHealth.Instance == null) return;
 
        for (int i = 0; i < _groups.Count; i++)
        {
            DetachGroup group = _groups[i];
            float t = Elapsed(group);
 
            if (t >= _derailAfter && _derailed.Add(group.FirstWagon)) Derail(group);
            if (t >= _derailAfter + _tipDuration + _removeAfter && _removed.Add(group.FirstWagon)) Remove(group);
        }
    }
 
    private void Derail(DetachGroup group)
    {
        int end = EndOf(group);
 
        for (int w = group.FirstWagon; w < end; w++)
        {
            Transform car = WagonTransform(w);
            if (car == null) continue;
            foreach (WeaponStation station in car.GetComponentsInChildren<WeaponStation>())
                station.ForceDismount();
        }
 
        if (IsServer) KillPlayersOn(group.FirstWagon, end, "derailed");
    }
 
    private void Remove(DetachGroup group)
    {
        int end = EndOf(group);
        for (int w = group.FirstWagon; w < end; w++)
        {
            Transform car = WagonTransform(w);
            if (car != null) car.gameObject.SetActive(false);
        }
    }
 
    // ----- helpers ---------------------------------------------------------------------
 
    private int FirstDetached()
    {
        int first = int.MaxValue;
        for (int i = 0; i < _groups.Count; i++) first = Mathf.Min(first, _groups[i].FirstWagon);
        return first;
    }
 
    private bool TryGetGroup(int wagon, out DetachGroup group)
    {
        group = default;
        if (!AnyDetached) return false;
 
        bool found = false;
        for (int i = 0; i < _groups.Count; i++)
        {
            DetachGroup g = _groups[i];
            if (g.FirstWagon > wagon || (found && g.FirstWagon <= group.FirstWagon)) continue;
            group = g;
            found = true;
        }
        return found;
    }
 
    private int EndOf(DetachGroup group)
    {
        int end = TrainHealth.Instance.WagonCount;
        for (int i = 0; i < _groups.Count; i++)
        {
            int first = _groups[i].FirstWagon;
            if (first > group.FirstWagon && first < end) end = first;
        }
        return end;
    }
 
    private Transform WagonTransform(int wagon) =>
        _builder != null ? _builder.GetCar(wagon + _builder.FirstWagonCar) : null;
 
    private float Elapsed(DetachGroup group) => (float)(Now() - group.StartTime);
 
    private double Now() => NetworkManager.Singleton != null ? NetworkManager.Singleton.ServerTime.Time : Time.timeAsDouble;
}
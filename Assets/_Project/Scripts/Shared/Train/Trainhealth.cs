using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(NetworkObject))]
public sealed class TrainHealth : NetworkBehaviour
{
    public static TrainHealth Instance { get; private set; }

    [Header("Damage visuals")]
    [SerializeField] private Material _workingMat;
    [SerializeField] private Material _brokenMat;

    [Header("Locomotive")]
    [Tooltip("The generated Lok. Set automatically by the Trainbuilder.")]
    [SerializeField] private Transform _lok;

    [Tooltip("The Lok's own HP (GDD: 100). It has no defects; at 0 the train derails: game over.")]
    [SerializeField] private int _lokMaxHp = 1000;

    [Tooltip("Old rule: also game over when the wagons' total HP drops below the fraction below. The Lok being destroyed is always game over.")]
    [SerializeField] private bool _totalHpGameOver = false;

    [Header("Game over")]
    [Tooltip("Train is destroyed when total current HP drops below this fraction of max")]
    [Range(0f, 1f)]
    [SerializeField] private float _explodeBelowFraction = 0.25f;

    [SerializeField] private string loseScene = "LevelEndScreen";

    [Header("Wagon explosions")]
    [Tooltip("Explosive value per storage slot with ammo/fuel in a destroyed wagon (GDD: 10 per slot).")]
    [SerializeField, Min(0)] private int _damagePerStoredSlot = 10;

    [Tooltip("Optional, e.g. FX_Explosion. Shown on every machine when an explosive wagon blows up.")]
    [SerializeField] private GameObject _wagonExplosionEffect;

    [Tooltip("What enemies aim at. Defaults to the Lok, else the train root")]
    public Transform AimTarget;

    [Tooltip("A generated car the players ride relative to. Assign the Lok or Wagon 1")]
    public Transform CarryReference;

    public Material BrokenMaterial => _brokenMat;

    [ContextMenu("Debug: Break A Defect")]
    private void DebugBreak()
    {
        if (!IsServer || _wagons.Length == 0) return;
        for (int p = 0; p < _wagons[0].DamagePoints.Count; p++)
        {
            if (!IsBit(_masks[0], p))
            {
                _masks[0] = _masks[0] | (1 << p);
                Debug.Log($"Broke wagon 0 point {p}");
                return;
            }
        }
    }

    public event Action OnTrainDestroyed;
    public event Action<int> OnWagonChanged; //wagon index whose broken state changed
    public event Action OnLokChanged;
    public event Action<int> OnWagonDestroyed;

    //one broken-points bitmask per wagon
    private readonly NetworkList<int> _masks = new NetworkList<int>();
    private readonly NetworkVariable<int> _destroyedWagons = new NetworkVariable<int>(0);

    private readonly NetworkVariable<int> _lokHp = new NetworkVariable<int>();

    public int LokHp => _lokHp.Value;
    public int LokMaxHp => _lokMaxHp;

    public void SetLok(Transform lok) => _lok = lok;

    private Wagon[] _wagons;
    private int[] _currentHp;
    private int[] _nextBreak;
    private int[] _frontCount;
    private float _maxTotalHp;
    private bool _dead;
    public bool IsBuilt { get; private set; }

    private readonly List<Transform> _spawnAnchors = new List<Transform>();

    public Transform GetSpawnAnchor(ulong clientId)
    {
        if (_spawnAnchors.Count == 0) return CarryReference != null ? CarryReference : transform;
        int i = (int)(clientId % (ulong)_spawnAnchors.Count);
        return _spawnAnchors[i] != null ? _spawnAnchors[i] : transform;
    }

    public Vector3 Velocity { get; private set; }
    private Vector3 _lastCarryPos;
    private bool _hasLastCarryPos;

    private void LateUpdate()
    {
        if (CarryReference == null || Time.deltaTime <= 0f) return;

        Vector3 pos = CarryReference.position;
        if (_hasLastCarryPos) Velocity = (pos - _lastCarryPos) / Time.deltaTime;
        _lastCarryPos = pos;
        _hasLastCarryPos = true;
    }

    private Trainbuilder builder;
    private TrainDecoupling _decoupling;
    private readonly List<WorldItem> _storedItems = new List<WorldItem>();
    private readonly List<ItemSourceBox> _storedBoxes = new List<ItemSourceBox>();
    

    private void Awake()
    {
        builder = GetComponent<Trainbuilder>();
        _decoupling = GetComponent<TrainDecoupling>();
        if (AimTarget == null) AimTarget = _lok != null ? _lok : transform;
        Rebind();

        if (CarryReference == null) CarryReference = _lok != null ? _lok : transform;
    }

    public override void OnNetworkSpawn()
    {
        Instance = this;
        _masks.OnListChanged += OnMaskChanged;

        _lokHp.OnValueChanged += OnLokHpChanged;

        _destroyedWagons.OnValueChanged += OnDestroyedChanged;
        Rebind();
    }

    public override void OnNetworkDespawn()
    {
        _masks.OnListChanged -= OnMaskChanged;

        _lokHp.OnValueChanged -= OnLokHpChanged;

        _destroyedWagons.OnValueChanged -= OnDestroyedChanged;
        if (Instance == this) Instance = null;
    }

    //DMG ENTRY POINTS

    //called by projectiles/enemies
    public void ReportHit(Collider hitCollider, Vector3 hitPos, int damage)
    {
        if (!IsServer || _dead) return;

        if (DebugCheats.TrainGodMode) return;

        if (GameSession.Instance != null)
        {
            GameSession.Instance.AddDamage(damage);
            TrainAudio.PlayAt(Sfx.TrainHit, hitPos);
        }

        if (_lok != null && hitCollider != null && hitCollider.transform.IsChildOf(_lok))
        {
            DamageLok(damage);
            return;
        }

        Wagon wagon = hitCollider != null ? hitCollider.GetComponentInParent<Wagon>() : null;
        int index = wagon != null ? Array.IndexOf(_wagons, wagon) : -1;
        if (index >= 0 && IsDetached(index)) return;
        if (index < 0 || _wagons[index].Defects == 0 || _currentHp[index] <= 0) index = NearestWagon(hitPos);
        if (index >= 0) DamageWagon(index, damage, hitPos);

        CheckTotal();
    }

    private int NearestWagon(Vector3 hitPos)
    {
        int best = -1; float bestD = float.MaxValue;
        for (int i = 0; i < _wagons.Length; i++)
        {
            if (_wagons[i] == null || _wagons[i].Defects == 0 || _currentHp[i] <= 0 || IsDetached(i)) continue;
            float d = (_wagons[i].transform.position - hitPos).sqrMagnitude;
            if (d < bestD) { bestD = d; best = i; }
        }
        return best;
    }

    private void DamageWagon(int i, int amount, Vector3 hitPos)
    {
        if (IsWagonDestroyed(i) || IsDetached(i)) return;

        Wagon w = _wagons[i];
        if (w.Defects == 0) return;

        amount = ModifyDamage(i, amount);

        int y = w.MaxHP / w.Defects;
        _currentHp[i] = Mathf.Max(0, _currentHp[i] - amount);

        while (_currentHp[i] <= _nextBreak[i] && CountBroken(i) < w.Defects)
        {
            TriggerDefect(i, hitPos);
            _nextBreak[i] -= y;
        }

        if (CountBroken(i) >= w.Defects) DestroyWagon(i);
    }

    //breaks the unbroken point closest to hitPos, preferring the half nearer to it.
    private void TriggerDefect(int i, Vector3 hitPos)
    {
        Wagon w = _wagons[i];
        int front = _frontCount[i];
        int total = w.DamagePoints.Count;

        bool hitFront = NearestHalfIsFront(w, front, total, hitPos);

        int point = ClosestUnbroken(i, hitFront ? 0 : front, hitFront ? front : total, hitPos);
        if (point < 0) point = ClosestUnbroken(i, hitFront ? front : 0, hitFront ? total : front, hitPos);
        if (point < 0) return;

        _masks[i] = _masks[i] | (1 << point);
    }

    public void Rebind()
    {
        _wagons = GetComponentsInChildren<Wagon>(true);
        int n = _wagons.Length;

        _currentHp  = new int[n];
        _nextBreak  = new int[n];
        _frontCount = new int[n];
        _maxTotalHp = 0f;

        for (int i = 0; i < n; i++)
        {
            Wagon w = _wagons[i];
            int y = w.Defects > 0 ? w.MaxHP / w.Defects : 0;
            _currentHp[i]  = w.MaxHP;
            _nextBreak[i]  = w.MaxHP - y;
            _frontCount[i] = (w.Front != null && w.Front.DamagePoints != null) ? w.Front.DamagePoints.Length : 0;
            _maxTotalHp += w.MaxHP;
        }

        if (AimTarget == null) AimTarget = _lok != null ? _lok : transform;

        if (IsSpawned && IsServer)
        {
            while (_masks.Count > n) _masks.RemoveAt(_masks.Count - 1);
            while (_masks.Count < n) _masks.Add(0);
            _destroyedWagons.Value = 0;
            _lokHp.Value = _lokMaxHp;
        }

        for (int i = 0; i < n; i++)
        {
            var pts = _wagons[i].DamagePoints;
            for (int p = 0; p < pts.Count; p++)
            {
                if (pts[p] == null) continue;
                Defect d = pts[p].GetComponent<Defect>();
                if (d == null) d = pts[p].AddComponent<SuperficialDefect>();
                d.Bind(this, i, p);
            }
        }

        int count = Mathf.Min(n, _masks.Count);
        for (int i = 0; i < count; i++) ApplyMask(i, _masks[i]);
        ApplyDestroyed(_destroyedWagons.Value);
    }

    public void SetSpawnAnchors(List<Transform> anchors)
    {
        _spawnAnchors.Clear();
        if (anchors != null) _spawnAnchors.AddRange(anchors);
        IsBuilt = true;
    }

    //REPAIR

    [ServerRpc(RequireOwnership = false)]
    public void RepairDefectServerRpc(int wagonIndex, int pointIndex) => RepairDefect(wagonIndex, pointIndex);

    public void RepairDefect(int wagonIndex, int pointIndex)
    {
        if (!IsServer || _dead || !InRange(wagonIndex) || IsWagonDestroyed(wagonIndex)) return;

        int mask = _masks[wagonIndex];
        if (!IsBit(mask, pointIndex)) return;

        _masks[wagonIndex] = mask & ~(1 << pointIndex);

        if (GameSession.Instance != null) GameSession.Instance.AddRepair();

        Wagon w = _wagons[wagonIndex];
        int y = w.Defects > 0 ? w.MaxHP / w.Defects : 0;
        _currentHp[wagonIndex] = Mathf.Min(w.MaxHP, _currentHp[wagonIndex] + Mathf.Max(0, y - 1));
        _nextBreak[wagonIndex] = Mathf.Min(w.MaxHP - y, _nextBreak[wagonIndex] + y);
    }

    //GAME OVER

    private void CheckTotal()
    {
        if (_dead || !_totalHpGameOver) return;
        float total = 0f;
        for (int i = 0; i < _currentHp.Length; i++) total += _currentHp[i];
        if (total < _maxTotalHp * _explodeBelowFraction) TriggerGameOver();
    }

    private void TriggerGameOver()
    {
        if (_dead) return;
        _dead = true;
        Debug.Log("TRAIN DESTROYED - GAME OVER");
        OnTrainDestroyed?.Invoke();
        GameOverClientRpc();
        LoadLoseScene();
    }

    private void LoadLoseScene()
    {
        if (!IsServer)
        {
            return;
        }

        EnemyBase.DespawnAll();

        if (GameSession.Instance != null)
        {
            GameSession.Instance.EndLevel(false);
        }

        if (CutsceneDirector.Instance == null)
        {
            ShowLoseScreen();
            return;
        }

        CutsceneDirector.Instance.PlayForAll(CutsceneId.Lose, ShowLoseScreen);
    }

    private void ShowLoseScreen()
    {
        if (PlayerLifecycle.Main != null)
        {
            PlayerLifecycle.Main.DespawnAllPlayers();
        }

        NetworkManager.Singleton.SceneManager.LoadScene(loseScene, LoadSceneMode.Single);
    }

    [ClientRpc]
    private void GameOverClientRpc()
    {
        if (IsServer) return; //already fired locally
        _dead = true;
        Debug.Log("TRAIN DESTROYED - GAME OVER");
        OnTrainDestroyed?.Invoke();
    }

    //STATUS QUERIES

    public bool IsDead => _dead;
    public int WagonCount => _wagons != null ? _wagons.Length : 0;
    public int DefectsOf(int wagon) => InRange(wagon) ? _wagons[wagon].Defects : 0;
    public bool IsDefectBroken(int wagon, int point) => InRange(wagon) && wagon < _masks.Count && IsBit(_masks[wagon], point);
    public bool IsWagonDestroyed(int wagon) => wagon >= 0 && wagon < 32 && (_destroyedWagons.Value & (1 << wagon)) != 0;
    public bool IsDetached(int wagon) => _decoupling != null && _decoupling.IsDetached(wagon);

    public int TargetCount
    {
        get
        {
            return WagonCount + 1;
        }
    }

    public bool IsTargetAlive(int target)
    {
        if (target == 0)
        {
            return _lok != null && _lokHp.Value > 0;
        }

        int wagon = target - 1;
        if (!InRange(wagon))
        {
            return false;
        }

        return _wagons[wagon].Defects > 0 && _currentHp[wagon] > 0 && !IsWagonDestroyed(wagon) && !IsDetached(wagon);
    }

    public Vector3 TargetPosition(int target)
    {
        if (target == 0)
        {
            return _lok.position;
        }

        return _wagons[target - 1].transform.position;
    }

    public Vector3 PredictTargetPosition(int target, float seconds)
    {
        Transform targetCar = _lok;
        if (target > 0)
        {
            targetCar = _wagons[target - 1].transform;
        }

        return builder.PredictCarPosition(builder.CarIndexOf(targetCar), seconds);
    }

    public int TargetHp(int target)
    {
        if (target == 0)
        {
            return _lokHp.Value;
        }

        return _currentHp[target - 1];
    }

    public int NearestTarget(Vector3 position)
    {
        return NearestTargetFrom(position, 0);
    }

    public int NearestWagonTarget(Vector3 position)
    {
        return NearestTargetFrom(position, 1);
    }

    public int LowestHpWagonTarget()
    {
        int best = -1;
        int bestHp = int.MaxValue;
        for (int i = 1; i < TargetCount; i++)
        {
            if (IsTargetAlive(i) && TargetHp(i) < bestHp)
            {
                best = i;
                bestHp = TargetHp(i);
            }
        }

        return best;
    }

    private int NearestTargetFrom(Vector3 position, int firstTarget)
    {
        int best = -1;
        float bestDistance = float.MaxValue;
        for (int i = firstTarget; i < TargetCount; i++)
        {
            if (!IsTargetAlive(i))
            {
                continue;
            }

            float distance = (TargetPosition(i) - position).sqrMagnitude;
            if (distance < bestDistance)
            {
                best = i;
                bestDistance = distance;
            }
        }

        return best;
    }

    public int HighestHpTarget()
    {
        return HighestHpTargetFrom(0);
    }

    public int HighestHpWagonTarget()
    {
        return HighestHpTargetFrom(1);
    }

    private int HighestHpTargetFrom(int firstTarget)
    {
        int best = -1;
        int bestHp = 0;
        for (int i = firstTarget; i < TargetCount; i++)
        {
            if (IsTargetAlive(i) && TargetHp(i) > bestHp)
            {
                best = i;
                bestHp = TargetHp(i);
            }
        }

        return best;
    }

    public void DamageTarget(int target, Vector3 hitPos, int damage)
    {
        if (!IsServer || _dead)
        {
            return;
        }

        if (GameSession.Instance != null)
        {
            GameSession.Instance.AddDamage(damage);
            TrainAudio.PlayAt(Sfx.TrainHit, hitPos);
        }

        if (target == 0)
        {
            DamageLok(damage);
            return;
        }

        DamageWagon(target - 1, damage, hitPos);
        CheckTotal();
    }

    //VISUALS + HELPERS

    private void OnMaskChanged(NetworkListEvent<int> e)
    {
        if (e.Index < 0 || e.Index >= _wagons.Length) return;
        ApplyMask(e.Index, _masks[e.Index]);
        OnWagonChanged?.Invoke(e.Index);
    }

    private void ApplyMask(int wagon, int mask)
    {
        IReadOnlyList<GameObject> pts = _wagons[wagon].DamagePoints;
        for (int p = 0; p < pts.Count; p++)
        {
            if (pts[p] == null) continue;
            Defect d = pts[p].GetComponent<Defect>();
            if (d != null) d.SetBroken(IsBit(mask, p));
        }
    }

    private int CountBroken(int i)
    {
        int m = _masks[i], c = 0;
        while (m != 0) { c += m & 1; m >>= 1; }
        return c;
    }

    private int ClosestUnbroken(int i, int start, int end, Vector3 hitPos)
    {
        IReadOnlyList<GameObject> pts = _wagons[i].DamagePoints;
        int best = -1; float bestD = float.MaxValue;
        for (int p = start; p < end && p < pts.Count; p++)
        {
            if (IsBit(_masks[i], p) || pts[p] == null) continue;
            float d = (pts[p].transform.position - hitPos).sqrMagnitude;
            if (d < bestD) { bestD = d; best = p; }
        }
        return best;
    }

    private bool NearestHalfIsFront(Wagon w, int front, int total, Vector3 hitPos)
        => MinDist(w, 0, front, hitPos) <= MinDist(w, front, total, hitPos);

    private static float MinDist(Wagon w, int start, int end, Vector3 hitPos)
    {
        IReadOnlyList<GameObject> pts = w.DamagePoints; float best = float.MaxValue;
        for (int p = start; p < end && p < pts.Count; p++)
            if (pts[p] != null) best = Mathf.Min(best, (pts[p].transform.position - hitPos).sqrMagnitude);
        return best;
    }

    private bool HalfFullyBroken(int i, int start, int end)
    {
        IReadOnlyList<GameObject> pts = _wagons[i].DamagePoints;
        for (int p = start; p < end && p < pts.Count; p++)
            if (!IsBit(_masks[i], p)) return false;
        return end > start;
    }

    private bool InRange(int wagon) => _wagons != null && wagon >= 0 && wagon < _wagons.Length;
    private static bool IsBit(int mask, int index) => (mask & (1 << index)) != 0;

    private int ModifyDamage(int wagon, int amount)
    {
        IReadOnlyList<GameObject> pts = _wagons[wagon].DamagePoints;
        for (int p = 0; p < pts.Count; p++)
        {
            if (!IsBit(_masks[wagon], p) || pts[p] == null) continue;
            Defect d = pts[p].GetComponent<Defect>();
            if (d != null) amount = d.ModifyIncomingDamage(amount);
        }
        return amount;
    }

    [ServerRpc(RequireOwnership = false)]
    public void DefectFailedServerRpc(int wagon, int point)
    {
        if (!InRange(wagon)) return;
        var pts = _wagons[wagon].DamagePoints;
        if (point < 0 || point >= pts.Count || pts[point] == null) return;
        Defect d = pts[point].GetComponent<Defect>();
        if (d != null && d.IsBroken) d.OnFailedServer();
    }

    public void ForceBreak(int wagon, int point)
    {
        if (!IsServer || !InRange(wagon)) return;
        _masks[wagon] = _masks[wagon] | (1 << point);

        if (CountBroken(wagon) >= _wagons[wagon].Defects) DestroyWagon(wagon);
    }

    public void DamageWagonAt(int wagon, int amount, Vector3 position)
    {
        if (!IsServer || _dead || !InRange(wagon) || amount <= 0) return;
        if (DebugCheats.TrainGodMode) return;

        if (GameSession.Instance != null) GameSession.Instance.AddDamage(amount);
        DamageWagon(wagon, amount, position);
        CheckTotal();
    }

    public bool BreakNearestPoint(Vector3 position, float maxDistance)
    {
        if (!IsServer || _dead || _wagons == null) return false;

        int bestWagon = -1, bestPoint = -1;
        float bestDistance = maxDistance * maxDistance;

        for (int i = 0; i < _wagons.Length && i < _masks.Count; i++)
        {
            if (IsWagonDestroyed(i) || IsDetached(i)) continue;

            IReadOnlyList<GameObject> pts = _wagons[i].DamagePoints;
            for (int p = 0; p < pts.Count; p++)
            {
                if (pts[p] == null || IsBit(_masks[i], p)) continue;
                float d = (pts[p].transform.position - position).sqrMagnitude;
                if (d > bestDistance) continue;
                bestDistance = d;
                bestWagon = i;
                bestPoint = p;
            }
        }

        if (bestWagon < 0) return false;

        int needed = Mathf.Max(1, _currentHp[bestWagon] - _nextBreak[bestWagon]);
        DamageWagonAt(bestWagon, needed, _wagons[bestWagon].DamagePoints[bestPoint].transform.position);
        return true;
    }

    private void DestroyWagon(int wagon)
    {
        if (!IsServer || IsWagonDestroyed(wagon)) return;

        int explosion = HalfExplosion(_wagons[wagon].Front) + HalfExplosion(_wagons[wagon].Back);

        _currentHp[wagon] = 0;
        _destroyedWagons.Value = _destroyedWagons.Value | (1 << wagon);
        Debug.Log($"Wagon {wagon + 1} destroyed");

        if (explosion > 0) Explode(wagon, explosion);         
        if (_decoupling != null) _decoupling.Decouple(wagon + 1);
        CheckTotal();
    }

    private int HalfExplosion(Wagonhalf half)
    {
        if (half == null) return 0;
        int value = half.ExplosiveDamage;

        StorageArea storage = half.GetComponentInChildren<StorageArea>(true);
        if (storage == null) return value;

        int slots = storage.CollectExplosives(_storedItems, _storedBoxes);
        foreach (WorldItem item in _storedItems) if (item.IsSpawned) item.NetworkObject.Despawn();
        foreach (ItemSourceBox box in _storedBoxes) box.DestroyServer();
        _storedItems.Clear();
        _storedBoxes.Clear();

        return value + slots * _damagePerStoredSlot;
    }

    private void Explode(int wagon, int damage)
    {
        Vector3 center = _wagons[wagon].transform.position;
        WagonExplosionClientRpc(wagon);

        if (_decoupling != null) _decoupling.KillPlayersOn(wagon, wagon + 1, "wagon exploded");

        if (wagon > 0) DamageWagon(wagon - 1, damage, center);
        else if (_lok != null) DamageLok(damage);

        if (wagon + 1 < _wagons.Length) DamageWagon(wagon + 1, damage, center);
    }

    [ClientRpc]
    private void WagonExplosionClientRpc(int wagon)
    {
        if (!InRange(wagon)) return;

        Transform car = _wagons[wagon].transform;
        AudioManager.PlayAt(Sfx.WagonExplosion, car.position);

        if (_wagonExplosionEffect == null) return;
        GameObject effect = Instantiate(_wagonExplosionEffect, car.position, Quaternion.identity, car);
        Destroy(effect, 5f);
    }

    public void ForceDestroyWagon(int wagon)
    {
        if (InRange(wagon)) DestroyWagon(wagon);
    }

    private void OnDestroyedChanged(int oldMask, int newMask) => ApplyDestroyed(newMask);

    private void ApplyDestroyed(int mask)
    {
        if (_wagons == null) return;
        for (int i = 0; i < _wagons.Length; i++)
        {
            if (!IsBit(mask, i) || _wagons[i] == null || _wagons[i].IsDestroyed) continue;

            foreach (WeaponStation s in _wagons[i].GetComponentsInChildren<WeaponStation>())
                s.ForceDismount();

            _wagons[i].SetDestroyed();
            OnWagonChanged?.Invoke(i);
            OnWagonDestroyed?.Invoke(i);
        }
    }

    private void OnLokHpChanged(int previous, int current) => OnLokChanged?.Invoke();

    private void DamageLok(int amount)
    {
        if (_lokHp.Value <= 0) return;

        _lokHp.Value = Mathf.Max(0, _lokHp.Value - amount);
        if (_lokHp.Value == 0)
        {
            Debug.Log("LOK DESTROYED - the train derails");
            TriggerGameOver();
        }
    }

    [ContextMenu("Debug: Damage Lok (250)")]
    private void DebugDamageLok()
    {
        if (!IsServer || _dead) return;
        int before = _lokHp.Value;
        DamageLok(250);
        Debug.Log($"Debug: Lok HP {before} -> {_lokHp.Value} / {_lokMaxHp}");
    }

    public void DebugSetLokHp(int hp)
    {
        if (!IsServer || _dead) return;
        _lokHp.Value = Mathf.Clamp(hp, 0, _lokMaxHp);
        if (_lokHp.Value == 0) TriggerGameOver();
    }

    public void DebugTriggerGameOver()
    {
        if (IsServer) TriggerGameOver();
    }
}


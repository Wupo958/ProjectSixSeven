using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class BlimpEnemy : EnemyBase
{
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private float bulletDamage = 2f;
    [SerializeField] private float secondsBetweenShots = 0.2f;
    [SerializeField] private float bulletSpreadAngle = 6f;
    [SerializeField] private float bulletRange = 120f;
    [SerializeField] private float maxFireDistance = 100f;
    [SerializeField] [Range(0.05f, 1f)] private float damageStepFraction = 0.2f;

    [SerializeField] private float circuitDistance = 70f;
    [SerializeField] private float circuitHeight = 25f;
    [SerializeField] private float circuitSpeed = 6f;
    [SerializeField] private float arriveDistance = 10f;

    [SerializeField] private GameObject fireVisual;
    [SerializeField] private float crashFallSpeed = 15f;
    [SerializeField] private float crashDamage = 300f;
    [SerializeField] private float crashRadius = 2.5f;
    [SerializeField] private float crashContactDistance = 2f;
    [SerializeField] private float crashMaxSeconds = 15f;

    private NetworkVariable<bool> isCrashing = new NetworkVariable<bool>();

    private float circuitPosition;
    private bool hasReachedCircuit;
    private float nextShotTime;
    private float crashEndTime;
    private bool hasExploded;

    private float DamageMultiplier
    {
        get
        {
            float remainingSteps = Mathf.Ceil(HealthFraction / damageStepFraction - 0.0001f);
            return Mathf.Clamp01(remainingSteps * damageStepFraction);
        }
    }

    private float TrainLength
    {
        get
        {
            return Trainbuilder.Instance.TrainLength;
        }
    }

    private float TurnLength
    {
        get
        {
            return Mathf.PI * circuitDistance;
        }
    }

    private float CircuitLength
    {
        get
        {
            return 2f * TrainLength + 2f * TurnLength;
        }
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        isCrashing.OnValueChanged += OnCrashingChanged;
        fireVisual.SetActive(isCrashing.Value);

        if (IsServer)
        {
            circuitPosition = NearestCircuitPosition(transform.position);
        }
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();
        isCrashing.OnValueChanged -= OnCrashingChanged;
    }

    protected override void Think()
    {
        if (isCrashing.Value || Time.time < nextShotTime)
        {
            return;
        }

        targetIndex = ClosestWagon();
        if (!HasTarget)
        {
            return;
        }

        if (Vector3.Distance(transform.position, TargetPosition) > maxFireDistance)
        {
            return;
        }

        FireBullet(bulletPrefab, bulletSpreadAngle, bulletDamage * DamageMultiplier, bulletRange);
        nextShotTime = Time.time + secondsBetweenShots;
    }

    protected override void Move()
    {
        if (isCrashing.Value)
        {
            Crash();
            return;
        }

        Vector3 station = CircuitPoint(circuitPosition);

        if (!hasReachedCircuit && Vector3.Distance(transform.position, station) <= arriveDistance)
        {
            hasReachedCircuit = true;
        }

        if (hasReachedCircuit)
        {
            float step = SpawnSide * circuitSpeed * SpeedFactor * Time.fixedDeltaTime;
            circuitPosition = Mathf.Repeat(circuitPosition + step, CircuitLength);
        }

        ApplySteering(DesiredVelocity(station));
        FaceFlatVelocity();
    }

    protected override void Die()
    {
        if (isCrashing.Value)
        {
            return;
        }

        AwardKill();
        StartCrash();
    }

    private void StartCrash()
    {
        isCrashing.Value = true;
        crashEndTime = Time.time + crashMaxSeconds;
    }

    [ContextMenu("Debug: Crash")]
    private void DebugCrash()
    {
        if (!IsServer || isCrashing.Value)
        {
            return;
        }

        StartCrash();
    }

    [ContextMenu("Debug: Lose One Damage Step")]
    private void DebugLoseDamageStep()
    {
        if (!IsServer || isCrashing.Value)
        {
            return;
        }

        float damageBeforeArmor = maxHealth * damageStepFraction / (1f - armor / 100f);
        ApplyDamage(damageBeforeArmor, transform.position, WeaponBase.NoOccupant);
        Debug.Log(name + " health " + Mathf.RoundToInt(HealthFraction * 100f) + "%, damage x" + DamageMultiplier);
    }

    private int ClosestWagon()
    {
        int wagon = Train.NearestWagonTarget(transform.position);
        if (wagon < 0)
        {
            return Train.NearestTarget(transform.position);
        }

        return wagon;
    }

    private Vector3 CircuitPoint(float position)
    {
        Vector3 front = Train.TargetPosition(0) + Vector3.up * circuitHeight;
        Vector3 back = front - TrainHeading * TrainLength;
        Vector3 side = TrainRight * circuitDistance;

        if (position < TrainLength)
        {
            return front + side - TrainHeading * position;
        }

        position -= TrainLength;
        if (position < TurnLength)
        {
            float backAngle = position / circuitDistance;
            return back + side * Mathf.Cos(backAngle) - TrainHeading * circuitDistance * Mathf.Sin(backAngle);
        }

        position -= TurnLength;
        if (position < TrainLength)
        {
            return back - side + TrainHeading * position;
        }

        position -= TrainLength;
        float frontAngle = position / circuitDistance;
        return front - side * Mathf.Cos(frontAngle) + TrainHeading * circuitDistance * Mathf.Sin(frontAngle);
    }

    private float NearestCircuitPosition(Vector3 point)
    {
        Vector3 offset = point - Train.TargetPosition(0);
        float along = Vector3.Dot(offset, TrainHeading);
        float side = Vector3.Dot(offset, TrainRight);

        if (side >= 0f)
        {
            return Mathf.Clamp(-along, 0f, TrainLength);
        }

        return TrainLength + TurnLength + Mathf.Clamp(TrainLength + along, 0f, TrainLength);
    }

    private void Crash()
    {
        if (hasExploded)
        {
            return;
        }

        Vector3 desired = rb.linearVelocity;
        desired.y = -crashFallSpeed;
        ApplySteering(desired);

        if (rb.linearVelocity.sqrMagnitude > 0.01f)
        {
            rb.MoveRotation(Quaternion.LookRotation(rb.linearVelocity));
        }

        if (HasCrashContact(out Vector3 contactPoint))
        {
            Explode(contactPoint);
        }
        else if (Time.time >= crashEndTime)
        {
            Explode(transform.position);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!IsServer || !isCrashing.Value || hasExploded)
        {
            return;
        }

        Explode(collision.GetContact(0).point);
    }

    private bool HasCrashContact(out Vector3 contactPoint)
    {
        contactPoint = transform.position;

        Vector3 velocity = rb.linearVelocity;
        if (velocity.sqrMagnitude < 0.01f)
        {
            return false;
        }

        float distance = velocity.magnitude * Time.fixedDeltaTime + crashContactDistance;
        RaycastHit[] hits = Physics.RaycastAll(transform.position, velocity.normalized, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        foreach (RaycastHit hit in hits)
        {
            if (!hit.transform.IsChildOf(transform))
            {
                contactPoint = hit.point;
                return true;
            }
        }

        return false;
    }

    private void Explode(Vector3 point)
    {
        hasExploded = true;

        bool hasHitTrain = false;
        HashSet<IDamageable> damaged = new HashSet<IDamageable>();
        Collider[] hits = Physics.OverlapSphere(point, crashRadius);

        foreach (Collider hit in hits)
        {
            if (hit.transform.IsChildOf(transform))
            {
                continue;
            }

            IDamageable target = hit.GetComponentInParent<IDamageable>();
            if (target != null)
            {
                if (damaged.Add(target))
                {
                    target.ApplyDamage(crashDamage, point, PlayerHealth.EnvironmentAttacker);
                }

                continue;
            }

            TrainHealth train = hit.GetComponentInParent<TrainHealth>();
            if (train != null && !hasHitTrain)
            {
                train.ReportHit(hit, point, Mathf.RoundToInt(crashDamage));
                hasHitTrain = true;
            }
        }

        NetworkObject.Despawn();
    }

    private void FaceFlatVelocity()
    {
        Vector3 flatVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        if (flatVelocity.sqrMagnitude > 0.01f)
        {
            rb.MoveRotation(Quaternion.LookRotation(flatVelocity));
        }
    }

    private void OnCrashingChanged(bool wasCrashing, bool isNowCrashing)
    {
        fireVisual.SetActive(isNowCrashing);
    }
}

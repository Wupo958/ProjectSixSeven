using UnityEngine;

public class DiveBomberEnemy : EnemyBase
{
    private enum BomberState
    {
        Approaching,
        Circling,
        Diving,
        Climbing
    }

    [SerializeField] private MortarShell bombPrefab;
    [SerializeField] private float bombDamage = 60f;
    [SerializeField] private float bombBlastRadius = 4f;
    [SerializeField] private float bombFlightSeconds = 0.6f;
    [SerializeField] private float dropDistance = 20f;

    [SerializeField] private float cruiseHeight = 100f;
    [SerializeField] private float circleStartRadius = 60f;
    [SerializeField] private float circleEndRadius = 25f;
    [SerializeField] private float circleSeconds = 15f;
    [SerializeField] private float circleDegreesPerSecond = 30f;
    [SerializeField] private float formationDegreesApart = 180f;
    [SerializeField] private float arriveDistance = 15f;

    [SerializeField] private float diveSpeed = 70f;
    [SerializeField] private float climbSpeed = 30f;
    [SerializeField] private float climbAngle = 30f;
    [SerializeField] private float climbHeightTolerance = 5f;

    private BomberState state = BomberState.Approaching;
    private float circleStartTime;
    private Vector3 climbDirection;

    private float CircleRadius
    {
        get
        {
            if (state != BomberState.Circling)
            {
                return circleStartRadius;
            }

            float progress = Mathf.Clamp01((Time.time - circleStartTime) / circleSeconds);
            return Mathf.Lerp(circleStartRadius, circleEndRadius, progress);
        }
    }

    private float CruiseAltitude
    {
        get
        {
            return Train.TargetPosition(targetIndex).y + cruiseHeight;
        }
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (IsServer)
        {
            targetIndex = ClosestWagon();
        }
    }

    protected override void Think()
    {
        if (!HasTarget)
        {
            targetIndex = WeakestWagon();
            if (!HasTarget)
            {
                return;
            }
        }

        switch (state)
        {
            case BomberState.Approaching:
                if (Vector3.Distance(transform.position, CircleStation()) <= arriveDistance)
                {
                    StartCircling();
                }
                break;

            case BomberState.Circling:
                if (Time.time >= circleStartTime + circleSeconds)
                {
                    state = BomberState.Diving;
                }
                break;

            case BomberState.Diving:
                if (Vector3.Distance(transform.position, TargetPosition) <= dropDistance)
                {
                    DropBomb();
                    StartClimb();
                }
                break;

            case BomberState.Climbing:
                if (transform.position.y >= CruiseAltitude - climbHeightTolerance)
                {
                    StartCircling();
                }
                break;
        }
    }

    protected override void Move()
    {
        Vector3 desired = TrainVelocity;

        if (HasTarget)
        {
            switch (state)
            {
                case BomberState.Approaching:
                case BomberState.Circling:
                    desired = DesiredVelocity(CircleStation());
                    break;

                case BomberState.Diving:
                    Vector3 toTarget = (TargetPosition - transform.position).normalized;
                    desired = TrainVelocity + toTarget * diveSpeed * SpeedFactor;
                    break;

                case BomberState.Climbing:
                    desired = TrainVelocity + climbDirection * climbSpeed * SpeedFactor;
                    break;
            }
        }

        ApplySteering(desired);

        Vector3 relativeVelocity = rb.linearVelocity - TrainVelocity;
        if (relativeVelocity.sqrMagnitude > 0.01f)
        {
            rb.MoveRotation(Quaternion.LookRotation(relativeVelocity));
        }
    }

    [ContextMenu("Debug: Dive Now")]
    private void DebugDiveNow()
    {
        if (!IsServer || !HasTarget)
        {
            return;
        }

        state = BomberState.Diving;
    }

    [ContextMenu("Debug: Drop Bomb And Climb")]
    private void DebugDropBomb()
    {
        if (!IsServer || !HasTarget)
        {
            return;
        }

        DropBomb();
        StartClimb();
    }

    private void StartCircling()
    {
        targetIndex = WeakestWagon();
        circleStartTime = Time.time;
        state = BomberState.Circling;
    }

    private void StartClimb()
    {
        Vector3 flatHeading = rb.linearVelocity - TrainVelocity;
        flatHeading.y = 0f;
        if (flatHeading.sqrMagnitude < 0.01f)
        {
            flatHeading = TrainRight * SpawnSide;
        }

        float radians = climbAngle * Mathf.Deg2Rad;
        climbDirection = flatHeading.normalized * Mathf.Cos(radians) + Vector3.up * Mathf.Sin(radians);
        state = BomberState.Climbing;
    }

    private void DropBomb()
    {
        Vector3 impactPoint = PredictedTargetPosition(bombFlightSeconds);

        MortarShell bomb = Instantiate(bombPrefab, muzzle.position, Quaternion.identity);
        bomb.NetworkObject.Spawn(true);
        bomb.Launch(MortarShell.LaunchVelocityFor(muzzle.position, impactPoint, bombFlightSeconds), bombDamage, bombBlastRadius, transform);
    }

    private Vector3 CircleStation()
    {
        float degrees = SpawnSide * Time.time * circleDegreesPerSecond + GroupIndex * formationDegreesApart;
        float radians = degrees * Mathf.Deg2Rad;
        Vector3 ring = new Vector3(Mathf.Cos(radians), 0f, Mathf.Sin(radians)) * CircleRadius;
        return Train.TargetPosition(targetIndex) + Vector3.up * cruiseHeight + ring;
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

    private int WeakestWagon()
    {
        int wagon = Train.LowestHpWagonTarget();
        if (wagon < 0)
        {
            return Train.NearestTarget(transform.position);
        }

        return wagon;
    }
}

using Fusion;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(MarbleRoundState))]
public class AIMovement : NetworkBehaviour
{
    #region Serialized Fields

    [Header("Movement Settings")]
    [SerializeField] private float moveForce = 8f;
    [SerializeField] private float maxSpeed = 6f;
    [SerializeField] private float stoppingDistance = 1.2f;

    [Header("Edge Avoidance")]
    [SerializeField] private float edgeLookAheadDistance = 1.2f;
    [SerializeField] private float edgeProbeHeight = 0.5f;
    [SerializeField] private float edgeProbeDepth = 2f;
    [SerializeField] private LayerMask edgeProbeLayers = Physics.DefaultRaycastLayers;

    [Header("Stuck Detection")]
    [SerializeField] private float stuckVelocityThreshold = 0.5f;
    [SerializeField] private float stuckTimeThreshold = 1.5f;

    [Header("Random Movement")]
    [SerializeField] private float randomDirectionInterval = 2f;

    [Header("Target Selection")]
    [SerializeField] private float retargetInterval = 0.5f;

    #endregion

    #region Cached Components

    private Rigidbody rb;
    private MarbleRoundState roundState;

    #endregion

    #region Runtime State

    private float stuckTimer;
    private Vector3 randomDirection;
    private float randomDirectionTimer;
    private MarbleRoundState currentTarget;
    private float retargetTimer;

    private const float MinRetargetInterval = 0.1f;

    // Shared across AI marbles: only one probe runs at a time on the main thread.
    private static readonly RaycastHit[] edgeProbeHits = new RaycastHit[8];

    #endregion

    #region Unity and Fusion Lifecycle

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        roundState = GetComponent<MarbleRoundState>();
    }

    public override void FixedUpdateNetwork()
    {
        if (!CanMove())
        {
            ResetRuntimeState();
            return;
        }

        MarbleRoundState nearestTarget = GetCurrentTarget();
        Vector3 travelDirection = nearestTarget != null
            ? GetDirectionToTarget(nearestTarget)
            : GetFallbackDirection();

        if (IsEdgeAhead(travelDirection, out Vector3 avoidDirection))
        {
            MoveInDirection(avoidDirection);
            return;
        }

        if (nearestTarget != null && !IsStuck())
        {
            MoveTowardsTarget(nearestTarget, travelDirection);
            return;
        }

        MoveRandomly();
    }

    #endregion

    #region Movement Conditions

    private bool CanMove()
    {
        if (!Object.HasStateAuthority)
        {
            return false;
        }

        GameManager gameManager = GameManager.Instance;

        if (gameManager == null || !gameManager.IsReady)
        {
            return false;
        }

        if (gameManager.CurrentState != GameState.InProgress)
        {
            return false;
        }

        return roundState.State == ParticipantState.Active;
    }

    private bool IsEdgeAhead(Vector3 travelDirection, out Vector3 avoidDirection)
    {
        avoidDirection = Vector3.zero;

        if (travelDirection.sqrMagnitude < 0.0001f)
        {
            return false;
        }

        Vector3 probeOrigin = transform.position
            + travelDirection.normalized * edgeLookAheadDistance
            + Vector3.up * edgeProbeHeight;

        int hitCount = Physics.RaycastNonAlloc(
            probeOrigin,
            Vector3.down,
            edgeProbeHits,
            edgeProbeHeight + edgeProbeDepth,
            edgeProbeLayers,
            QueryTriggerInteraction.Ignore
        );

        // A full buffer may have dropped the floor hit, so treat it as ground rather than mis-steer.
        if (hitCount == edgeProbeHits.Length)
        {
            return false;
        }

        // Hit order is unspecified, so check every hit rather than only the first.
        for (int i = 0; i < hitCount; i++)
        {
            // Another marble under the probe is not floor, so it must not suppress avoidance.
            if (edgeProbeHits[i].collider.GetComponentInParent<MarbleRoundState>() != null)
            {
                continue;
            }

            return false;
        }

        avoidDirection = -travelDirection.normalized;
        return true;
    }

    private bool IsStuck()
    {
        if (rb.linearVelocity.magnitude < stuckVelocityThreshold)
        {
            stuckTimer += Runner.DeltaTime;
        }
        else
        {
            stuckTimer = 0f;
        }

        return stuckTimer >= stuckTimeThreshold;
    }

    // Runtime state is plain local fields (AI only ticks on the host), so it
    // must be cleared whenever the AI is paused or a restart inherits it.
    private void ResetRuntimeState()
    {
        stuckTimer = 0f;
        randomDirection = Vector3.zero;
        randomDirectionTimer = 0f;
    }

    #endregion

    #region Target Selection

    // Re-scans for the nearest marble on an interval rather than every tick,
    // or straight away if the held target is eliminated or despawned.
    private MarbleRoundState GetCurrentTarget()
    {
        retargetTimer -= Runner.DeltaTime;

        // "is not null" skips Unity's overloaded ==, so a target that has since
        // been destroyed still counts as one we held and need to replace.
        bool hadTarget = currentTarget is not null;
        bool targetLost = currentTarget == null
            || currentTarget.State != ParticipantState.Active;

        if (retargetTimer <= 0f || (hadTarget && targetLost))
        {
            currentTarget = FindNearestActiveMarble();
            // Clamped so a zero/negative inspector value can't bring back a per-tick scan.
            retargetTimer = Mathf.Max(MinRetargetInterval, retargetInterval);
        }

        return currentTarget;
    }

    private MarbleRoundState FindNearestActiveMarble()
    {
        MarbleRoundState[] marbles =
            FindObjectsByType<MarbleRoundState>(FindObjectsSortMode.None);

        MarbleRoundState nearestMarble = null;
        float nearestDistance = Mathf.Infinity;

        foreach (MarbleRoundState marble in marbles)
        {
            if (marble == roundState)
            {
                continue;
            }

            if (marble.State != ParticipantState.Active)
            {
                continue;
            }

            float distance = Vector3.Distance(
                transform.position,
                marble.transform.position
            );

            if (distance >= nearestDistance)
            {
                continue;
            }

            nearestDistance = distance;
            nearestMarble = marble;
        }

        return nearestMarble;
    }

    #endregion

    #region Movement

    private Vector3 GetDirectionToTarget(MarbleRoundState target)
    {
        Vector3 offset = target.transform.position - transform.position;
        offset.y = 0f;
        return offset.normalized;
    }

    private Vector3 GetFallbackDirection()
    {
        Vector3 velocity = rb.linearVelocity;
        velocity.y = 0f;

        return velocity.sqrMagnitude > 0.01f
            ? velocity.normalized
            : Vector3.zero;
    }

    private void MoveTowardsTarget(MarbleRoundState target, Vector3 direction)
    {
        Vector3 offset = target.transform.position - transform.position;
        offset.y = 0f;
        float distance = offset.magnitude;

        if (distance < stoppingDistance)
        {
            return;
        }

        MoveInDirection(direction);
    }

    private void MoveRandomly()
    {
        randomDirectionTimer -= Runner.DeltaTime;

        if (randomDirectionTimer <= 0f || randomDirection == Vector3.zero)
        {
            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            randomDirection = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            randomDirectionTimer = randomDirectionInterval;
        }

        MoveInDirection(randomDirection);
    }

    private void MoveInDirection(Vector3 direction)
    {
        if (direction.sqrMagnitude < 0.0001f)
        {
            return;
        }

        Vector3 normalizedDirection = direction.normalized;

        bool accelerating = Vector3.Dot(normalizedDirection, rb.linearVelocity) > 0f;

        if (accelerating && rb.linearVelocity.magnitude >= maxSpeed)
        {
            return;
        }

        rb.AddForce(normalizedDirection * moveForce, ForceMode.Force);
    }

    #endregion
}
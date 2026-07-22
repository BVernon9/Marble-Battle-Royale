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

    #endregion

    #region Cached Components

    private Rigidbody rb;
    private MarbleRoundState roundState;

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
            return;
        }

        MarbleRoundState nearestTarget = FindNearestActiveMarble();

        if (nearestTarget == null)
        {
            return;
        }

        MoveTowardsTarget(nearestTarget);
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

    #endregion

    #region Target Selection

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

    private void MoveTowardsTarget(MarbleRoundState target)
    {
        Vector3 offset = target.transform.position - transform.position;
        offset.y = 0f;

        float distance = offset.magnitude;

        if (distance < stoppingDistance)
        {
            return;
        }

        if (rb.linearVelocity.magnitude >= maxSpeed)
        {
            return;
        }

        Vector3 direction = offset.normalized;

        rb.AddForce(
            direction * moveForce,
            ForceMode.Force
        );
    }

    #endregion
}
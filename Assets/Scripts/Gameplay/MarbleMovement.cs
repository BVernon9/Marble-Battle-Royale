using Fusion;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(MarbleRoundState))]
public class MarbleMovement : NetworkBehaviour
{
    #region Serialized Fields

    [Header("Movement Settings")]
    [SerializeField] private float moveForce = 12f;
    [SerializeField] private float maxSpeed = 8f;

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

    public override void Spawned()
    {
        if (!Object.HasInputAuthority)
        {
            return;
        }

        Camera mainCamera = Camera.main;

        if (mainCamera == null)
        {
            return;
        }

        CameraFollow cameraFollow = mainCamera.GetComponent<CameraFollow>();

        if (cameraFollow != null)
        {
            cameraFollow.SetTarget(transform);
        }
    }

    public override void FixedUpdateNetwork()
    {
        if (!CanMove())
        {
            return;
        }

        if (!GetInput(out MarbleInputData input))
        {
            return;
        }

        ApplyMovement(input.Movement);
    }

    #endregion

    #region Movement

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

    private void ApplyMovement(Vector2 movementInput)
    {
        Vector2 safeMovement = SanitiseMovementInput(movementInput);

        if (safeMovement.sqrMagnitude < 0.0001f)
        {
            return;
        }

        Vector3 movementDirection = new Vector3(
            safeMovement.x,
            0f,
            safeMovement.y
        );

        // Only block input that would add speed. Braking or steering input at
        // the cap still applies, matching AIMovement.MoveInDirection.
        bool accelerating = Vector3.Dot(movementDirection, rb.linearVelocity) > 0f;

        if (accelerating && rb.linearVelocity.magnitude >= maxSpeed)
        {
            return;
        }

        rb.AddForce(
            movementDirection * moveForce,
            ForceMode.Force
        );
    }

    // MarbleInputData.Movement arrives from the input authority, so the state
    // authority cannot trust it. NetworkSessionManager.OnInput does normalise
    // the vector, but that runs on the sending client, so a modified client
    // can put any float pair on the wire. Bounding the magnitude here is what
    // caps a single tick's force at moveForce: the maxSpeed check above only
    // gates whether force is applied once the marble is already at the cap, so
    // on its own it does nothing about one oversized tick.
    // This mirrors what AIMovement.MoveInDirection already does for the AI
    // path, which rejects a near-zero vector and normalises before applying
    // force.
    private static Vector2 SanitiseMovementInput(Vector2 rawInput)
    {
        // Non-finite components have to be rejected before any clamp, because
        // every comparison against NaN is false: a clamp on its own would pass
        // NaN straight through into rb.AddForce and poison the rigidbody for
        // every peer, not just the sender. Vector2.zero is the substitute
        // because it is exactly what an idle client sends, so a rejected input
        // behaves as no input rather than as a special case downstream.
        if (float.IsNaN(rawInput.x) ||
            float.IsInfinity(rawInput.x) ||
            float.IsNaN(rawInput.y) ||
            float.IsInfinity(rawInput.y))
        {
            return Vector2.zero;
        }

        // Clamp rather than normalise, so a sub-unit vector still means "move
        // gently" instead of being rounded up to full throttle. Honest input
        // is already normalised to 0 or 1, so this leaves it untouched.
        return Vector2.ClampMagnitude(rawInput, 1f);
    }

    #endregion
}
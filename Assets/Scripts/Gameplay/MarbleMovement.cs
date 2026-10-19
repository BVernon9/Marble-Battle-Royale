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
        Vector3 movementDirection = new Vector3(
            movementInput.x,
            0f,
            movementInput.y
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

    #endregion
}
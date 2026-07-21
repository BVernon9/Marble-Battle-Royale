using UnityEngine;
using Fusion;

public class MarbleMovement : NetworkBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveForce = 12f;
    [SerializeField] private float maxSpeed = 8f;

    private Rigidbody rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    public override void Spawned()
    {
        if (Object.HasInputAuthority)
        {
            CameraFollow cameraFollow = Camera.main.GetComponent<CameraFollow>();

            if (cameraFollow != null)
            {
                cameraFollow.SetTarget(transform);
            }
        }
    }

    public override void FixedUpdateNetwork()
    {
        if (!Object.HasStateAuthority)
        {
            return;
        }

        if (GameManager.Instance == null || !GameManager.Instance.IsReady)
        {
            return;
        }

        if (GameManager.Instance.CurrentState != GameState.InProgress)
        {
            return;
        }

        MarbleRoundState roundState = GetComponent<MarbleRoundState>();

        if (roundState == null ||
            roundState.State != MarbleRoundState.ParticipantState.Active)
        {
            return;
        }

        if (GetInput<MarbleInputData>(out MarbleInputData input))
        {
            Vector3 movementDirection = new Vector3(input.Movement.x, 0f, input.Movement.y);

            if (rb.linearVelocity.magnitude < maxSpeed)
            {
                rb.AddForce(movementDirection * moveForce, ForceMode.Force);
            }
        }
    }
}
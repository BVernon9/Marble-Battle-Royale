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

        if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.InProgress)
        {
            return;
        }

        if (GetInput<MarbleInputData>(out MarbleInputData input))
        {
            if (input.Movement != Vector2.zero)
            {
                Debug.Log($"Movement input received. Position: {transform.position}, IsKinematic: {rb.isKinematic}, Velocity: {rb.linearVelocity}");
            }
            Vector3 movementDirection = new Vector3(input.Movement.x, 0f, input.Movement.y);

            if (rb.linearVelocity.magnitude < maxSpeed)
            {
                rb.AddForce(movementDirection * moveForce, ForceMode.Force);
            }
        }
    }
}
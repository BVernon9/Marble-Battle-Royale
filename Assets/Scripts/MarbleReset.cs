using UnityEngine;
using Fusion;

public class MarbleReset : NetworkBehaviour
{
    [SerializeField] private float fallYLevel = -5f;
    [SerializeField] private Vector3 respawnPosition = new Vector3(0f, 1f, 0f);

    private Rigidbody rb;
    private bool isEliminated = false;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void Update()
    {

        if (!Object.HasStateAuthority)
        {
            return;
        }

        if (!isEliminated && transform.position.y < fallYLevel)
        {
            isEliminated = true;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.PlayerEliminated();
            }

            EliminateMarble();
        }
    }

    private void EliminateMarble()
    {
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        rb.isKinematic = true;
    }

    private void ResetMarble()
    {
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        rb.position = respawnPosition;
        rb.rotation = Quaternion.identity;

        Physics.SyncTransforms();
    }
}
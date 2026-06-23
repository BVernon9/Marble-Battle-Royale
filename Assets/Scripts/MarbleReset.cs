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

    public void ResetForNewRound()
    {
        if (!Object.HasStateAuthority)
        {
            Debug.Log($"Reset ignored. No state authority on {gameObject.name}");
            return;
        }

        Debug.Log($"Before reset position: {transform.position}");

        isEliminated = false;

        rb.isKinematic = false;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        transform.position = respawnPosition;
        transform.rotation = Quaternion.identity;

        rb.position = respawnPosition;
        rb.rotation = Quaternion.identity;

        Physics.SyncTransforms();

        Debug.Log($"After reset position: {transform.position}");
    }
}
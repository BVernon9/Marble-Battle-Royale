using UnityEngine;
using Fusion;

public class MarbleReset : NetworkBehaviour
{
    [SerializeField] private float fallYLevel = -5f;
    [SerializeField] private Vector3 respawnPosition = new Vector3(0f, 1f, 0f);
    [SerializeField] private string displayLabel = "Marble";
    public int PlayerNumber { get; private set; } = -1;

    public string PlayerLabel
    {
        get {return displayLabel; }
    }

    public void SetPlayerLabel(string label)
    {
        displayLabel = label;
    }

    public bool IsEliminated
    {
        get { return isEliminated; }
    }

    public void SetPlayerNumber(int playerNumber)
    {
        PlayerNumber = playerNumber;
    }

    private Rigidbody rb;
    private bool isEliminated = false;
    private bool resetRequested = false;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    public void SetRespawnPosition(Vector3 newRespawnPosition)
    {
        respawnPosition = newRespawnPosition;
    }

    public override void FixedUpdateNetwork()
    {
        if (!Object.HasStateAuthority)
        {
            return;
        }

        if (resetRequested)
        {
            ApplyReset();
            resetRequested = false;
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
        if (Object == null)
        {
            ApplyReset();
            return;
        }

        if (!Object.HasStateAuthority)
        {
            Debug.Log($"Reset ignored. No state authority on {gameObject.name}");
            return;
        }

        resetRequested = true;
    }

    private void ApplyReset()
    {
        isEliminated = false;

        rb.isKinematic = false;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        rb.position = respawnPosition;
        rb.rotation = Quaternion.identity;
        transform.position = respawnPosition;
        transform.rotation = Quaternion.identity;

        Physics.SyncTransforms();

        Debug.Log($"Reset marble to {respawnPosition}");
    }
}
using UnityEngine;
using Fusion;

public class MarbleRoundState : NetworkBehaviour
{
    [SerializeField] private float fallYLevel = -5f;
    [SerializeField] private Vector3 respawnPosition = new Vector3(0f, 1f, 0f);
    [SerializeField] private string displayLabel = "Marble";

    public int PlayerNumber { get; private set; } = -1;
    private RigidbodyConstraints defaultConstraints;
    private bool preRoundLockApplied = false;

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
        defaultConstraints = rb.constraints;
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

        if (GameManager.Instance == null || !GameManager.Instance.IsReady)
        {
            return;
        }

        bool isRoundInProgress = GameManager.Instance.CurrentState == GameState.InProgress;

        SetPreRoundLock(!isRoundInProgress);

        if (!isRoundInProgress)
        {
            return;
        }

        if (!isEliminated && transform.position.y < fallYLevel)
        {
            isEliminated = true;

            GameManager.Instance.PlayerEliminated();

            EliminateMarble();
        }
    }

    private void EliminateMarble()
    {
        if (!rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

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

    private void SetPreRoundLock(bool shouldLock)
    {
        if (shouldLock == preRoundLockApplied)
        {
            return;
        }

        if (shouldLock)
        {
            rb.constraints =
                RigidbodyConstraints.FreezePositionX |
                RigidbodyConstraints.FreezePositionZ |
                RigidbodyConstraints.FreezeRotationX |
                RigidbodyConstraints.FreezeRotationZ;
        }
        else
        {
            rb.constraints = defaultConstraints;
        }

        preRoundLockApplied = shouldLock;
    }
}
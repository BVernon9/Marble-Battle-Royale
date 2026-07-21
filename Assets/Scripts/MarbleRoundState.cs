using UnityEngine;
using Fusion;
using Fusion.Addons.Physics;

[RequireComponent(typeof(Rigidbody))]
public class MarbleRoundState : NetworkBehaviour
{
    [SerializeField] private float fallYLevel = -5f;
    [SerializeField] private Vector3 respawnPosition = new Vector3(0f, 1f, 0f);
    [SerializeField] private string displayLabel = "Marble";

    private NetworkRigidbody3D networkRigidbody;
    public int PlayerNumber { get; private set; } = -1;
    private RigidbodyConstraints defaultConstraints;
    private bool preRoundLockApplied = false;
    private Renderer marbleRenderer;
    public enum ParticipantState
    {
        Waiting,
        Active,
        Eliminated
    }

    [Networked, OnChangedRender(nameof(OnParticipantStateChanged))]
    public ParticipantState State { get; set; }

    public string PlayerLabel
    {
        get {return displayLabel; }
    }

    public void SetPlayerLabel(string label)
    {
        displayLabel = label;
    }

    public void SetPlayerNumber(int playerNumber)
    {
        PlayerNumber = playerNumber;
    }

    private void OnParticipantStateChanged()
    {
        UpdateStatePresentation();
    }

    private void UpdateStatePresentation()
    {
        if (marbleRenderer == null)
        {
            return;
        }

        marbleRenderer.enabled = State != ParticipantState.Eliminated;
    }

    private Rigidbody rb;
    private bool resetRequested = false;

    private void Awake()
    {
        networkRigidbody = GetComponent<NetworkRigidbody3D>();
        rb = GetComponent<Rigidbody>();
        marbleRenderer = GetComponent<Renderer>();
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

        if (State == ParticipantState.Active && transform.position.y < fallYLevel)
        {
            State = ParticipantState.Eliminated;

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
        rb.detectCollisions = false;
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

    public void ActivateForRound()
    {
        if (Object == null || !Object.HasStateAuthority)
        {
            return;
        }

        if (State == ParticipantState.Waiting)
        {
            State = ParticipantState.Active;
        }
    }

    private void ApplyReset()
    {
        State = ParticipantState.Waiting;

        rb.isKinematic = false;
        rb.detectCollisions = true;

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        networkRigidbody.Teleport(
            respawnPosition,
            Quaternion.identity
        );

        Physics.SyncTransforms();

        bool shouldLock = 
            GameManager.Instance == null ||
            GameManager.Instance.CurrentState != GameState.InProgress;

        SetPreRoundLock(shouldLock);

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

    public override void Spawned()
    {
        if (Object.HasStateAuthority)
        {
            State = ParticipantState.Waiting;
        }

        UpdateStatePresentation();
    }
}
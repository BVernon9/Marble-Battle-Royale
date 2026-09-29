using Fusion;
using Fusion.Addons.Physics;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(NetworkRigidbody3D))]
public class MarbleRoundState : NetworkBehaviour
{
    #region Serialized Fields

    [Header("Round Settings")]
    [SerializeField] private float fallYLevel = -5f;
    [SerializeField]
    private Vector3 respawnPosition =
        new Vector3(0f, 1f, 0f);

    [Header("Marble Appearance")]
    [SerializeField] private Color[] marbleColours;

    #endregion

    #region Networked Properties

    [Networked, OnChangedRender(nameof(OnParticipantStateChanged))]
    public ParticipantState State { get; set; }

    [Networked]
    public NetworkString<_16> NetworkedPlayerLabel { get; set; }

    [Networked, OnChangedRender(nameof(OnMarbleColourChanged))]
    public int MarbleColourIndex { get; set; }

    #endregion

    #region Public Properties

    public int PlayerNumber { get; private set; } = -1;
    public string PlayerLabel => NetworkedPlayerLabel.ToString();

    // Exposed so lobby UI can read the same colour palette off the
    // player prefab asset, keeping the lobby roster's colour preview
    // in sync with the actual gameplay marble colours.
    public Color[] MarbleColours => marbleColours;

    #endregion

    #region Cached Components

    private Rigidbody rb;
    private NetworkRigidbody3D networkRigidbody;
    private Renderer marbleRenderer;
    private MaterialPropertyBlock colourPropertyBlock;

    #endregion

    #region Local State

    private RigidbodyConstraints defaultConstraints;
    private bool preRoundLockApplied;
    private bool resetRequested;

    #endregion

    #region Unity and Fusion Lifecycle

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        networkRigidbody =
            GetComponent<NetworkRigidbody3D>();
        marbleRenderer = GetComponent<Renderer>();

        defaultConstraints = rb.constraints;
        colourPropertyBlock = new MaterialPropertyBlock();
    }

    public override void Spawned()
    {
        if (Object.HasStateAuthority)
        {
            if (NetworkedPlayerLabel.Length == 0)
            {
                NetworkedPlayerLabel = "Player";
            }
            State = ParticipantState.Waiting;
        }

        if (Object.HasInputAuthority)
        {
            SettingsManager settings = SettingsManager.Instance;

            string requestedName = settings != null
                ? settings.DisplayName
                : "Player";

            int requestedColourIndex = settings != null
                ? settings.MarbleColourIndex
                : 0;

            RpcSubmitMarbleColour(requestedColourIndex);
            RpcSubmitPlayerLabel(requestedName);
        }

        ApplyMarbleColour();
        UpdateStatePresentation();
    }

    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    private void RpcSubmitPlayerLabel(NetworkString<_16> requestedLabel)
    {
        string cleanedName = requestedLabel.ToString().Trim();

        if (string.IsNullOrWhiteSpace(cleanedName) ||
                cleanedName == "Player")
        {
            return;
        }

        SetPlayerLabel(cleanedName);
    }

    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    private void RpcSubmitMarbleColour(int requestedIndex)
    {
        SetMarbleColourIndex(requestedIndex);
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

        GameManager gameManager = GameManager.Instance;

        if (gameManager == null || !gameManager.IsReady)
        {
            return;
        }

        bool isRoundInProgress =
            gameManager.CurrentState ==
            GameState.InProgress;

        SetPreRoundLock(!isRoundInProgress);

        if (!isRoundInProgress)
        {
            return;
        }

        TryEliminate();
    }

    #endregion

    #region Public Configuration

    public void SetPlayerLabel(string label)
    {
        if (Object == null || !Object.HasStateAuthority) { return; }

        NetworkedPlayerLabel = label;
    }

    public void SetMarbleColourIndex(int colourIndex)
    {
        if (Object == null ||
            !Object.HasStateAuthority ||
            marbleColours == null ||
            marbleColours.Length == 0) { return;  }

        int safeIndex = Mathf.Clamp(
            colourIndex,
            0,
            marbleColours.Length - 1 
        );

        MarbleColourIndex = safeIndex;
    }

    public void SetPlayerNumber(int playerNumber)
    {
        PlayerNumber = playerNumber;
    }

    public void SetRespawnPosition(
        Vector3 newRespawnPosition
    )
    {
        respawnPosition = newRespawnPosition;
    }

    private void OnMarbleColourChanged()
    {
        ApplyMarbleColour();
    }

    #endregion

    #region Round State

    public void ActivateForRound()
    {
        if (Object == null ||
            !Object.HasStateAuthority)
        {
            return;
        }

        if (State == ParticipantState.Waiting)
        {
            State = ParticipantState.Active;
        }
    }

    public void ReturnToWaiting()
    {
        if (Object == null ||
            !Object.HasStateAuthority)
        {
            return;
        }

        State = ParticipantState.Waiting;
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
            return;
        }

        State = ParticipantState.Waiting;
        resetRequested = true;
    }

    private void TryEliminate()
    {
        if (State != ParticipantState.Active)
        {
            return;
        }

        if (transform.position.y >= fallYLevel)
        {
            return;
        }

        State = ParticipantState.Eliminated;

        EliminateMarble();

        GameManager gameManager = GameManager.Instance;

        if (gameManager == null)
        {
            Debug.LogWarning(
                "Marble eliminated with no GameManager present; " +
                "the elimination was not counted."
            );
            return;
        }

        gameManager.PlayerEliminated();
    }

    #endregion

    #region Physics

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

    private void ApplyReset()
    {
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
            GameManager.Instance.CurrentState !=
                GameState.InProgress;

        SetPreRoundLock(shouldLock);
    }

    private void SetPreRoundLock(bool shouldLock)
    {
        if (shouldLock == preRoundLockApplied)
        {
            return;
        }

        rb.constraints = shouldLock
            ? RigidbodyConstraints.FreezePositionX |
              RigidbodyConstraints.FreezePositionZ |
              RigidbodyConstraints.FreezeRotationX |
              RigidbodyConstraints.FreezeRotationZ
            : defaultConstraints;

        preRoundLockApplied = shouldLock;
    }

    #endregion

    #region Presentation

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

        marbleRenderer.enabled =
            State != ParticipantState.Eliminated;
    }

    private void ApplyMarbleColour()
    {
        if (marbleRenderer == null ||
            marbleColours == null ||
            marbleColours.Length == 0) { return; }

        int safeIndex = Mathf.Clamp(
            MarbleColourIndex,
            0,
            marbleColours.Length - 1
            );

        marbleRenderer.GetPropertyBlock(colourPropertyBlock);

        colourPropertyBlock.SetColor(
            "_BaseColor",
            marbleColours[safeIndex]);

        marbleRenderer.SetPropertyBlock(colourPropertyBlock);   
    }

    #endregion
}

public enum ParticipantState
{
    Waiting,
    Active,
    Eliminated
}
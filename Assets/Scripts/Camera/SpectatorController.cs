using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CameraFollow))]
public class SpectatorController : MonoBehaviour
{
    // Scene-wide searches (FindObjectsByType) are retried at most this often
    // while they keep coming back empty, instead of every frame.
    private const float SearchRetryIntervalSeconds = 0.25f;

    #region Public Properties

    public enum SpectatorMode
    {
        Inactive,
        AwaitingInput,
        Spectating
    }

    public enum SpectatorReason
    {
        None,
        Eliminated,
        WaitingForSpawn
    }

    public SpectatorMode Mode { get; private set; }
    public SpectatorReason Reason { get; private set; }
    public bool IsSpectating => Mode == SpectatorMode.Spectating;
    public MarbleRoundState CurrentTarget { get; private set; }

    #endregion

    #region Cached Components

    private CameraFollow cameraFollow;

    #endregion

    #region Local References

    private MarbleRoundState localMarble;
    private readonly List<MarbleRoundState> activeTargets = new();

    #endregion

    #region Local State

    private int currentTargetIndex = -1;
    private float nextLocalMarbleSearchTime;
    private float nextTargetSearchTime;

    #endregion

    #region Unity Lifecycle

    private void Awake()
    {
        cameraFollow = GetComponent<CameraFollow>();
    }

    private void Update()
    {
        GameManager gameManager = GameManager.Instance;

        if (gameManager == null || !gameManager.IsReady)
        {
            return;
        }

        NetworkSessionManager sessionManager = NetworkSessionManager.Instance;
        bool isWaitingForSpawn =
            sessionManager != null &&
            sessionManager.IsLocalPlayerWaitingForSpawn;

        if (isWaitingForSpawn)
        {
            HandleWaitingPlayerSpectating();
            return;
        }

        if (localMarble == null)
        {
            FindLocalMarble();
            return;
        }

        bool shouldSpectate =
            gameManager.CurrentState == GameState.InProgress &&
            localMarble.State == ParticipantState.Eliminated;

        if (shouldSpectate && Mode == SpectatorMode.Inactive)
        {
            Reason = SpectatorReason.Eliminated;
            Mode = SpectatorMode.AwaitingInput;
        }
        else if (!shouldSpectate &&
                 Mode != SpectatorMode.Inactive)
        {
            ExitSpectatorMode();
        }

        switch (Mode)
        {
            case SpectatorMode.AwaitingInput:
                HandleStartSpectatingInput();
                break;

            case SpectatorMode.Spectating:
                ValidateCurrentTarget();
                HandleCycleInput();
                break;
        }
    }

    #endregion

    #region Local Player Lookup

    private void FindLocalMarble()
    {
        if (Time.time < nextLocalMarbleSearchTime)
        {
            return;
        }

        nextLocalMarbleSearchTime = Time.time + SearchRetryIntervalSeconds;

        MarbleRoundState[] marbles =
            FindObjectsByType<MarbleRoundState>(
                FindObjectsSortMode.None
            );

        foreach (MarbleRoundState marble in marbles)
        {
            if (marble.Object == null)
            {
                continue;
            }

            if (!marble.Object.HasInputAuthority)
            {
                continue;
            }

            localMarble = marble;
            
            if (Reason == SpectatorReason.WaitingForSpawn)
            {
                ExitSpectatorMode();
            }
            else
            {
                cameraFollow.SetTarget(localMarble.transform);
            }

            return;
        }
    }

    #endregion

    #region Spectator State

    private void EnterSpectatorMode()
    {
        RefreshActiveTargets();

        if (activeTargets.Count == 0)
        {
            return;
        }

        Mode = SpectatorMode.Spectating;
        SetTarget(0);
    }

    private void ExitSpectatorMode()
    {
        Mode = SpectatorMode.Inactive;
        Reason = SpectatorReason.None;
        CurrentTarget = null;
        currentTargetIndex = -1;
        nextTargetSearchTime = 0f;
        activeTargets.Clear();

        if (localMarble != null)
        {
            cameraFollow.SetTarget(localMarble.transform);
        }
    }

    private void HandleWaitingPlayerSpectating()
    {
        Reason = SpectatorReason.WaitingForSpawn;

        if (Mode != SpectatorMode.Spectating &&
            Time.time >= nextTargetSearchTime)
        {
            EnterSpectatorMode();

            if (Mode != SpectatorMode.Spectating)
            {
                nextTargetSearchTime = Time.time + SearchRetryIntervalSeconds;
            }
        }

        if (Mode == SpectatorMode.Spectating)
        {
            ValidateCurrentTarget();
            HandleCycleInput();
        }
    }

    #endregion

    #region Target Management

    private void RefreshActiveTargets()
    {
        activeTargets.Clear();

        MarbleRoundState[] marbles =
            FindObjectsByType<MarbleRoundState>(
                FindObjectsSortMode.None
            );

        foreach (MarbleRoundState marble in marbles)
        {
            if (marble == localMarble)
            {
                continue;
            }

            if (marble.State != ParticipantState.Active)
            {
                continue;
            }

            activeTargets.Add(marble);
        }
    }

    private void ValidateCurrentTarget()
    {
        if (CurrentTarget != null &&
            CurrentTarget.State == ParticipantState.Active)
        {
            return;
        }

        if (Time.time < nextTargetSearchTime)
        {
            return;
        }

        RefreshActiveTargets();

        if (activeTargets.Count == 0)
        {
            nextTargetSearchTime = Time.time + SearchRetryIntervalSeconds;
            CurrentTarget = null;
            currentTargetIndex = -1;
            cameraFollow.SetTarget(null);
            return;
        }

        SetTarget(0);
    }

    private void SetTarget(int targetIndex)
    {
        if (activeTargets.Count == 0)
        {
            return;
        }

        currentTargetIndex = targetIndex;
        CurrentTarget = activeTargets[currentTargetIndex];

        cameraFollow.SetTarget(CurrentTarget.transform);
    }

    #endregion

    #region Input

    private void HandleStartSpectatingInput()
    {
        if (Keyboard.current == null)
        {
            return;
        }

        if (Keyboard.current.xKey.wasPressedThisFrame)
        {
            EnterSpectatorMode();
        }
    }
    private void HandleCycleInput()
    {
        if (Keyboard.current == null)
        {
            return;
        }

        bool cyclePrevious =
            Keyboard.current.qKey.wasPressedThisFrame ||
            Keyboard.current.leftArrowKey.wasPressedThisFrame;

        bool cycleNext =
            Keyboard.current.eKey.wasPressedThisFrame ||
            Keyboard.current.rightArrowKey.wasPressedThisFrame;

        if (cyclePrevious)
        {
            CycleTarget(-1);
        }
        else if (cycleNext)
        {
            CycleTarget(1);
        }
    }

    private void CycleTarget(int direction)
    {
        RefreshActiveTargets();

        if (activeTargets.Count == 0)
        {
            return;
        }

        int currentIndex = activeTargets.IndexOf(CurrentTarget);

        if (currentIndex < 0)
        {
            currentIndex = 0;
        }

        int nextIndex =
            (currentIndex + direction + activeTargets.Count) %
            activeTargets.Count;

        SetTarget(nextIndex);
    }

    #endregion
}
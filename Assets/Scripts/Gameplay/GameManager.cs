using System;
using System.Collections.Generic;
using Fusion;
using UnityEngine;

public class GameManager : NetworkBehaviour
{
    public event Action<GameState> OnStateChanged;

    #region Serialized Fields

    [Header("Round Settings")]
    [SerializeField] private float countdownSeconds = 10f;

    #endregion

    #region Singleton

    public static GameManager Instance { get; private set; }

    #endregion

    #region Networked Properties

    [Networked, OnChangedRender(nameof(OnStateRender))]
    public GameState CurrentState { get; private set; }

    [Networked]
    public float RoundElapsedTime { get; private set; }

    [Networked]
    public float CountdownTimeRemaining { get; private set; }

    [Networked]
    public int PlayersRemaining { get; private set; }

    [Networked]
    public int WinningPlayerNumber { get; private set; } = -1;

    [Networked]
    public NetworkString<_16> WinningPlayerLabel { get; private set; }

    #endregion

    private void OnStateRender()
    {
        OnStateChanged?.Invoke(CurrentState);
    }

    #region Public Properties

    public bool IsReady { get; private set; }

    #endregion

    #region Local State

    // Host-only request flag, consumed in FixedUpdateNetwork (same
    // pattern as MarbleRoundState.resetRequested). Set when a marble
    // is eliminated so the round is only evaluated once every
    // marble's fall check for the tick has run, rather than inside
    // whichever elimination callback happened to run first.
    private bool eliminationPending;

    // Marbles reported via ParticipantLeft whose GameObject may still
    // exist until end-of-frame. See FindAllMarbles().
    private readonly HashSet<MarbleRoundState> departedMarbles =
        new HashSet<MarbleRoundState>();

    #endregion

    #region Unity and Fusion Lifecycle

    private void Awake()
    {
        Instance = this;
    }

    public override void Spawned()
    {
        if (Object.HasStateAuthority)
        {
            InitialiseRoundState();
        }

        IsReady = true;
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        // Guard against a stale Despawned() call (e.g. from an old
        // session's object) clobbering a newer, still-valid Instance.
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public override void FixedUpdateNetwork()
    {
        if (!CanModifyState())
        {
            return;
        }

        ResolvePendingEliminations();
        UpdateCountdown();
        UpdateRoundTimer();
    }

    #endregion

    #region Initialisation

    private void InitialiseRoundState()
    {
        CurrentState = GameState.Waiting;
        RoundElapsedTime = 0f;
        CountdownTimeRemaining = 0f;
        PlayersRemaining = 0;
        WinningPlayerNumber = -1;
        WinningPlayerLabel = default;
    }

    #endregion

    #region Authority Helpers

    private bool CanModifyState()
    {
        return IsReady &&
               Object != null &&
               Object.HasStateAuthority;
    }

    private void SetState(GameState newState)
    {
        if (!CanModifyState())
        {
            return;
        }

        CurrentState = newState;
    }

    #endregion

    #region Round Timing

    private void UpdateCountdown()
    {
        if (CurrentState != GameState.Countdown)
        {
            return;
        }

        CountdownTimeRemaining -= Runner.DeltaTime;

        if (CountdownTimeRemaining > 0f)
        {
            return;
        }

        CountdownTimeRemaining = 0f;
        SetState(GameState.InProgress);
    }

    private void UpdateRoundTimer()
    {
        if (CurrentState != GameState.InProgress)
        {
            return;
        }

        RoundElapsedTime += Runner.DeltaTime;
    }

    #endregion

    #region Round Flow

    public void StartCountdown()
    {
        StartCountdown(null);
    }

    // excludedMarble: a marble whose Despawn() call is still in flight
    // this frame (see CancelCountdown). Unity defers actual GameObject
    // destruction to end-of-frame, so FindObjectsByType can still
    // return it here even though it is no longer a real participant -
    // it must not be counted or reactivated.
    private void StartCountdown(MarbleRoundState excludedMarble)
    {
        if (!CanModifyState())
        {
            return;
        }

        if (CurrentState != GameState.Waiting &&
            CurrentState != GameState.RoundOver)
        {
            return;
        }

        MarbleRoundState[] marbles = FindAllMarbles();
        int eligibleCount = CountMarblesExcluding(excludedMarble);

        if (eligibleCount < 2)
        {
            Debug.LogWarning(
                "Cannot start round: " +
                "waiting for at least two marbles."
            );

            return;
        }

        WinningPlayerNumber = -1;
        RoundElapsedTime = 0f;
        CountdownTimeRemaining = countdownSeconds;
        PlayersRemaining = eligibleCount;
        WinningPlayerLabel = default;

        foreach (MarbleRoundState marble in marbles)
        {
            if (marble == excludedMarble)
            {
                continue;
            }

            marble.ActivateForRound();
        }

        SetState(GameState.Countdown);
    }

    private void EndRound(
        MarbleRoundState excludedMarble = null
    )
    {
        MarbleRoundState winner =
            FindWinner(excludedMarble);

        WinningPlayerLabel =
            winner != null
                ? winner.NetworkedPlayerLabel
                : default;

        SetState(GameState.RoundOver);
    }

    public void RestartRound()
    {
        if (!CanModifyState())
        {
            return;
        }

        if (CurrentState != GameState.RoundOver)
        {
            return;
        }

        if (SpawnManager.Instance != null)
        {
            SpawnManager.Instance.RandomiseMarbleRespawns();
        }

        MarbleRoundState[] marbles = FindAllMarbles();

        foreach (MarbleRoundState marble in marbles)
        {
            marble.ResetForNewRound();
        }

        WinningPlayerNumber = -1;
        RoundElapsedTime = 0f;
        CountdownTimeRemaining = 0f;
        PlayersRemaining = 0;
        WinningPlayerLabel = default;

        SetState(GameState.Waiting);

        NetworkSessionManager.Instance?.SpawnPendingPlayers();
        StartCountdown();
    }

    private void CancelCountdown(MarbleRoundState leavingMarble)
    {
        MarbleRoundState[] marbles = FindAllMarbles();

        foreach (MarbleRoundState marble in marbles)
        {
            if (marble == leavingMarble)
            {
                continue;
            }

            marble.ReturnToWaiting();
        }

        CountdownTimeRemaining = 0f;
        PlayersRemaining = 0;

        SetState(GameState.Waiting);

        NetworkSessionManager.Instance?.SpawnPendingPlayers();
        StartCountdown(leavingMarble);
    }

    #endregion

    #region Participant Events

    public void PlayerEliminated()
    {
        if (!CanModifyState())
        {
            return;
        }

        if (CurrentState != GameState.InProgress)
        {
            return;
        }

        eliminationPending = true;
    }

    // GameManager's FixedUpdateNetwork order relative to the marbles
    // is not controlled. If it runs after them, this resolves the
    // same tick; if before, it resolves at the start of the next
    // tick, before any marble has run again. Either way every
    // elimination from the tick is counted before a winner is
    // picked, so marbles that fall together are treated the same.
    private void ResolvePendingEliminations()
    {
        if (!eliminationPending)
        {
            return;
        }

        eliminationPending = false;

        if (CurrentState != GameState.InProgress)
        {
            return;
        }

        RecalculateActiveParticipants();
    }

    public void ParticipantLeft(
        MarbleRoundState leavingMarble
    )
    {
        if (!CanModifyState())
        {
            return;
        }

        if (leavingMarble != null)
        {
            departedMarbles.Add(leavingMarble);
        }

        switch (CurrentState)
        {
            case GameState.Countdown:
                int remainingMarbles =
                    CountMarblesExcluding(leavingMarble);

                if (remainingMarbles < 2)
                {
                    CancelCountdown(leavingMarble);
                }
                else
                {
                    PlayersRemaining = remainingMarbles;
                }

                break;

            case GameState.InProgress:
                RecalculateActiveParticipants(
                    leavingMarble
                );
                break;
        }
    }

    public void SetPlayersRemaining(int playerCount)
    {
        if (!CanModifyState())
        {
            return;
        }

        PlayersRemaining = playerCount;
    }

    private void RecalculateActiveParticipants(
        MarbleRoundState excludedMarble = null
    )
    {
        PlayersRemaining =
            CountActiveMarblesExcluding(
                excludedMarble
            );

        if (PlayersRemaining <= 1)
        {
            EndRound(excludedMarble);
        }
    }

    #endregion

    #region Participant Queries

    private int CountActiveMarbles()
    {
        MarbleRoundState[] marbles = FindAllMarbles();
        int activeCount = 0;

        foreach (MarbleRoundState marble in marbles)
        {
            if (marble.State == ParticipantState.Active)
            {
                activeCount++;
            }
        }

        return activeCount;
    }

    private int CountMarblesExcluding(
        MarbleRoundState excludedMarble
    )
    {
        MarbleRoundState[] marbles = FindAllMarbles();
        int count = 0;

        foreach (MarbleRoundState marble in marbles)
        {
            if (marble == excludedMarble)
            {
                continue;
            }

            count++;
        }

        return count;
    }

    private int CountActiveMarblesExcluding(
        MarbleRoundState excludedMarble = null
    )
    {
        MarbleRoundState[] marbles = FindAllMarbles();
        int activeCount = 0;

        foreach (MarbleRoundState marble in marbles)
        {
            if (marble == excludedMarble)
            {
                continue;
            }

            if (marble.State == ParticipantState.Active)
            {
                activeCount++;
            }
        }

        return activeCount;
    }

    private MarbleRoundState FindWinner(
        MarbleRoundState excludedMarble = null
    )
    {
        MarbleRoundState[] marbles = FindAllMarbles();

        foreach (MarbleRoundState marble in marbles)
        {
            if (marble == excludedMarble)
            {
                continue;
            }

            if (marble.State == ParticipantState.Active)
            {
                return marble;
            }
        }

        return null;
    }

    // Returns every marble that is still a real participant.
    // Unity defers GameObject destruction to end-of-frame, so a marble
    // despawned earlier this frame can still be found by the scene
    // scan. Marbles reported through ParticipantLeft, or whose
    // NetworkObject is no longer valid, are filtered out so later
    // callers in the same frame (eliminations, countdown) don't count
    // them.
    private MarbleRoundState[] FindAllMarbles()
    {
        MarbleRoundState[] found =
            FindObjectsByType<MarbleRoundState>(
                FindObjectsSortMode.None
            );

        // Forget departed marbles Unity has now destroyed.
        departedMarbles.RemoveWhere(m => m == null);

        List<MarbleRoundState> participants =
            new List<MarbleRoundState>(found.Length);

        foreach (MarbleRoundState marble in found)
        {
            if (departedMarbles.Contains(marble))
            {
                continue;
            }

            if (marble.Object == null || !marble.Object.IsValid)
            {
                continue;
            }

            participants.Add(marble);
        }

        return participants.ToArray();
    }

    #endregion
}

public enum GameState
{
    Waiting,
    Countdown,
    InProgress,
    RoundOver
}
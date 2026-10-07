using Fusion;
using UnityEngine;

// Fusion 2 orders FixedUpdateNetwork by Unity script execution order
// ([OrderAfter] was removed in Fusion 2). Running after the default
// order (0) means every MarbleRoundState fall check for a tick has
// finished before GameManager evaluates the round that same tick.
[DefaultExecutionOrder(100)]
public class GameManager : NetworkBehaviour
{
    #region Serialized Fields

    [Header("Round Settings")]
    [SerializeField] private float countdownSeconds = 10f;

    #endregion

    #region Singleton

    public static GameManager Instance { get; private set; }

    #endregion

    #region Networked Properties

    [Networked]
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

    #region Public Properties

    public bool IsReady { get; private set; }

    #endregion

    #region Local State

    // Set by PlayerEliminated() and consumed in FixedUpdateNetwork.
    // Deferring the round check means every marble's own fall check
    // has run before the round is decided, so two marbles falling in
    // the same tick are both eliminated instead of the winner depending
    // on which marble Fusion happened to update first.
    private bool roundEvaluationRequested;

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

    public override void FixedUpdateNetwork()
    {
        if (!CanModifyState())
        {
            return;
        }

        UpdateCountdown();
        EvaluateRequestedRoundEnd();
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

        roundEvaluationRequested = true;
    }

    private void EvaluateRequestedRoundEnd()
    {
        if (!roundEvaluationRequested)
        {
            return;
        }

        roundEvaluationRequested = false;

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

    private static MarbleRoundState[] FindAllMarbles()
    {
        return FindObjectsByType<MarbleRoundState>(
            FindObjectsSortMode.None
        );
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
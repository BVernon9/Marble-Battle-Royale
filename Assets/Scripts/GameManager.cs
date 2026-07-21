using UnityEngine;
using UnityEngine.InputSystem;
using Fusion;

public class GameManager : NetworkBehaviour
{
    [SerializeField] private float countdownSeconds = 3f;

    [Networked] public GameState CurrentState { get; private set; }
    [Networked] public float RoundElapsedTime { get; private set; }
    [Networked] public float CountdownTimeRemaining { get; private set; }
    [Networked] public int PlayersRemaining { get; private set; }
    [Networked] public int WinningPlayerNumber { get; private set; } = -1;

    public bool IsReady { get; private set; } = false;
    public static GameManager Instance { get; private set; }

    private void Awake()
    {
        Instance = this;
    }

    public override void Spawned()
    {
        if (Object.HasStateAuthority)
        {
            CurrentState = GameState.Waiting;
            CountdownTimeRemaining = 0f;
            RoundElapsedTime = 0f;
            PlayersRemaining = 0;
            WinningPlayerNumber = -1;
        }

        IsReady = true;
    }

    private bool CanModifyState()
    {
        return IsReady && Object != null && Object.HasStateAuthority;
    }

    public override void FixedUpdateNetwork()
    {
        if (!CanModifyState())
        {
            return;
        }

        if (CurrentState == GameState.Countdown)
        {
            CountdownTimeRemaining -= Runner.DeltaTime;

            if (CountdownTimeRemaining <= 0f)
            {
                CountdownTimeRemaining = 0f;
                SetState(GameState.InProgress);
            }
        }

        if (CurrentState == GameState.InProgress)
        {
            RoundElapsedTime += Runner.DeltaTime;
        }
    }

    void Update()
    {
        if (!IsReady || Object == null)
        {
            return;
        }

        if (Keyboard.current == null)
        {
            return;
        }

        if (BasicNetworkManager.Instance == null || !BasicNetworkManager.Instance.IsServer)
        {
            return;
        }

        if (Keyboard.current.cKey.wasPressedThisFrame)
        {
            StartCountdown();
        }

        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            RestartRound();
        }
    }

    private void SetState(GameState newState)
    {
        if (!CanModifyState())
        {
            return;
        }

        CurrentState = newState;
        Debug.Log($"Game state changed to: {CurrentState}");
    }

    public void StartCountdown()
    {
        if (!Object.HasStateAuthority)
        {
            return;
        }

        if (CurrentState != GameState.Waiting && CurrentState != GameState.RoundOver)
        {
            return;
        }

        WinningPlayerNumber = -1;

        MarbleRoundState[] marbles = FindObjectsByType<MarbleRoundState>(FindObjectsSortMode.None);

        if (marbles.Length < 2)
        {
            Debug.Log("Cannot start round: waiting for at least 2 marbles.");
            return;
        }

        foreach (MarbleRoundState marble in marbles)
        {
            marble.ResetForNewRound();
        }

        RoundElapsedTime = 0f;
        CountdownTimeRemaining = countdownSeconds;
        PlayersRemaining = marbles.Length;

        SetState(GameState.Countdown);
    }

    public void SetPlayersRemaining(int playerCount)
    {
        if (!CanModifyState())
        {
            return;
        }

        PlayersRemaining = playerCount;
        Debug.Log($"Players remaining: {PlayersRemaining}");
    }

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

        PlayersRemaining = CountActiveMarbles();
        Debug.Log($"Player Eliminated. Players remaining: {PlayersRemaining}");

        if (PlayersRemaining <= 1)
        {
            EndRound();
        }
    }

    private int CountActiveMarbles()
    {
        MarbleRoundState[] marbles = FindObjectsByType<MarbleRoundState>(FindObjectsSortMode.None);

        int activeCount = 0;

        foreach (MarbleRoundState marble in marbles)
        {
            if (marble.State == MarbleRoundState.ParticipantState.Active)
            {
                activeCount++;
            }
        }

        return activeCount;
    }

    private void EndRound()
    {
        SetState(GameState.RoundOver);

        MarbleRoundState winner = FindWinner();

        if (winner != null)
        {
            WinningPlayerNumber = winner.PlayerNumber;
        }
        else
        {
            WinningPlayerNumber = -1;
        }
    }

    private MarbleRoundState FindWinner()
    {
        MarbleRoundState[] marbles = FindObjectsByType<MarbleRoundState>(FindObjectsSortMode.None);

        foreach (MarbleRoundState marble in marbles)
        {
            if (marble.State == MarbleRoundState.ParticipantState.Active)
            {
                return marble;
            }
        }

        return null;
    }

    private void RestartRound()
    {
        if (!CanModifyState())
        {
            return;
        }

        if (SpawnManager.Instance != null)
        {
            SpawnManager.Instance.RandomiseMarbleRespawns();
        }

        MarbleRoundState[] marbles = FindObjectsByType<MarbleRoundState>(FindObjectsSortMode.None);
        foreach (MarbleRoundState marble in marbles)
        {
            marble.ResetForNewRound();
        }

        Debug.Log($"Restarting round. Found {marbles.Length} marbles.");

        WinningPlayerNumber = -1;
        RoundElapsedTime = 0f;
        CountdownTimeRemaining = 0f;

        SetPlayersRemaining(marbles.Length);
        SetState(GameState.Waiting);
    }
}

public enum GameState{
    Waiting,
    Countdown,
    InProgress,
    RoundOver
}


using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using Fusion;

public class GameManager : NetworkBehaviour
{
    [SerializeField] private float countdownSeconds = 3f;
    [SerializeField] private int playersRemaining = 0;

    [Networked] public GameState CurrentState { get; private set; }
    [Networked] public float RoundElapsedTime { get; private set; }
    [Networked] public float CountdownTimeRemaining { get; private set; }
    [Networked] public int PlayersRemaining { get; private set; }

    public int PlayersRemaining
    {
        get { return playersRemaining; }
    }

    public static GameManager Instance;

    void Awake() {
        Instance = this;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        CurrentState = GameState.Waiting;
        Debug.Log("Game state: Waiting");
    }

    public override void FixedUpdateNetwork()
    {
        if (!Object.HasStateAuthority)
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
        if (CurrentState == GameState.InProgress)
        {
            RoundElapsedTime += Time.deltaTime;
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

    private int CountMarbles()
    {
        return FindObjectsByType<MarbleRoundState>(FindObjectsSortMode.None).Length;
    }

    private void SetState(GameState newState)
    {
        if (!Object.HasStateAuthority)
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

        int marbleCount = CountMarbles();

        if (marbleCount < 2)
        {
            Debug.Log("Cannot start round: waiting for at least 2 marbles.");
            return;
        }

        RoundElapsedTime = 0f;
        CountdownTimeRemaining = countdownSeconds;
        PlayersRemaining = marbleCount;

        SetState(GameState.Countdown);
    }

    public void SetPlayersRemaining(int playerCount)
    {
        playersRemaining = playerCount;
        Debug.Log($"Players remaining: {playersRemaining}");
    }

    public void PlayerEliminated()
    {
        if (!Object.HasStateAuthority)
        {
            return;
        }
        
        if (CurrentState != GameState.InProgress)
        {
            return;
        }

        playersRemaining--;
        Debug.Log($"Player Eliminated. Players remaining: {playersRemaining}");

        if (playersRemaining <= 1)
        {
            EndRound();
        }
    }

    private void EndRound()
    {
        SetState(GameState.RoundOver);

        MarbleRoundState winner = FindWinner();

        if (winner != null)
        {
            RoundResultMessage = $"Winner: {winner.PlayerLabel}";
        }
        else
        {
            RoundResultMessage = "Winner: Unknown";
        }
    }

    private MarbleRoundState FindWinner()
    {
        MarbleRoundState[] marbles = FindObjectsByType<MarbleRoundState>(FindObjectsSortMode.None);

        foreach (MarbleRoundState marble in marbles)
        {
            if (!marble.IsEliminated)
            {
                return marble;
            }
        }

        return null;
    }

    private void RestartRound()
    {
        if (!Object.HasStateAuthority)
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


using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class GameManager : MonoBehaviour
{
    [SerializeField] private float countdownSeconds = 3f;
    [SerializeField] private int playersRemaining = 0;
    public float RoundElapsedTime { get; private set; }
    public float CountdownTimeRemaining { get; private set; }  
    public string RoundResultMessage { get; private set; } = "";

    public int PlayersRemaining
    {
        get { return playersRemaining; }
    }

    public static GameManager Instance;

    public GameState CurrentState { get; private set; }

    void Awake() {
        Instance = this;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        CurrentState = GameState.Waiting;
        Debug.Log("Game state: Waiting");
    }

    // Update is called once per frame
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
        CurrentState = newState;
        Debug.Log($"Game state changed to: {CurrentState}");
    }

    public void StartCountdown()
    {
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

        RoundResultMessage = "";
        RoundElapsedTime = 0f;
        SetPlayersRemaining(CountMarbles());
        StartCoroutine(CountdownRoutine());
    }

    private IEnumerator CountdownRoutine()
    {
        SetState(GameState.Countdown);

        CountdownTimeRemaining = countdownSeconds;

        while (CountdownTimeRemaining > 0f)
        {
            CountdownTimeRemaining -= Time.deltaTime;
            yield return null;
        }

        CountdownTimeRemaining = 0f;

        SetState(GameState.InProgress);
    }

    public void SetPlayersRemaining(int playerCount)
    {
        playersRemaining = playerCount;
        Debug.Log($"Players remaining: {playersRemaining}");
    }

    public void PlayerEliminated()
    {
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


using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class GameManager : MonoBehaviour
{
    [SerializeField] private float countdownSeconds = 3f;
    [SerializeField] private int playersRemaining = 0;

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
            SetState(GameState.Waiting);
        }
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

        SetPlayersRemaining(2);
        StartCoroutine(CountdownRoutine());
    }

    private IEnumerator CountdownRoutine()
    {
        SetState(GameState.Countdown);

        yield return new WaitForSeconds(countdownSeconds);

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
    }
}

public enum GameState{
    Waiting,
    Countdown,
    InProgress,
    RoundOver
}

//When game starts, state = Waiting
//When players in, state = countdown, wait 3 seconds
//Then: state = InProgress, allow player movement
//During round: if marble falls off (behaviour already present in marble reset), mark eliminated, reduce players remaining
//if players remaining <= 1: state=roundover, choose winner, stop movement, show winner.
//After delay, reset marbles start again.


using UnityEngine;

public class GameManager : MonoBehaviour
{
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
        
    }

    private void SetState(GameState newState)
    {
        CurrentState = newState;
        Debug.Log($"Game state changed to: {CurrentState}");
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


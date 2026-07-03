using TMPro;
using UnityEngine;

public class GameHUD : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI infoText;  
    [SerializeField] private TextMeshProUGUI timeText;

    private void Update()
    {
        if (GameManager.Instance == null)
        {
            return;
        }

        UpdateInfoText();
        UpdateTimeText();
    }

    private void UpdateTimeText()
    {
        switch (GameManager.Instance.CurrentState)
        {
            case GameState.Waiting:
                timeText.text = "Press C to Start";
                break;

            case GameState.Countdown:
                int countdownDisplay = Mathf.CeilToInt(GameManager.Instance.CountdownTimeRemaining);
                timeText.text = $"Starting in: {countdownDisplay}";
                break;

            case GameState.InProgress:
                int elapsedSeconds = Mathf.FloorToInt(GameManager.Instance.RoundElapsedTime);
                int minutes = elapsedSeconds / 60;
                int seconds = elapsedSeconds % 60;

                timeText.text = $"Time: {minutes:00}:{seconds:00}";
                break;

            case GameState.RoundOver:
                timeText.text = "R to Restart";
                break;
        }
    }
    private void UpdateInfoText()
    {
        infoText.text =
            $"Players: {GameManager.Instance.PlayersRemaining}\n" +
            $"State: {GameManager.Instance.CurrentState}\n" +
            "Objective: Knock opponents off";
    }
}
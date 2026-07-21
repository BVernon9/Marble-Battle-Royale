using TMPro;
using UnityEngine;

public class GameHUD : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI infoText;  
    [SerializeField] private TextMeshProUGUI timeText;

    [SerializeField] private GameObject roundOverPanel;
    [SerializeField] private TextMeshProUGUI roundOverText;

    [SerializeField] private GameObject eliminatedPanel;
    [SerializeField] private TextMeshProUGUI eliminatedText;

    private MarbleRoundState localMarble;

    private void Awake()
    {
        if (roundOverPanel != null)
        {
            roundOverPanel.SetActive(false);
        }

        if (eliminatedPanel != null)
        {
            eliminatedPanel.SetActive(false);
        }
    }

    private void Update()
    {
        if (GameManager.Instance == null || !GameManager.Instance.IsReady)
        {
            return;
        }

        if (localMarble == null)
        {
            FindLocalMarble();
        }

        UpdateInfoText();
        UpdateTimeText();
        UpdateEliminatedPanel();
        UpdateRoundOverPanel();
    }

    private void FindLocalMarble()
    {
        MarbleRoundState[] marbles =
            FindObjectsByType<MarbleRoundState>(FindObjectsSortMode.None);

        foreach (MarbleRoundState marble in marbles)
        {
            if (marble.Object != null && marble.Object.HasInputAuthority)
            {
                localMarble = marble;
                return;
            }
        }
    }

    private void UpdateEliminatedPanel()
    {
        if (eliminatedPanel == null)
        {
            return;
        }

        bool isLocalPlayerEliminated =
            localMarble != null &&
            localMarble.State == MarbleRoundState.ParticipantState.Eliminated &&
            GameManager.Instance.CurrentState == GameState.InProgress;

        eliminatedPanel.SetActive(isLocalPlayerEliminated);

        if (isLocalPlayerEliminated && eliminatedText != null)
        {
            eliminatedText.text =
                "ELIMINATED\n" +
                "Round still in progress";
        }
    }

    private void UpdateTimeText()
    {
        switch (GameManager.Instance.CurrentState)
        {
            case GameState.Waiting:
                bool isHost = BasicNetworkManager.Instance != null && BasicNetworkManager.Instance.IsServer;
                timeText.text = isHost ? "Press C to Start" : "Waiting for host";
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
                timeText.text = "Round Over";
                break;
        }
    }
    private void UpdateInfoText()
    {
        infoText.text =
            $"Players Remaining: {GameManager.Instance.PlayersRemaining}\n" +
            $"State: {GameManager.Instance.CurrentState}\n" +
            "Objective: Knock opponents off";
    }

    private void UpdateRoundOverPanel()
    {
        bool isRoundOver = GameManager.Instance.CurrentState == GameState.RoundOver;

        roundOverPanel.SetActive(isRoundOver);

        if (isRoundOver)
        {
            bool isHost = BasicNetworkManager.Instance != null && BasicNetworkManager.Instance.IsServer;

            roundOverText.text =
                $"{GetWinnerText()}\n" +
                (isHost ? "Press R to Restart" : "Waiting for host to restart");
        }
    }

    private string GetWinnerText()
    {
        int winningPlayerNumber = GameManager.Instance.WinningPlayerNumber;

        if (winningPlayerNumber < 0)
        {
            return "Winner: Unknown";
        }

        MarbleRoundState[] marbles = FindObjectsByType<MarbleRoundState>(FindObjectsSortMode.None);

        foreach (MarbleRoundState marble in marbles)
        {
            if (marble.PlayerNumber == winningPlayerNumber)
            {
                return $"Winner: {marble.PlayerLabel}";
            }
        }

        return $"Winner: {winningPlayerNumber}";
    }
}
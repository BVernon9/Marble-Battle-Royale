using TMPro;
using UnityEngine;

public class GameHUD : MonoBehaviour
{
    #region Serialized Fields

    [Header("General HUD")]
    [SerializeField] private TextMeshProUGUI infoText;
    [SerializeField] private TextMeshProUGUI timeText;

    [Header("Elimination Feedback")]
    [SerializeField] private GameObject eliminatedPanel;
    [SerializeField] private TextMeshProUGUI eliminatedText;

    [Header("Round Over Feedback")]
    [SerializeField] private GameObject roundOverPanel;
    [SerializeField] private TextMeshProUGUI roundOverText;

    [Header("Camera")]
    [SerializeField] private SpectatorController spectatorController;

    #endregion

    #region Cached References

    private MarbleRoundState localMarble;

    #endregion

    #region Unity Lifecycle

    private void Awake()
    {
        InitialisePanels();
        InitialiseStaticText();
    }

    private void Update()
    {
        GameManager gameManager = GameManager.Instance;

        if (gameManager == null || !gameManager.IsReady)
        {
            return;
        }

        if (localMarble == null)
        {
            FindLocalMarble();
        }

        RefreshInfoText(gameManager);
        RefreshTimeText(gameManager);
        RefreshEliminatedPanel(gameManager);
        RefreshRoundOverPanel(gameManager);
    }

    #endregion

    #region Initialisation

    private void InitialisePanels()
    {
        if (eliminatedPanel != null)
        {
            eliminatedPanel.SetActive(false);
        }

        if (roundOverPanel != null)
        {
            roundOverPanel.SetActive(false);
        }
    }

    private void InitialiseStaticText()
    {
        if (eliminatedText != null)
        {
            eliminatedText.text =
                "ELIMINATED\n" +
                "Round still in progress";
        }
    }

    #endregion

    #region Local Player Lookup

    private void FindLocalMarble()
    {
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
            return;
        }
    }

    #endregion

    #region General HUD

    private void RefreshInfoText(GameManager gameManager)
    {
        if (infoText == null)
        {
            return;
        }

        infoText.text =
            $"Players Remaining: {gameManager.PlayersRemaining}\n" +
            $"State: {gameManager.CurrentState}\n" +
            "Objective: Knock opponents off";
    }

    private void RefreshTimeText(GameManager gameManager)
    {
        if (timeText == null)
        {
            return;
        }

        switch (gameManager.CurrentState)
        {
            case GameState.Waiting:
                timeText.text = IsHost()
                    ? "Press C to Start"
                    : "Waiting for host";
                break;

            case GameState.Countdown:
                int countdownDisplay =
                    Mathf.CeilToInt(
                        gameManager.CountdownTimeRemaining
                    );

                timeText.text =
                    $"Starting in: {countdownDisplay}";
                break;

            case GameState.InProgress:
                int elapsedSeconds =
                    Mathf.FloorToInt(
                        gameManager.RoundElapsedTime
                    );

                int minutes = elapsedSeconds / 60;
                int seconds = elapsedSeconds % 60;

                timeText.text =
                    $"Time: {minutes:00}:{seconds:00}";
                break;

            case GameState.RoundOver:
                timeText.text = "Round Over";
                break;
        }
    }

    #endregion

    #region Elimination Feedback

    private void RefreshEliminatedPanel(
        GameManager gameManager
    )
    {
        if (eliminatedPanel == null)
        {
            return;
        }

        bool isLocalPlayerEliminated =
            localMarble != null &&
            localMarble.State == ParticipantState.Eliminated;

        bool shouldShowPanel =
            isLocalPlayerEliminated &&
            gameManager.CurrentState == GameState.InProgress;

        eliminatedPanel.SetActive(shouldShowPanel);
    }

    #endregion

    #region Round Over Feedback

    private void RefreshRoundOverPanel(
        GameManager gameManager
    )
    {
        if (roundOverPanel == null)
        {
            return;
        }

        bool isRoundOver =
            gameManager.CurrentState == GameState.RoundOver;

        roundOverPanel.SetActive(isRoundOver);

        if (!isRoundOver || roundOverText == null)
        {
            return;
        }

        roundOverText.text =
            $"{GetWinnerText(gameManager)}\n" +
            (IsHost()
                ? "Press R to Restart"
                : "Waiting for host to restart");
    }

    private string GetWinnerText(GameManager gameManager)
    {
        int winningPlayerNumber =
            gameManager.WinningPlayerNumber;

        if (winningPlayerNumber < 0)
        {
            return "Winner: Unknown";
        }

        MarbleRoundState[] marbles =
            FindObjectsByType<MarbleRoundState>(
                FindObjectsSortMode.None
            );

        foreach (MarbleRoundState marble in marbles)
        {
            if (marble.PlayerNumber == winningPlayerNumber)
            {
                return $"Winner: {marble.PlayerLabel}";
            }
        }

        return $"Winner: {winningPlayerNumber}";
    }

    #endregion

    #region Network Helpers

    private static bool IsHost()
    {
        BasicNetworkManager networkManager =
            BasicNetworkManager.Instance;

        return networkManager != null &&
               networkManager.IsServer;
    }

    #endregion
}
using TMPro;
using UnityEngine;

public class GameHUD : MonoBehaviour
{
    #region Serialized Fields

    [Header("General HUD")]
    [SerializeField] private TextMeshProUGUI infoText;
    [SerializeField] private TextMeshProUGUI timeText;
    [SerializeField] private TextMeshProUGUI bottomText;

    [Header("Elimination Feedback")]
    [SerializeField] private GameObject eliminatedPanel;
    [SerializeField] private TextMeshProUGUI eliminatedText;

    [Header("Waiting Feedback")]
    [SerializeField] private GameObject waitingPanel;
    [SerializeField] private TextMeshProUGUI waitingText;

    [Header("Round Over Feedback")]
    [SerializeField] private GameObject roundOverPanel;
    [SerializeField] private TextMeshProUGUI roundOverText;

    [Header("Camera")]
    [SerializeField] private SpectatorController spectatorController;

    #endregion

    #region Cached References

    private MarbleRoundState localMarble;
    private string defaultControlsText;

    #endregion

    #region Unity Lifecycle

    private void Awake()
    {
        InitialisePanels();
        InitialiseStaticText();

        if (bottomText != null)
        {
            defaultControlsText = bottomText.text;
        }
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
        RefreshEliminatedPanel();
        RefreshControlsText();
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

        if (waitingPanel != null)
        {
            waitingPanel.SetActive(false);
        }

        if (roundOverPanel != null)
        {
            roundOverPanel.SetActive(false);
        }

        if (waitingPanel != null)
        {
            waitingPanel.SetActive(false);
        }
    }

    private void InitialiseStaticText()
    {
        if (eliminatedText != null)
        {
            eliminatedText.text =
                "ELIMINATED\n" +
                "Round still in progress\n" +
                "Press X to begin spectating";
        }

        if (waitingText != null)
        {
            waitingText.text =
                "WAITING FOR NEXT ROUND\n" +
                "Spectating current players";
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

    #region Participant Feedback

    private void RefreshEliminatedPanel()
    {
        if (eliminatedPanel == null)
        {
            return;
        }

        bool shouldShow =
            spectatorController != null &&
            spectatorController.Mode ==
                SpectatorController.SpectatorMode.AwaitingInput;

        eliminatedPanel.SetActive(shouldShow);
    }

    private void RefreshControlsText()
    {
        if (bottomText == null)
        {
            return;
        }

        if (spectatorController == null ||
            spectatorController.Mode !=
                SpectatorController.SpectatorMode.Spectating)
        {
            bottomText.text = defaultControlsText;
            return;
        }

        MarbleRoundState currentTarget =
            spectatorController.CurrentTarget;

        bool waitingForSpawn =
            spectatorController.Reason == SpectatorController.SpectatorReason.WaitingForSpawn;

        if (currentTarget == null)
        {
            bottomText.text = waitingForSpawn
                ? "Waiting for next round\nSearching for a player to spectate"
                : "Spectating\nWaiting for target";

            return;
        }

        if (waitingForSpawn)
        {
            bottomText.text =
                $"Spectating: {currentTarget.PlayerLabel}\n" +
                "Waiting for next round — Q / E to change target";

            return;
        }

        bottomText.text =
            $"Spectating: {currentTarget.PlayerLabel}\n" +
            "Q / E or Arrow keys to change target";
    }

    private void RefreshWaitingPanel()
    {
        if (waitingPanel == null)
        {
            return;
        }

        NetworkSessionManager networkManager =
            NetworkSessionManager.Instance;

        bool shouldShow =
            networkManager != null &&
            networkManager.IsLocalPlayerWaitingForSpawn;

        waitingPanel.SetActive(shouldShow);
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
        NetworkSessionManager networkManager =
            NetworkSessionManager.Instance;

        return networkManager != null &&
               networkManager.IsServer;
    }

    #endregion
}
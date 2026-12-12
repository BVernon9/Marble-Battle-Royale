using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameHUD : MonoBehaviour
{
    // The scene-wide local marble search (FindObjectsByType) is retried at
    // most this often while it keeps coming back empty, instead of every frame.
    private const float SearchRetryIntervalSeconds = 0.25f;

    #region Serialized Fields

    [Header("General HUD")]
    [SerializeField] private TextMeshProUGUI infoText;
    [SerializeField] private TextMeshProUGUI timeText;
    [SerializeField] private TextMeshProUGUI bottomText;

    [Header("Elimination Feedback")]
    [SerializeField] private GameObject eliminatedPanel;
    [SerializeField] private TextMeshProUGUI eliminatedText;

    [Header("Round Over Feedback")]
    [SerializeField] private GameObject roundOverPanel;
    [SerializeField] private TextMeshProUGUI roundOverText;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button quitButton;

    [Header("Camera")]
    [SerializeField] private SpectatorController spectatorController;

    #endregion

    #region Cached References

    private MarbleRoundState localMarble;
    private string defaultControlsText;
    private Coroutine waitForRestartHostStatusCoroutine;
    private float nextLocalMarbleSearchTime;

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

    private void OnEnable()
    {
        if (quitButton != null)
        {
            quitButton.onClick.AddListener(HandleQuitClicked);
        }

        waitForRestartHostStatusCoroutine = StartCoroutine(WaitForRestartHostStatus());
    }

    private void OnDisable()
    {
        if (quitButton != null)
        {
            quitButton.onClick.RemoveListener(HandleQuitClicked);
        }

        if (restartButton != null)
        {
            restartButton.onClick.RemoveListener(HandleRestartClicked);
        }

        if (waitForRestartHostStatusCoroutine != null)
        {
            StopCoroutine(waitForRestartHostStatusCoroutine);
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
                "Round still in progress\n" +
                "Press X to begin spectating";
        }
    }

    #endregion

    #region Local Player Lookup

    private void FindLocalMarble()
    {
        if (Time.time < nextLocalMarbleSearchTime)
        {
            return;
        }

        nextLocalMarbleSearchTime = Time.time + SearchRetryIntervalSeconds;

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
                    ? "Waiting for players"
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

        if (currentTarget == null)
        {
            bottomText.text =
                "Spectating\nWaiting for target";

            return;
        }

        bottomText.text =
            $"Spectating: {currentTarget.PlayerLabel}\n" +
            "Q / E or Arrow keys to change target";
    }

    private void RefreshWaitingPanel()
    {

        NetworkSessionManager networkManager =
            NetworkSessionManager.Instance;

        bool shouldShow =
            networkManager != null &&
            networkManager.IsLocalPlayerWaitingForSpawn;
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
            IsHost()
                ? GetWinnerText(gameManager)
                : $"{GetWinnerText(gameManager)}\nWaiting for host to restart";
    }

    private string GetWinnerText(GameManager gameManager)
    {
        string winnerLabel =
            gameManager.WinningPlayerLabel.ToString();

        if (string.IsNullOrWhiteSpace(winnerLabel))
        {
            // EndRound found no Active marble: either every
            // remaining marble fell in the same tick (a draw) or
            // the last ones left the session.
            return "No winner";
        }

        return $"Winner: {winnerLabel}";
    }

    #endregion

    #region Round Over Controls

    private IEnumerator WaitForRestartHostStatus()
    {
        yield return new WaitUntil(() => GameManager.Instance != null);

        bool isHost = GameManager.Instance.Object.HasStateAuthority;

        if (restartButton == null)
        {
            yield break;
        }

        restartButton.gameObject.SetActive(isHost);

        if (isHost)
        {
            restartButton.onClick.AddListener(HandleRestartClicked);
        }
    }

    private void HandleRestartClicked()
    {
        GameManager.Instance?.RestartRound();
    }

    private void HandleQuitClicked()
    {
        NetworkSessionManager.Instance?.QuitToMenu();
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
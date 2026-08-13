using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class LobbyPanelController : MonoBehaviour
{
    [SerializeField] private Button leaveButton;
    [SerializeField] private Button startButton;
    [SerializeField] private GameObject serverBrowserPanel;

    private Coroutine startMatchCoroutine;

    private void OnEnable()
    {
        leaveButton.onClick.AddListener(HandleLeaveClicked);
        startButton.onClick.AddListener(HandleStartMatchClicked);

        startMatchCoroutine = StartCoroutine(WaitForHostStatus());
    }

    private void OnDisable()
    {
        leaveButton.onClick.RemoveListener(HandleLeaveClicked);
        startButton.onClick.RemoveListener(HandleStartMatchClicked);

        if (startMatchCoroutine != null)
            StopCoroutine(startMatchCoroutine);
    }

    private IEnumerator WaitForHostStatus()
    {
        yield return new WaitUntil(() => MatchSettingsState.Instance != null);

        bool isHost = MatchSettingsState.Instance.Object.HasStateAuthority;
        startButton.interactable = isHost;
    }

    private async void HandleLeaveClicked()
    {
        if (NetworkSessionManager.Instance != null)
        {
            await NetworkSessionManager.Instance.LeaveGame();
        }

        gameObject.SetActive(false);
        serverBrowserPanel.SetActive(true);
    }

    private void HandleStartMatchClicked()
    {
        if (NetworkSessionManager.Instance == null || MatchSettingsState.Instance == null)
        {
            return;
        }

        if (!MatchSettingsState.Instance.Object.HasStateAuthority)
        {
            return;
        }

        // Disable immediately so a mash-click can't race the scene load;
        // re-enable only if StartMatch() rejected the attempt, so the
        // host can fix the problem (e.g. add AI) and try again.
        startButton.interactable = false;

        bool started = NetworkSessionManager.Instance.StartMatch();

        if (!started)
        {
            startButton.interactable = true;
        }
    }
}

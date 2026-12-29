using System;
using System.Collections;
using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LobbyPanelController : MonoBehaviour
{
    [SerializeField] private Button leaveButton;
    [SerializeField] private Button startButton;
    [SerializeField] private GameObject serverBrowserPanel;
    [SerializeField] private TMP_Text roomNameText;

    private Coroutine startMatchCoroutine;
    private Coroutine roomNameCoroutine;
    private bool isLeaving;

    private void OnEnable()
    {
        leaveButton.onClick.AddListener(HandleLeaveClicked);
        startButton.onClick.AddListener(HandleStartMatchClicked);

        startMatchCoroutine = StartCoroutine(WaitForHostStatus());
        roomNameCoroutine = StartCoroutine(WaitForRoomName());
    }

    private void OnDisable()
    {
        leaveButton.onClick.RemoveListener(HandleLeaveClicked);
        startButton.onClick.RemoveListener(HandleStartMatchClicked);

        if (startMatchCoroutine != null)
            StopCoroutine(startMatchCoroutine);

        if (roomNameCoroutine != null)
            StopCoroutine(roomNameCoroutine);
    }

    private IEnumerator WaitForHostStatus()
    {
        yield return new WaitUntil(() => MatchSettingsState.Instance != null);

        bool isHost = MatchSettingsState.Instance.Object.HasStateAuthority;
        startButton.interactable = isHost;
    }

    // Reads the host's name off LobbyPlayerState rather than session
    // properties: for the host peer, SessionInfo.Properties set at
    // creation only reflect back after a server round trip, so a
    // synchronous read here can miss it - LobbyPlayerListController's
    // host-badge lookup already relies on this same mechanism and
    // doesn't have that gap, so this reuses it.
    private IEnumerator WaitForRoomName()
    {
        string hostDisplayName = null;

        yield return new WaitUntil(
            () => TryGetHostDisplayName(out hostDisplayName)
        );

        // The host's name arrives here over the network from that
        // peer's RpcSubmitLobbyData, which only trims it, so it is
        // sanitised before TMP sees it - same treatment as the server
        // browser's room rows.
        roomNameText.text = RoomListItemData.FormatRoomName(
            DisplayNameSanitiser.ToSafeDisplayName(hostDisplayName)
        );
    }

    private static bool TryGetHostDisplayName(out string hostDisplayName)
    {
        hostDisplayName = null;

        if (MatchSettingsState.Instance == null)
        {
            return false;
        }

        PlayerRef hostPlayer = MatchSettingsState.Instance.HostPlayer;

        LobbyPlayerState[] players =
            FindObjectsByType<LobbyPlayerState>(FindObjectsSortMode.None);

        foreach (LobbyPlayerState player in players)
        {
            if (player.Player != hostPlayer || player.DisplayName.Length == 0)
            {
                continue;
            }

            hostDisplayName = player.DisplayName.ToString();
            return true;
        }

        return false;
    }

    private async void HandleLeaveClicked()
    {
        if (isLeaving)
        {
            return;
        }

        isLeaving = true;
        leaveButton.interactable = false;
        startButton.interactable = false;

        try
        {
            if (NetworkSessionManager.Instance != null)
            {
                await NetworkSessionManager.Instance.LeaveGame();
            }
        }
        catch (Exception exception)
        {
            // LeaveGame() clears the session even if shutdown throws, so
            // still return to the server browser below.
            Debug.LogException(exception);
        }

        // The panel is destroyed if the scene changed mid-operation.
        if (this == null)
        {
            return;
        }

        isLeaving = false;
        leaveButton.interactable = true;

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

        NetworkSessionManager.Instance.StartMatch();
    }
}

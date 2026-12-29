using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ServerBrowserPanelController : MonoBehaviour
{
    [Header("Navigation")]
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject lobbyPanel;
    [SerializeField] private Button backButton;

    [Header("Hosting")]
    [SerializeField] private Button hostGameButton;

    [Header("Room List")]
    [SerializeField] private Button refreshButton;
    [SerializeField] private TMP_Text roomCountText;
    [SerializeField] private Transform roomListContent;
    [SerializeField] private RoomRowView roomRowPrefab;

    [Header("Selected Room Details")]
    [SerializeField] private GameObject noSelectionPanel;
    [SerializeField] private GameObject selectedRoomPanel;
    [SerializeField] private TMP_Text selectedRoomNameText;
    [SerializeField] private TMP_Text selectedHostValueText;
    [SerializeField] private TMP_Text selectedPlayersValueText;
    [SerializeField] private TMP_Text selectedRoundStateValueText;
    [SerializeField] private TMP_Text selectedAiCountValueText;
    [SerializeField] private TMP_Text selectedMatchStateValueText;
    [SerializeField] private GameObject joinNoticeText;
    [SerializeField] private Button joinButton;
    [SerializeField] private TMP_Text joinButtonText;

    private readonly List<RoomRowView> spawnedRows = new();
    private string selectedRoomName;
    private bool selectedRoomCanJoin;

    // True while a button handler is awaiting a session operation, so a
    // second click cannot start another flow against the same runner.
    private bool isBusy;

    private void OnEnable()
    {
        NetworkSessionManager networkManager = NetworkSessionManager.Instance;

        if (networkManager == null)
        {
            Debug.LogError(
                "ServerBrowserPanelController could not find NetworkSessionManager."
            );
            return;
        }

        networkManager.OnAvailableRoomsChanged += HandleAvailableRoomsChanged;

        backButton.onClick.AddListener(HandleBackClicked);
        hostGameButton.onClick.AddListener(HandleHostGameClicked);
        refreshButton.onClick.AddListener(HandleRefreshClicked);
        joinButton.onClick.AddListener(HandleJoinClicked);

        ClearSelection();
        RefreshRoomList();

        networkManager.JoinLobby();
    }

    private void OnDisable()
    {
        NetworkSessionManager networkManager = NetworkSessionManager.Instance;

        if (networkManager != null)
        {
            networkManager.OnAvailableRoomsChanged -= HandleAvailableRoomsChanged;
        }

        backButton.onClick.RemoveListener(HandleBackClicked);
        hostGameButton.onClick.RemoveListener(HandleHostGameClicked);
        refreshButton.onClick.RemoveListener(HandleRefreshClicked);
        joinButton.onClick.RemoveListener(HandleJoinClicked);
    }

    #region Room List

    private void HandleAvailableRoomsChanged()
    {
        RefreshRoomList();
    }

    private void RefreshRoomList()
    {
        foreach (Transform child in roomListContent)
        {
            Destroy(child.gameObject);
        }

        spawnedRows.Clear();

        NetworkSessionManager networkManager = NetworkSessionManager.Instance;

        if (networkManager == null)
        {
            return;
        }

        foreach (RoomListItemData room in networkManager.AvailableRooms)
        {
            RoomRowView row = Instantiate(roomRowPrefab, roomListContent);
            row.Bind(room, HandleRoomSelected);
            row.SetSelected(room.RoomName == selectedRoomName);
            spawnedRows.Add(row);
        }

        roomCountText.text = $"{networkManager.AvailableRooms.Count} Rooms Found";
    }

    #endregion

    #region Room Selection

    private void HandleRoomSelected(string roomName)
    {
        selectedRoomName = roomName;

        foreach (RoomRowView row in spawnedRows)
        {
            row.SetSelected(row.RoomName == roomName);
        }

        RoomListItemData selectedRoom = FindRoom(roomName);

        if (selectedRoom == null)
        {
            ClearSelection();
            return;
        }

        noSelectionPanel.SetActive(false);
        selectedRoomPanel.SetActive(true);

        bool isFull = selectedRoom.PlayerCount >= selectedRoom.MaxPlayers;
        bool isInProgress = selectedRoom.MatchState == "InProgress";

        // Both of these render a remote, player-supplied session
        // property, so the host name is sanitised before it reaches TMP
        // (see RoomRowView.Bind for the same treatment on each row).
        string safeHostName =
            DisplayNameSanitiser.ToSafeDisplayName(selectedRoom.HostName);

        selectedRoomNameText.text =
            RoomListItemData.FormatRoomName(safeHostName);
        selectedHostValueText.text = safeHostName;
        selectedPlayersValueText.text =
            $"{selectedRoom.PlayerCount} / {selectedRoom.MaxPlayers}";
        selectedRoundStateValueText.text =
            isFull ? "FULL" : (isInProgress ? "IN PROGRESS" : "OPEN");
        selectedAiCountValueText.text = selectedRoom.AiCount.ToString();
        selectedMatchStateValueText.text = selectedRoom.MatchState;

        // Reuses the existing pending-player/spectator system: joining
        // a room whose match is already in progress routes through
        // NetworkSessionManager.OnPlayerJoined's late-joiner branch,
        // which already spectates until the next round - this only
        // needs to set expectations correctly before the click.
        joinButtonText.text = isInProgress ? "JOIN AS SPECTATOR" : "JOIN";
        joinNoticeText.SetActive(isInProgress);
        selectedRoomCanJoin = selectedRoom.CanJoin;
        joinButton.interactable = !isBusy && selectedRoomCanJoin;
    }

    private RoomListItemData FindRoom(string roomName)
    {
        NetworkSessionManager networkManager = NetworkSessionManager.Instance;

        if (networkManager == null)
        {
            return null;
        }

        foreach (RoomListItemData room in networkManager.AvailableRooms)
        {
            if (room.RoomName == roomName)
            {
                return room;
            }
        }

        return null;
    }

    private void ClearSelection()
    {
        selectedRoomName = null;

        foreach (RoomRowView row in spawnedRows)
        {
            row.SetSelected(false);
        }

        noSelectionPanel.SetActive(true);
        selectedRoomPanel.SetActive(false);
    }

    #endregion

    #region Button Handlers

    // Shuts down the lobby runner created by JoinLobby() before leaving
    // the panel, so no Photon connection outlives the server browser and
    // the next visit starts from a clean runner. Panels switch only once
    // teardown has finished, so the browser cannot be re-entered while the
    // old runner is still shutting down.
    private async void HandleBackClicked()
    {
        await RunSessionOperation(LeaveToMainMenu, "Failed to leave");
    }

    private async void HandleHostGameClicked()
    {
        await RunSessionOperation(HostAndEnterLobby, "Failed to host");
    }

    private async void HandleRefreshClicked()
    {
        await RunSessionOperation(RefreshLobby, "Failed to refresh");
    }

    private async void HandleJoinClicked()
    {
        await RunSessionOperation(JoinAndEnterLobby, "Failed to join");
    }

    // Runs one session flow at a time, with the panel's buttons disabled
    // until it finishes. Exceptions are logged and shown in the status
    // line rather than escaping an async void click handler.
    private async Task RunSessionOperation(
        Func<Task> operation,
        string failureStatus
    )
    {
        if (isBusy)
        {
            return;
        }

        SetBusy(true);

        try
        {
            await operation();
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);

            if (this != null)
            {
                roomCountText.text = failureStatus;
            }
        }
        finally
        {
            // The panel is destroyed if the scene changed mid-operation.
            if (this != null)
            {
                SetBusy(false);
            }
        }
    }

    private void SetBusy(bool busy)
    {
        isBusy = busy;

        backButton.interactable = !busy;
        hostGameButton.interactable = !busy;
        refreshButton.interactable = !busy;
        joinButton.interactable = !busy && selectedRoomCanJoin;
    }

    private async Task LeaveToMainMenu()
    {
        NetworkSessionManager networkManager = NetworkSessionManager.Instance;

        if (networkManager != null)
        {
            await networkManager.LeaveGame();
        }

        if (this == null)
        {
            return;
        }

        gameObject.SetActive(false);
        mainMenuPanel.SetActive(true);
    }

    // Leaves any lobby/session runner already in place (e.g. the one
    // created by JoinLobby() on enabling this panel) before hosting,
    // since NetworkSessionManager only allows one runner at a time.
    private async Task HostAndEnterLobby()
    {
        NetworkSessionManager networkManager = NetworkSessionManager.Instance;

        if (networkManager == null)
        {
            return;
        }

        await networkManager.LeaveGame();

        string hostDisplayName =
            SettingsManager.Instance != null
                ? SettingsManager.Instance.DisplayName
                : "Player";

        bool didStart =
            await networkManager.HostGame(hostDisplayName);

        if (didStart)
        {
            EnterLobby();
            return;
        }

        Debug.LogError("Failed to host a game. See console for details.");
    }

    // Fusion has no explicit "refresh" call - the session list updates
    // reactively via OnSessionListUpdated. Leaving and rejoining the
    // lobby forces a fresh full snapshot from the server.
    private async Task RefreshLobby()
    {
        NetworkSessionManager networkManager = NetworkSessionManager.Instance;

        if (networkManager == null)
        {
            return;
        }

        await networkManager.LeaveGame();
        networkManager.JoinLobby();
    }

    private async Task JoinAndEnterLobby()
    {
        NetworkSessionManager networkManager = NetworkSessionManager.Instance;

        if (networkManager == null || string.IsNullOrEmpty(selectedRoomName))
        {
            return;
        }

        string roomToJoin = selectedRoomName;

        await networkManager.LeaveGame();

        bool didJoin = await networkManager.JoinGame(roomToJoin);

        if (didJoin)
        {
            EnterLobby();
            return;
        }

        Debug.LogError("Failed to join the room. See console for details.");
    }

    private void EnterLobby()
    {
        // Joining a match in progress can load the gameplay scene, which
        // destroys this panel before the await returns.
        if (this == null)
        {
            return;
        }

        gameObject.SetActive(false);
        lobbyPanel.SetActive(true);
    }

    #endregion
}

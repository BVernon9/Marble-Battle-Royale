using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Fusion;
using Fusion.Sockets;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class NetworkSessionManager : MonoBehaviour, INetworkRunnerCallbacks
{
    #region Serialized Fields

    [Header("Prefabs")]
    [SerializeField] private NetworkObject playerPrefab;
    [SerializeField] private NetworkObject aiPrefab;
    [SerializeField] private NetworkObject gameManagerPrefab;
    [SerializeField] private NetworkObject lobbyPlayerPrefab;
    [SerializeField] private NetworkObject matchSettingsPrefab;

    [Header("AI Settings")]
    [SerializeField] private int fallbackAiCount = 1;

    [Header("Session Settings")]
    // StartGameArgs.PlayerCount is Fusion's actual room-capacity field;
    // MatchSettingsState.MaxPlayers doesn't exist yet at the point
    // HostGame() builds StartGameArgs (no runner/session exists until
    // StartSession() succeeds), so hosting always uses this fallback.
    [SerializeField] private int fallbackMaxPlayers = 8;

    #endregion

    #region Singleton

    public static NetworkSessionManager Instance { get; private set; }

    #endregion

    #region Public Properties

    public IReadOnlyList<RoomListItemData> AvailableRooms =>
        availableRooms;

    // Exposed so lobby UI (e.g. the player roster) can read the
    // marble colour palette off the prefab asset without needing a
    // live spawned marble instance.
    public NetworkObject PlayerPrefab =>
        playerPrefab;

    // Raised whenever a fresh session list snapshot is received
    // from Fusion's matchmaking lobby, so UI can refresh reactively.
    public event Action OnAvailableRoomsChanged;

    public bool IsServer =>
        runner != null && runner.IsServer;

    public bool IsLocalPlayerWaitingForSpawn
    {
        get
        {
            if (runner == null || !runner.IsRunning)
            {
                return false;
            }

            GameManager gameManager = GameManager.Instance;

            if (gameManager == null || !gameManager.IsReady)
            {
                return false;
            }

            bool hasPlayerObject =
                runner.TryGetPlayerObject(
                    runner.LocalPlayer,
                    out NetworkObject playerObject
                ) &&
                playerObject != null;

            bool roundLocked =
                gameManager.CurrentState == GameState.Countdown ||
                gameManager.CurrentState == GameState.InProgress;

            return !hasPlayerObject && roundLocked;
        }
    }

    #endregion

    #region Local State

    private NetworkRunner runner;
    private NetworkSceneManagerDefault networkSceneManager;
    private NetworkObject spawnedGameManager;
    private NetworkObject spawnedMatchSettings;

    private readonly HashSet<PlayerRef> pendingPlayers = new();
    private readonly List<RoomListItemData> availableRooms = new();

    private readonly Dictionary<PlayerRef, NetworkObject>
    lobbyPlayerObjects = new();

    // A round needs at least two marbles to be meaningful (matches the
    // minimum GameManager.StartCountdown() itself enforces once marbles
    // spawn), counting connected lobby players plus configured AI.
    private const int MinimumMatchParticipants = 2;

    private bool aiMarblesSpawned;
    private bool gameplaySceneReady;
    private bool matchStarting;
    private int nextPlayerDisplayNumber = 1;
    private int nextAIDisplayNumber = 1;

    // Guards for the reactive session-end callbacks below. Both reset
    // whenever a fresh session attempt begins (CreateRunner()).
    // isIntentionalShutdown: LeaveGame() is already driving this
    // teardown (Leave/Quit/Refresh) - reactive callbacks should stand
    // down rather than duplicate its cleanup/navigation.
    // isReturningToMenu: latched true by whichever reactive callback
    // acts first, so if Fusion raises more than one of OnShutdown /
    // OnDisconnectedFromServer / OnConnectFailed for the same
    // unexpected event, only the first does anything.
    private bool isIntentionalShutdown;
    private bool isReturningToMenu;

    #endregion

    #region Unity Lifecycle

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    #endregion

    #region Public Session Actions

    // Creates a Host session named after the host, using settings
    // supplied by the menu. Returns true if the session started
    // successfully.
    public async Task<bool> HostGame(string hostDisplayName)
    {
        string cleanedName = hostDisplayName.Trim();

        if (string.IsNullOrWhiteSpace(cleanedName))
        {
            Debug.LogWarning("A host name is required.");
            return false;
        }

        StartGameArgs startArgs =
            new StartGameArgs
            {
                GameMode = GameMode.Host,
                // SessionName remains the unique technical room
                // identifier used for JoinGame() matching - the UI
                // displays HostName (below) instead, so it never needs
                // to know about or strip this suffix.
                SessionName = $"{cleanedName}'s Game",
                PlayerCount = fallbackMaxPlayers,
                // Session properties can only be created here, at
                // session-creation time - UpdateCustomProperties()
                // silently fails (returns false) for any key that
                // wasn't declared upfront. The real AiCount is pushed
                // moments later once MatchSettingsState spawns, in
                // SpawnMatchSettingsIfNeeded().
                SessionProperties = new Dictionary<string, SessionProperty>
                {
                    { "AiCount", fallbackAiCount },
                    { "MatchState", "Waiting" },
                    { "HostName", cleanedName }
                }
            };

        return await StartSession(startArgs);
    }

    // Joins the selected named session as a Client.
    // Returns true if the session was joined successfully.
    public async Task<bool> JoinGame(string sessionName)
    {
        string cleanedName = sessionName.Trim();

        if (string.IsNullOrWhiteSpace(cleanedName))
        {
            Debug.LogWarning(
                "A room must be selected before joining."
            );
            return false;
        }

        StartGameArgs startArgs =
            new StartGameArgs
            {
                GameMode = GameMode.Client,
                SessionName = cleanedName
            };

        return await StartSession(startArgs);
    }

    // Joins Fusion's matchmaking lobby so available sessions
    // can be received through OnSessionListUpdated.
    public async void JoinLobby()
    {
        if (runner != null)
        {
            Debug.LogWarning(
                "Cannot join lobby: a NetworkRunner already exists."
            );
            return;
        }

        if (!CreateRunner())
        {
            Debug.LogError(
                "Cannot join lobby: failed to create a NetworkRunner."
            );
            return;
        }

        NetworkRunner lobbyRunner = runner;

        StartGameResult result =
            await lobbyRunner.JoinSessionLobby(
                SessionLobby.ClientServer
            );

        // LeaveGame() or a newer session action may have replaced the
        // runner while this call was waiting. The result then belongs to
        // a session this call no longer owns, so leave shared state alone.
        // ReferenceEquals because Unity's == treats a destroyed runner
        // as equal to null.
        if (!ReferenceEquals(runner, lobbyRunner))
        {
            Debug.Log(
                "Ignoring session lobby result for a replaced runner: " +
                $"{result.ShutdownReason}"
            );
            return;
        }

        if (result.Ok)
        {
            Debug.Log(
                "Joined Fusion session lobby successfully."
            );
            return;
        }

        Debug.LogError(
            $"Failed to join session lobby: " +
            $"{result.ShutdownReason}"
        );

        DestroyFailedRunner();
    }

    // Shuts down the current lobby or game session and clears
    // all state that should not carry into the next session.
    // Returns a Task (rather than being async void) so callers can
    // await a clean shutdown before starting a new Host/Join/Lobby action.
    public async Task LeaveGame()
    {
        if (runner == null)
        {
            return;
        }

        isIntentionalShutdown = true;

        NetworkRunner runnerToShutdown = runner;
        runner = null;

        // Destroy() is deferred, so unsubscribe now to stop the old
        // runner reporting into whatever session comes next.
        runnerToShutdown.RemoveCallbacks(this);

        try
        {
            await runnerToShutdown.Shutdown(destroyGameObject: false);
            Debug.Log(
                "Fusion session shut down successfully."
            );
        }
        finally
        {
            Destroy(runnerToShutdown);
            ResetSessionState();

            // Destroy() defers actual component removal to end of frame.
            // Yield one frame so the old NetworkRunner is actually gone
            // before any awaiting caller (Host/Join/Refresh) tries to
            // AddComponent<NetworkRunner> again - otherwise it's rejected
            // and CreateRunner() ends up with a null runner.
            await Task.Yield();
        }
    }

    // Returns true if the match actually started. On failure, logs a
    // clear reason and leaves the host in the lobby rather than
    // throwing or silently doing nothing.
    public bool StartMatch()
    {
        if (matchStarting)
        {
            Debug.LogWarning(
                "Cannot start match: a start is already in progress."
            );
            return false;
        }

        if (runner == null)
        {
            Debug.LogWarning(
                "Cannot start match: no active session."
            );
            return false;
        }

        // Only the host may update session properties and drive the
        // networked scene load. Checked here rather than trusting the
        // UI caller, and before matchStarting latches so a client that
        // reaches this path is not left permanently blocked.
        if (!runner.IsServer)
        {
            Debug.LogWarning(
                "Cannot start match: only the host can start the match."
            );
            return false;
        }

        int totalParticipants = lobbyPlayerObjects.Count + MatchAiCount;

        if (totalParticipants < MinimumMatchParticipants)
        {
            Debug.LogWarning(
                $"Cannot start match: need at least " +
                $"{MinimumMatchParticipants} participants " +
                $"(have {totalParticipants})."
            );
            return false;
        }

        int buildIndex = SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/MarbleGame.unity");

        // -1 means the scene path is not in the enabled Build Settings
        // list (renamed, moved or unticked). Refuse before latching
        // matchStarting or advertising InProgress, so the host stays
        // in a usable lobby.
        if (buildIndex < 0)
        {
            Debug.LogError(
                "Cannot start match: MarbleGame scene is not in " +
                "the enabled Build Settings scene list."
            );
            return false;
        }

        matchStarting = true;

        Debug.Log(
            $"Starting match: loading scene at build index {buildIndex}."
        );

        if (runner.SessionInfo != null)
        {
            runner.SessionInfo.UpdateCustomProperties(
                new Dictionary<string, SessionProperty>
                {
                    { "MatchState", "InProgress" }
                }
            );
        }

        runner.LoadScene(SceneRef.FromIndex(buildIndex), UnityEngine.SceneManagement.LoadSceneMode.Single);
        return true;
    }

    // Leaves the current session (if any) and returns this peer to the
    // Main Menu scene. Unlike StartMatch(), this is a plain local scene
    // load rather than runner.LoadScene() - by the time LeaveGame()
    // completes there is no live runner left to drive a networked scene
    // change through, and clients (who could never call runner.LoadScene
    // anyway) need this to work too.
    public async void QuitToMenu()
    {
        await LeaveGame();
        ReturnToMainMenuIfNeeded("Quitting to menu");
    }

    // Shared scene-load tail for both the Quit button and the reactive
    // session-end handling below, so there is only one call site for
    // loading the Main Menu. Skips the load if already there (e.g. a
    // reactive callback firing while sitting on a Main Menu panel).
    private void ReturnToMainMenuIfNeeded(string logContext)
    {
        int buildIndex = SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/Main Menu.unity");

        // -1 means the path is not in the enabled Build Settings list.
        // Unlike StartMatch() there is no lobby to stay in here (the
        // session has already ended), so fall back to build index 0 -
        // the scene the player launches into - rather than throwing
        // and stranding this peer in a dead scene.
        if (buildIndex < 0)
        {
            Debug.LogError(
                $"{logContext}: Main Menu scene is not in the enabled " +
                "Build Settings scene list; falling back to build index 0."
            );

            if (SceneManager.sceneCountInBuildSettings == 0)
            {
                return;
            }

            buildIndex = 0;
        }

        if (SceneManager.GetActiveScene().buildIndex == buildIndex)
        {
            return;
        }

        Debug.Log(
            $"{logContext}: loading scene at build index {buildIndex}."
        );

        SceneManager.LoadScene(buildIndex, LoadSceneMode.Single);
    }

    #endregion

    #region Session Lifecycle

    // Performs the shared startup work used by both Host and Client.
    private async Task<bool> StartSession(
        StartGameArgs startArgs
    )
    {
        if (runner != null)
        {
            Debug.LogWarning(
                "Cannot start session: " +
                "a NetworkRunner already exists."
            );
            return false;
        }

        if (!CreateRunner())
        {
            Debug.LogError(
                "Cannot start session: failed to create a NetworkRunner."
            );
            return false;
        }

        startArgs.SceneManager = GetOrCreateSceneManager();

        StartGameResult result =
            await runner.StartGame(startArgs);

        if (result.Ok)
        {
            Debug.Log(
                "Fusion session started successfully."
            );
            SpawnMatchSettingsIfNeeded(runner);
            return true;
        }

        Debug.LogError(
            $"Fusion failed to start: {result.ShutdownReason}"
        );

        DestroyFailedRunner();
        return false;
    }

    // Returns false if the NetworkRunner could not be added (AddComponent
    // can return null while a previous runner's Destroy is still pending).
    // On failure the runner field is left null so callers can bail out.
    private bool CreateRunner()
    {
        isIntentionalShutdown = false;
        isReturningToMenu = false;

        NetworkRunner newRunner = gameObject.AddComponent<NetworkRunner>();

        if (newRunner == null)
        {
            runner = null;
            return false;
        }

        runner = newRunner;
        runner.AddCallbacks(this);
        return true;
    }

    private NetworkSceneManagerDefault GetOrCreateSceneManager()
    {
        if (networkSceneManager != null)
        {
            return networkSceneManager;
        }

        networkSceneManager =
            GetComponent<NetworkSceneManagerDefault>();

        if (networkSceneManager == null)
        {
            networkSceneManager =
                gameObject.AddComponent<
                    NetworkSceneManagerDefault
                >();
        }

        return networkSceneManager;
    }

    // Used when startup fails before a normal Shutdown is needed.
    private void DestroyFailedRunner()
    {
        if (runner == null)
        {
            return;
        }

        runner.RemoveCallbacks(this);
        Destroy(runner);
        runner = null;
        ResetSessionState();
    }

    private void ResetSessionState()
    {
        if (spawnedGameManager != null)
        {
            GameManager gameManager =
                spawnedGameManager.GetComponent<GameManager>();

            if (gameManager != null)
            {
                gameManager.OnStateChanged -= HandleRoundStateChangedForSessionProperties;
            }
        }

        spawnedGameManager = null;
        pendingPlayers.Clear();
        availableRooms.Clear();
        lobbyPlayerObjects.Clear();

        if (spawnedMatchSettings != null)
        {
            MatchSettingsState matchSettings =
                spawnedMatchSettings.GetComponent<MatchSettingsState>();

            if (matchSettings != null)
            {
                matchSettings.OnAiCountChanged -= HandleAiCountChangedForSessionProperties;
            }
        }

        spawnedMatchSettings = null;

        aiMarblesSpawned = false;
        gameplaySceneReady = false;
        matchStarting = false;
        nextPlayerDisplayNumber = 1;
        nextAIDisplayNumber = 1;
    }

    #endregion

    #region Player Lifecycle

    public void OnPlayerJoined(
        NetworkRunner runner,
        PlayerRef player
    )
    {
        Debug.Log(
            $"Player joined: {player}. " +
            $"Local player is: {runner.LocalPlayer}. " +
            $"IsServer: {runner.IsServer}"
        );

        if (!runner.IsServer)
        {
            return;
        }

        SpawnLobbyPlayer(
            runner,
            player
        );

        if (runner.TryGetPlayerObject(player, out _))
        {
            return;
        }

        if (!gameplaySceneReady)
        {
            // Still in the lobby: SpawnManager doesn't exist yet.
            // Queue the player and spawn once the gameplay scene
            // finishes loading (see OnSceneLoadDone).
            pendingPlayers.Add(player);
            return;
        }

        // Late joiner arriving after the gameplay scene is already
        // active: fall back to the existing pending-player behaviour
        // driven by round state.
        GameManager gameManager = GameManager.Instance;

        if (gameManager == null ||
            !gameManager.IsReady ||
            gameManager.CurrentState != GameState.Waiting)
        {
            pendingPlayers.Add(player);
            return;
        }

        if (!HasSpawnManager())
        {
            return;
        }

        SpawnPlayerMarble(runner, player);

        // A rejoin can bring the marble count back up to the minimum
        // while sitting in Waiting (see CancelCountdown()), and nothing
        // else re-attempts the countdown once that happens.
        // StartCountdown() re-validates state/count itself, so this is
        // a harmless no-op if the minimum still isn't met.
        gameManager.StartCountdown();
    }

    public void OnPlayerLeft(
        NetworkRunner runner,
        PlayerRef player
    )
    {
        if (!runner.IsServer)
        {
            return;
        }

        pendingPlayers.Remove(player);

        if (lobbyPlayerObjects.TryGetValue(
            player,
            out NetworkObject lobbyPlayerObject
        ))
        {
            runner.Despawn(lobbyPlayerObject);
            lobbyPlayerObjects.Remove(player);
        }

        bool hadSpawnedMarble =
            runner.TryGetPlayerObject(
                player,
                out NetworkObject marbleObject
            );

        if (!hadSpawnedMarble)
        {
            return;
        }

        MarbleRoundState leavingMarble =
            marbleObject.GetComponent<MarbleRoundState>();

        runner.Despawn(marbleObject);

        GameManager.Instance?.ParticipantLeft(
            leavingMarble
        );
    }

    #endregion

    #region Lobby Player Spawning

    private void SpawnLobbyPlayer(
    NetworkRunner runner,
    PlayerRef player
)
    {
        if (!runner.IsServer)
        {
            return;
        }

        if (lobbyPlayerPrefab == null)
        {
            Debug.LogError(
                "Cannot spawn lobby player: " +
                "lobbyPlayerPrefab is not assigned."
            );
            return;
        }

        if (lobbyPlayerObjects.ContainsKey(player))
        {
            return;
        }

        // DontDestroyOnLoad: lobby identity must survive the host's
        // runner.LoadScene() call into the gameplay scene so marble
        // spawning can still read the player's chosen name/colour.
        NetworkObject lobbyPlayerObject = runner.Spawn(
            lobbyPlayerPrefab,
            Vector3.zero,
            Quaternion.identity,
            player,
            flags: NetworkSpawnFlags.DontDestroyOnLoad
        );

        lobbyPlayerObjects.Add(
            player,
            lobbyPlayerObject
        );
    }

    #endregion

    #region Lobby Settings Spawning

    private void SpawnMatchSettingsIfNeeded(NetworkRunner runner)
    {
        if (!runner.IsServer)
        {
            return;
        }

        if (spawnedMatchSettings != null)
        {
            return;
        }

        if (matchSettingsPrefab == null)
        {
            Debug.LogError(
                "Cannot spawn Match Settings: " +
                "matchSettingsPrefab is not assigned."
            );
            return;
        }

        // Check the prefab before spawning so a misconfigured prefab
        // fails with a clear message instead of leaving a spawned
        // object that nothing is subscribed to.
        if (matchSettingsPrefab.GetComponent<MatchSettingsState>() == null)
        {
            Debug.LogError(
                "Cannot spawn Match Settings: " +
                "matchSettingsPrefab has no MatchSettingsState component."
            );
            return;
        }

        // DontDestroyOnLoad: the host's configured AI count must
        // survive the scene transition into gameplay, not reset to
        // the default when this object would otherwise be destroyed.
        spawnedMatchSettings = runner.Spawn(
            matchSettingsPrefab,
            Vector3.zero,
            Quaternion.identity,
            flags: NetworkSpawnFlags.DontDestroyOnLoad
        );

        MatchSettingsState matchSettings =
            spawnedMatchSettings.GetComponent<MatchSettingsState>();

        // Initial properties are set explicitly rather than relying on
        // OnAiCountChanged alone: OnChangedRender fires at Fusion's
        // render step, not synchronously with the AiCount assignment
        // inside Spawned(), so the event isn't guaranteed to have fired
        // yet by the time this method returns.
        if (runner.SessionInfo != null)
        {
            runner.SessionInfo.UpdateCustomProperties(
                new Dictionary<string, SessionProperty>
                {
                    { "AiCount", matchSettings.AiCount },
                    { "MatchState", "Waiting" }
                }
            );
        }
        else
        {
            Debug.LogWarning(
                "Match Settings spawned but SessionInfo is not available " +
                "yet; initial session properties were not published."
            );
        }

        matchSettings.OnAiCountChanged += HandleAiCountChangedForSessionProperties;
    }

    private void HandleAiCountChangedForSessionProperties(int newAiCount)
    {
        if (runner == null || runner.SessionInfo == null)
        {
            return;
        }

        runner.SessionInfo.UpdateCustomProperties(
            new Dictionary<string, SessionProperty>
            {
                { "AiCount", newAiCount }
            }
        );
    }

    #endregion

    #region Game Manager Spawning

    private void SpawnGameManagerIfNeeded(
        NetworkRunner runner
    )
    {
        if (spawnedGameManager != null)
        {
            return;
        }

        if (gameManagerPrefab == null)
        {
            Debug.LogError(
                "Cannot spawn GameManager: " +
                "gameManagerPrefab is not assigned."
            );
            return;
        }

        spawnedGameManager = runner.Spawn(
            gameManagerPrefab,
            Vector3.zero,
            Quaternion.identity
        );
    }

    // Keeps the advertised MatchState in step with the round, so a
    // room that has gone back to Waiting between rounds stops showing
    // as IN PROGRESS in the server browser. Called once the opening
    // StartCountdown() has run, and pushes the current state
    // explicitly for the same reason SpawnMatchSettingsIfNeeded()
    // does: OnChangedRender fires at the render step, so the event
    // alone can't be relied on to report the state as of right now.
    private void SubscribeToRoundStateForSessionProperties()
    {
        if (spawnedGameManager == null)
        {
            return;
        }

        GameManager gameManager =
            spawnedGameManager.GetComponent<GameManager>();

        if (gameManager == null)
        {
            return;
        }

        // Removed first so a second run of the scene-ready coroutine
        // can't double-subscribe; -= is a no-op if not yet subscribed.
        gameManager.OnStateChanged -= HandleRoundStateChangedForSessionProperties;
        gameManager.OnStateChanged += HandleRoundStateChangedForSessionProperties;
        HandleRoundStateChangedForSessionProperties(gameManager.CurrentState);
    }

    private void HandleRoundStateChangedForSessionProperties(GameState newState)
    {
        if (runner == null || runner.SessionInfo == null)
        {
            return;
        }

        // Matches OnPlayerJoined(): only Waiting spawns a late joiner
        // straight in; every other state queues them until the next
        // round, which is what "InProgress" tells the browser.
        string matchState =
            newState == GameState.Waiting ? "Waiting" : "InProgress";

        runner.SessionInfo.UpdateCustomProperties(
            new Dictionary<string, SessionProperty>
            {
                { "MatchState", matchState }
            }
        );
    }

    #endregion

    #region Player Spawning

    private void SpawnPlayerMarble(
        NetworkRunner runner,
        PlayerRef player
    )
    {
        if (playerPrefab == null)
        {
            Debug.LogError(
                "Cannot spawn player marble: " +
                "playerPrefab is not assigned."
            );
            return;
        }

        Vector3 spawnPosition =
            SpawnManager.Instance.GetRandomSpawnPosition();

        int playerDisplayNumber =
            nextPlayerDisplayNumber;

        string lobbyDisplayName = null;
        int lobbyColourIndex = 0;

        if (lobbyPlayerObjects.TryGetValue(player, out NetworkObject lobbyPlayerObject) &&
            lobbyPlayerObject != null)
        {
            LobbyPlayerState lobbyPlayerState =
                lobbyPlayerObject.GetComponent<LobbyPlayerState>();

            if (lobbyPlayerState != null)
            {
                lobbyDisplayName = lobbyPlayerState.DisplayName.ToString();
                lobbyColourIndex = lobbyPlayerState.MarbleColourIndex;
            }
        }

        string resolvedLabel = string.IsNullOrWhiteSpace(lobbyDisplayName)
            ? $"Player {playerDisplayNumber}"
            : lobbyDisplayName;

        NetworkObject spawnedPlayer = runner.Spawn(
            playerPrefab,
            spawnPosition,
            Quaternion.identity,
            player,
            onBeforeSpawned: (spawnRunner, networkObject) =>
            {
                MarbleRoundState initialMarbleState =
                    networkObject.GetComponent<MarbleRoundState>();

                if (initialMarbleState == null)
                {
                    return;
                }

                initialMarbleState.SetPlayerLabel(resolvedLabel);
                initialMarbleState.SetMarbleColourIndex(lobbyColourIndex);
            }
        );

        runner.SetPlayerObject(player, spawnedPlayer);
        pendingPlayers.Remove(player);

        MarbleRoundState marbleState =
            spawnedPlayer.GetComponent<MarbleRoundState>();

        if (marbleState == null)
        {
            return;
        }

        marbleState.SetPlayerNumber(player.RawEncoded);
        marbleState.SetRespawnPosition(spawnPosition);

        nextPlayerDisplayNumber++;
    }

    public void SpawnPendingPlayers()
    {
        if (runner == null || !runner.IsServer)
        {
            return;
        }

        GameManager gameManager = GameManager.Instance;

        if (gameManager == null ||
            !gameManager.IsReady ||
            gameManager.CurrentState != GameState.Waiting)
        {
            return;
        }

        if (!HasSpawnManager())
        {
            return;
        }

        List<PlayerRef> playersToSpawn =
            new List<PlayerRef>(pendingPlayers);

        foreach (PlayerRef player in playersToSpawn)
        {
            if (runner.TryGetPlayerObject(player, out _))
            {
                pendingPlayers.Remove(player);
                continue;
            }

            SpawnPlayerMarble(runner, player);
        }
    }

    private bool HasSpawnManager()
    {
        if (SpawnManager.Instance != null)
        {
            return true;
        }

        Debug.LogError(
            "Cannot spawn marbles: " +
            "SpawnManager instance is missing."
        );

        return false;
    }

    #endregion

    #region AI Spawning

    private int MatchAiCount
    {
        get
        {
            MatchSettingsState matchSettings = MatchSettingsState.Instance;

            if (matchSettings == null)
            {
                return Mathf.Clamp(
                    fallbackAiCount,
                    0,
                    4
                );
            }

            return Mathf.Clamp(
                matchSettings.AiCount,
                0,
                4
            );
        }
    }

    private void SpawnAIMarbles(
        NetworkRunner runner
    )
    {
        if (aiMarblesSpawned)
        {
            return;
        }

        if (!HasSpawnManager())
        {
            return;
        }

        if (aiPrefab == null)
        {
            Debug.LogError(
                "Cannot spawn AI marbles: " +
                "aiPrefab is not assigned."
            );
            return;
        }

        int aiCountForMatch = MatchAiCount;

        for (int i = 0; i < aiCountForMatch; i++)
        {
            Vector3 aiSpawnPosition =
                SpawnManager.Instance
                    .GetRandomSpawnPosition();

            NetworkObject spawnedAI = runner.Spawn(
                aiPrefab,
                aiSpawnPosition,
                Quaternion.identity
            );

            MarbleRoundState marbleState =
                spawnedAI.GetComponent<MarbleRoundState>();

            if (marbleState == null)
            {
                continue;
            }

            int aiDisplayNumber =
                nextAIDisplayNumber;

            marbleState.SetPlayerNumber(
                aiDisplayNumber
            );
            marbleState.SetPlayerLabel(
                $"AI {aiDisplayNumber}"
            );
            marbleState.SetRespawnPosition(
                aiSpawnPosition
            );

            nextAIDisplayNumber++;
        }

        aiMarblesSpawned = true;
    }

    #endregion

    #region Scene-Ready Spawning

    // GameManager is spawned here, once the gameplay scene is
    // active, rather than during the lobby: a lobby-spawned instance
    // would be destroyed by the host's runner.LoadScene() call since
    // it isn't flagged DontDestroyOnLoad, and it has nothing to do
    // until gameplay starts anyway.
    private IEnumerator SpawnGameplayParticipantsWhenReady()
    {
        yield return new WaitUntil(() => SpawnManager.Instance != null);

        SpawnGameManagerIfNeeded(runner);

        yield return new WaitUntil(() =>
            GameManager.Instance != null &&
            GameManager.Instance.IsReady &&
            GameManager.Instance.CurrentState == GameState.Waiting
        );

        SpawnPendingPlayers();
        SpawnAIMarbles(runner);
        GameManager.Instance?.StartCountdown();
        SubscribeToRoundStateForSessionProperties();
    }

    #endregion

    #region Input

    public void OnInput(
        NetworkRunner runner,
        NetworkInput input
    )
    {
        Vector2 movement = Vector2.zero;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed ||
                Keyboard.current.upArrowKey.isPressed)
            {
                movement.y += 1f;
            }

            if (Keyboard.current.sKey.isPressed ||
                Keyboard.current.downArrowKey.isPressed)
            {
                movement.y -= 1f;
            }

            if (Keyboard.current.dKey.isPressed ||
                Keyboard.current.rightArrowKey.isPressed)
            {
                movement.x += 1f;
            }

            if (Keyboard.current.aKey.isPressed ||
                Keyboard.current.leftArrowKey.isPressed)
            {
                movement.x -= 1f;
            }
        }

        MarbleInputData inputData =
            new MarbleInputData
            {
                Movement = movement.normalized
            };

        input.Set(inputData);
    }

    #endregion

    #region Session List Callback

    // Replaces the previous room snapshot with the latest list
    // supplied by Fusion's matchmaking lobby.
    public void OnSessionListUpdated(
        NetworkRunner runner,
        List<SessionInfo> sessionList
    )
    {
        // Built up locally and published in one step at the end.
        // Clearing availableRooms up front meant any failure part-way
        // through the loop left the browser showing a truncated list,
        // with the OnAvailableRoomsChanged below never reached to
        // correct it.
        List<RoomListItemData> refreshedRooms = new();

        foreach (SessionInfo session in sessionList)
        {
            // Every session in this list was advertised by some other
            // peer, so one malformed session must cost at most its own
            // row. With the TryRead helpers below nothing in here is
            // expected to throw, but this is a Fusion callback: an
            // escaping exception aborts Fusion's whole callback loop
            // (see the note on TryReadInt), so it is worth containing
            // rather than trusting that assumption to hold.
            try
            {
                int aiCount =
                    TryReadInt(session, "AiCount", out int readAiCount)
                        ? readAiCount
                        : 0;

                string matchState =
                    TryReadString(session, "MatchState", out string readMatchState)
                        ? readMatchState
                        : "Waiting";

                string hostName =
                    TryReadString(session, "HostName", out string readHostName)
                        ? readHostName
                        : session.Name;

                RoomListItemData roomData =
                    new RoomListItemData(
                        session.Name,
                        session.PlayerCount,
                        session.MaxPlayers,
                        session.IsOpen,
                        session.IsVisible,
                        aiCount,
                        matchState,
                        hostName
                    );

                refreshedRooms.Add(roomData);

                Debug.Log(
                    $"Room: {roomData.RoomName}, " +
                    $"Host: {roomData.HostName}, " +
                    $"Players: {roomData.PlayerCount}/" +
                    $"{roomData.MaxPlayers}, " +
                    $"AI: {roomData.AiCount}, State: {roomData.MatchState}, " +
                    $"Joinable: {roomData.CanJoin}"
                );
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    "Skipped a session in the room list because it " +
                    "could not be read: " +
                    $"{exception.GetType().Name} - {exception.Message}"
                );
            }
        }

        // availableRooms is handed out as AvailableRooms, so refresh it
        // in place rather than swapping the reference.
        availableRooms.Clear();
        availableRooms.AddRange(refreshedRooms);

        // Always fires, including when every session was skipped, so
        // the browser is told to redraw even on a bad snapshot.
        OnAvailableRoomsChanged?.Invoke();
    }

    // Reads an int session property without trusting the type the
    // advertising peer declared it with.
    //
    // TryGetValue only guards against a missing key. The value behind
    // a present key is whatever peer created that session put there,
    // and Fusion's SessionProperty-to-int conversion throws
    // InvalidCastException when the stored value is not an int - so
    // "AiCount" arriving as a string threw out of this callback.
    // Fusion catches that, but its catch wraps the loop over every
    // registered INetworkRunnerCallbacks, so one bad cast also denies
    // the update to every callback queued behind this one.
    //
    // IsInt is a plain type test rather than a conversion, so checking
    // it first makes the read total: a missing, null, or wrong-typed
    // property returns false and the caller falls back to its default.
    //
    // Note that Fusion drops properties whose type it does not support
    // (float, byte[], ...) while building this dictionary, so those
    // arrive as an absent key rather than as a bad value - it is the
    // supported-but-wrong types (int/string/bool) that reach here.
    private static bool TryReadInt(
        SessionInfo session,
        string key,
        out int value
    )
    {
        if (session.Properties != null
            && session.Properties.TryGetValue(key, out SessionProperty property)
            && property != null
            && property.IsInt)
        {
            value = (int)property;
            return true;
        }

        value = default;
        return false;
    }

    // String counterpart of TryReadInt - see the note there for why
    // the type is tested rather than the conversion trusted.
    private static bool TryReadString(
        SessionInfo session,
        string key,
        out string value
    )
    {
        if (session.Properties != null
            && session.Properties.TryGetValue(key, out SessionProperty property)
            && property != null
            && property.IsString)
        {
            value = (string)property;
            return true;
        }

        value = default;
        return false;
    }

    #endregion

    #region Session End Handling

    // Handles session endings we did not initiate ourselves - the host
    // ended the room, the connection dropped, or a connect attempt
    // failed. Always logs (useful even when guarded out below), but
    // only tears down state and navigates once per unexpected event -
    // see the isIntentionalShutdown/isReturningToMenu guards. Events
    // from a runner that is no longer current are ignored.
    private void HandleUnexpectedSessionEnd(
        NetworkRunner endedRunner,
        string logMessage
    )
    {
        Debug.Log(logMessage);

        // ReferenceEquals because Unity's == treats a destroyed runner
        // as equal to null.
        if (!ReferenceEquals(endedRunner, runner))
        {
            return;
        }

        if (isIntentionalShutdown || isReturningToMenu)
        {
            return;
        }

        isReturningToMenu = true;

        if (runner != null)
        {
            Destroy(runner);
            runner = null;
        }

        ResetSessionState();
        ReturnToMainMenuIfNeeded("Returning to menu after session end");
    }

    #endregion

    #region Remaining Fusion Callbacks

    public void OnInputMissing(
        NetworkRunner runner,
        PlayerRef player,
        NetworkInput input
    )
    {
    }

    public void OnShutdown(
        NetworkRunner runner,
        ShutdownReason shutdownReason
    )
    {
        HandleUnexpectedSessionEnd(
            runner,
            $"Session ended: {shutdownReason}"
        );
    }

    public void OnConnectedToServer(
        NetworkRunner runner
    )
    {
    }

    public void OnDisconnectedFromServer(
        NetworkRunner runner,
        NetDisconnectReason reason
    )
    {
        HandleUnexpectedSessionEnd(
            runner,
            $"Disconnected from server: {reason}"
        );
    }

    public void OnConnectRequest(
        NetworkRunner runner,
        NetworkRunnerCallbackArgs.ConnectRequest request,
        byte[] token
    )
    {
    }

    public void OnConnectFailed(
        NetworkRunner runner,
        NetAddress remoteAddress,
        NetConnectFailedReason reason
    )
    {
        HandleUnexpectedSessionEnd(
            runner,
            $"Failed to connect: {reason}"
        );
    }

    public void OnUserSimulationMessage(
        NetworkRunner runner,
        SimulationMessagePtr message
    )
    {
    }

    public void OnCustomAuthenticationResponse(
        NetworkRunner runner,
        Dictionary<string, object> data
    )
    {
    }

    public void OnHostMigration(
        NetworkRunner runner,
        HostMigrationToken hostMigrationToken
    )
    {
    }

    public void OnSceneLoadDone(
        NetworkRunner runner
    )
    {
        Debug.Log(
            $"Fusion scene load finished: {SceneManager.GetActiveScene().name}."
        );

        if (!runner.IsServer)
        {
            return;
        }

        gameplaySceneReady = true;

        StartCoroutine(SpawnGameplayParticipantsWhenReady());
    }

    public void OnSceneLoadStart(
        NetworkRunner runner
    )
    {
    }

    public void OnObjectEnterAOI(
        NetworkRunner runner,
        NetworkObject obj,
        PlayerRef player
    )
    {
    }

    public void OnObjectExitAOI(
        NetworkRunner runner,
        NetworkObject obj,
        PlayerRef player
    )
    {
    }

    public void OnReliableDataReceived(
        NetworkRunner runner,
        PlayerRef player,
        ReliableKey key,
        System.ArraySegment<byte> data
    )
    {
    }

    public void OnReliableDataProgress(
        NetworkRunner runner,
        PlayerRef player,
        ReliableKey key,
        float progress
    )
    {
    }

    #endregion
}

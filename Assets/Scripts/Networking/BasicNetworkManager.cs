using UnityEngine;
using UnityEngine.InputSystem;
using Fusion;
using Fusion.Sockets;
using System.Threading.Tasks;
using System.Collections.Generic;

public class BasicNetworkManager : MonoBehaviour, INetworkRunnerCallbacks
{
    [Header("Prefabs")]
    [SerializeField] private NetworkObject playerPrefab;
    [SerializeField] private NetworkObject aiPrefab;
    [SerializeField] private NetworkObject gameManagerPrefab;

    [Header("AI Settings")]
    [SerializeField] private int aiCount = 1;

    private bool aiMarblesSpawned = false;
    private NetworkRunner runner;
    private int nextPlayerDisplayNumber = 1;
    private int nextAIDisplayNumber = 1;
    private NetworkObject spawnedGameManager;
    private readonly HashSet<PlayerRef> pendingPlayers = new();

    public static BasicNetworkManager Instance { get; private set; }

    public bool IsServer
    {
        get 
        {
            return runner != null && runner.IsServer;
        }
    }

    private bool HasSpawnManager()
    {
        if (SpawnManager.Instance != null)
        {
            return true;
        }

        Debug.LogError("Cannot spawn marbles: SpawnManager instance is missing.");
        return false;
    }

    private void Awake()
    {
        Instance = this;
    }


    private async void Start()
    {
        await StartFusionSession();
    }

    private async Task StartFusionSession()
    {
        runner = gameObject.AddComponent<NetworkRunner>();
        runner.AddCallbacks(this);

        var result = await runner.StartGame(new StartGameArgs
        {
            GameMode = GameMode.AutoHostOrClient,
            SessionName = "PhotonTestRoom",
            SceneManager = gameObject.AddComponent<NetworkSceneManagerDefault>()
        });

        if (result.Ok)
        {
            Debug.Log("Fusion session started successfully.");
        }
        else
        {
            Debug.LogError($"Fusion failed to start: {result.ShutdownReason}");
        }
    }

    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
    {
        Debug.Log($"Player joined: {player}. Local player is: {runner.LocalPlayer}. IsServer: {runner.IsServer}");

        if (runner.IsServer)
        {

            SpawnGameManagerIfNeeded(runner);

            if (runner.TryGetPlayerObject(player, out _))
                { return; }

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
            SpawnAIMarbles(runner);
        }
    }

    private void SpawnGameManagerIfNeeded(NetworkRunner runner)
    {
        if (spawnedGameManager != null)
        {
            return;
        }

        if (gameManagerPrefab == null)
        {
            Debug.LogError("Cannot spawn GameManager: gameManagerPrefab is not assigned.");
            return;
        }

        spawnedGameManager = runner.Spawn(
            gameManagerPrefab,
            Vector3.zero,
            Quaternion.identity
        );
    }

    private void SpawnPlayerMarble(
        NetworkRunner runner,
        PlayerRef player)
    {
        Vector3 spawnPosition = SpawnManager.Instance.GetRandomSpawnPosition();

        NetworkObject spawnedPlayer = runner.Spawn(
            playerPrefab,
            spawnPosition,
            Quaternion.identity,
            player
        );

        //register spawned marble
        runner.SetPlayerObject(player, spawnedPlayer);
        pendingPlayers.Remove(player);

        MarbleRoundState marbleState = spawnedPlayer.GetComponent<MarbleRoundState>();

        if (marbleState != null)
        {
            int playerDisplayNumber = nextPlayerDisplayNumber;

            marbleState.SetPlayerNumber(player.RawEncoded);
            marbleState.SetPlayerLabel($"Player {playerDisplayNumber}");
            marbleState.SetRespawnPosition(spawnPosition);

            nextPlayerDisplayNumber++;
        }
    }

    public void SpawnPendingPlayers()
    {
        if (runner == null || !runner.IsServer) { return; }

        GameManager gameManager = GameManager.Instance;

        if (gameManager == null ||
            !gameManager.IsReady ||
            gameManager.CurrentState != GameState.Waiting)
        { return; }

        if (!HasSpawnManager()) { return; }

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

    private void SpawnAIMarbles(NetworkRunner runner)
    {
        if (aiMarblesSpawned)
        {
            return;
        }

        if (!HasSpawnManager())
        {
            return;
        }

        for (int i = 0; i < aiCount; i++)
        {

            Vector3 aiSpawnPosition = SpawnManager.Instance.GetRandomSpawnPosition();

            NetworkObject spawnedAI = runner.Spawn(
                aiPrefab,
                aiSpawnPosition,
                Quaternion.identity
            );

            MarbleRoundState marbleState = spawnedAI.GetComponent<MarbleRoundState>();

            if (marbleState != null)
            {
                int aiDisplayNumber = nextAIDisplayNumber;

                marbleState.SetPlayerNumber(aiDisplayNumber);
                marbleState.SetPlayerLabel($"AI {aiDisplayNumber}");
                marbleState.SetRespawnPosition(aiSpawnPosition);

                nextAIDisplayNumber++;
            }
        }
        aiMarblesSpawned = true;
    }

    public void OnInput(NetworkRunner runner, NetworkInput input)
    {
        Vector2 movement = Vector2.zero;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed)
                movement.y += 1f;

            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed)
                movement.y -= 1f;

            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
                movement.x += 1f;

            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
                movement.x -= 1f;
        }

        MarbleInputData inputData = new MarbleInputData
        {
            Movement = movement.normalized
        };

        input.Set(inputData);
    }

    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player) 
    {
        if (!runner.IsServer)
        { return; }

        pendingPlayers.Remove(player);

        bool hadSpawnedMarble = runner.TryGetPlayerObject(
            player,
            out NetworkObject marbleObject
        );

        if (hadSpawnedMarble)
        {
            MarbleRoundState leavingMarble =
                marbleObject.GetComponent<MarbleRoundState>();

            runner.Despawn(marbleObject);
            GameManager.Instance?.ParticipantLeft(leavingMarble);
        }
    }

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
                    out NetworkObject playerObject) && playerObject != null;

            bool roundLocked = 
                gameManager.CurrentState == GameState.Countdown ||
                gameManager.CurrentState == GameState.InProgress;

            return !hasPlayerObject && roundLocked;
        }
    }

    public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }

    public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason) { }

    public void OnConnectedToServer(NetworkRunner runner) { }

    public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) { }

    public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }

    public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) { }

    public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }

    public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }

    public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }

    public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }

    public void OnSceneLoadDone(NetworkRunner runner) { }

    public void OnSceneLoadStart(NetworkRunner runner) { }

    public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }

    public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }

    public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, System.ArraySegment<byte> data) { }

    public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
}
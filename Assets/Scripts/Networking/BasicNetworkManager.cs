using UnityEngine;
using UnityEngine.InputSystem;
using Fusion;
using Fusion.Sockets;
using System.Threading.Tasks;
using System.Collections.Generic;

public class BasicNetworkManager : MonoBehaviour, INetworkRunnerCallbacks
{
    [SerializeField] private NetworkObject playerPrefab;
    [SerializeField] private NetworkObject aiPrefab;
    [SerializeField] private int aiCount = 1;
    [SerializeField] private float minSpawnDistance = 2f;
    [SerializeField] private int maxSpawnAttempts = 20;
    [SerializeField] private Transform northWall;
    [SerializeField] private Transform southWall;
    [SerializeField] private Transform eastWall;
    [SerializeField] private Transform westWall;

    [SerializeField] private float spawnY = 5f;
    [SerializeField] private float wallPadding = 1.5f;

    private bool aiMarblesSpawned = false;
    private NetworkRunner runner;
    private int nextPlayerDisplayNumber = 1;
    private int nextAIDisplayNumber = 1;
    public static BasicNetworkManager Instance { get; private set; }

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
                Vector3 spawnPosition = GetRandomSpawnPosition();

            NetworkObject spawnedPlayer = runner.Spawn(
                playerPrefab,
                spawnPosition,
                Quaternion.identity,
                player
            );

            MarbleReset marbleReset = spawnedPlayer.GetComponent<MarbleReset>();

            if (marbleReset != null)
            {
                int playerDisplayNumber = nextPlayerDisplayNumber;

                marbleReset.SetPlayerNumber(player.RawEncoded);
                marbleReset.SetPlayerLabel($"Player {playerDisplayNumber}");
                marbleReset.SetRespawnPosition(spawnPosition);

                nextPlayerDisplayNumber++;
            }

            SpawnAIMarbles(runner);
        }
    }

    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player) { }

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

    private void SpawnAIMarbles(NetworkRunner runner)
    {
        if (aiMarblesSpawned)
        {
            return;
        }

        for (int i = 0; i < aiCount; i++)
        {
            Vector3 aiSpawnPosition = GetRandomSpawnPosition();

            NetworkObject spawnedAI = runner.Spawn(
                aiPrefab,
                aiSpawnPosition,
                Quaternion.identity
            );

            MarbleReset marbleReset = spawnedAI.GetComponent<MarbleReset>();

            if (marbleReset != null)
            {
                int aiDisplayNumber = nextAIDisplayNumber;

                marbleReset.SetPlayerNumber(aiDisplayNumber);
                marbleReset.SetPlayerLabel($"AI {aiDisplayNumber}");
                marbleReset.SetRespawnPosition(aiSpawnPosition);

                nextAIDisplayNumber++;
            }
        }
        aiMarblesSpawned = true;
    }

    private Vector3 GetRandomSpawnPosition() 
    {
        Vector3 candidatePosition = Vector3.zero;
        float minX = westWall.position.x + wallPadding;
        float maxX = eastWall.position.x - wallPadding;
        float minZ = southWall.position.z + wallPadding;
        float maxZ = northWall.position.z - wallPadding;

        for (int attempt = 0; attempt < maxSpawnAttempts; attempt++)
        {
            //choose random x between min x and max x
            float randomX = Random.Range(minX, maxX);
            float randomZ = Random.Range(minZ, maxZ);

            candidatePosition = new Vector3(randomX, spawnY, randomZ);

            if (IsSpawnPositionValid(candidatePosition))
            {
                return candidatePosition;
            }
        }
        Debug.LogWarning("Could not find a clear spawn position. Using last generated position.");
        return candidatePosition;
    }

    private bool IsSpawnPositionValid(Vector3 candidatePosition)
    {
        MarbleReset[] existingMarbles = FindObjectsByType<MarbleReset>(FindObjectsSortMode.None);

        foreach (MarbleReset marble in existingMarbles)
        {
            float distance = Vector3.Distance(candidatePosition, marble.transform.position);

            if (distance < minSpawnDistance)
            {
                return false;
            }
        }

        return true;
    }

    public void RandomiseMarbleRespawns()
    {
        MarbleReset[] marbles = FindObjectsByType<MarbleReset>(FindObjectsSortMode.None);

        foreach (MarbleReset marble in marbles)
        {
            Vector3 newSpawnPosition = GetRandomSpawnPosition();
            marble.SetRespawnPosition(newSpawnPosition);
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

    private void Awake()
    {
        Instance = this;
    }
}
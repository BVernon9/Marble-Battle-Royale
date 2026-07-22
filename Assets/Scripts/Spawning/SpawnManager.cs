using UnityEngine;

public class SpawnManager : MonoBehaviour
{
    [Header("Spawn Bounds")]
    [SerializeField] private Transform northWall;
    [SerializeField] private Transform southWall;
    [SerializeField] private Transform eastWall;
    [SerializeField] private Transform westWall;

    [Header("Spawn Settings")]
    [SerializeField] private float spawnY = 5f;
    [SerializeField] private float wallPadding = 1.5f;
    [SerializeField] private float minSpawnDistance = 2f;
    [SerializeField] private int maxSpawnAttempts = 20;

    public static SpawnManager Instance { get; private set; }

    public Vector3 GetRandomSpawnPosition() 
    {
        if (northWall == null || southWall == null || eastWall == null || westWall == null)
        {
            Debug.LogError("SpawnManager is missing one or more wall references.");
            return Vector3.zero;
        }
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
        MarbleRoundState[] existingMarbles = FindObjectsByType<MarbleRoundState>(FindObjectsSortMode.None);

        foreach (MarbleRoundState marble in existingMarbles)
        {
            Vector2 candidateXZ = new Vector2(candidatePosition.x, candidatePosition.z);
            Vector2 marbleXZ = new Vector2(marble.transform.position.x, marble.transform.position.z);

            float distance = Vector2.Distance(candidateXZ, marbleXZ);

            if (distance < minSpawnDistance)
            {
                return false;
            }
        }

        return true;
    }

    public void RandomiseMarbleRespawns()
    {
        MarbleRoundState[] marbles = FindObjectsByType<MarbleRoundState>(FindObjectsSortMode.None);

        foreach (MarbleRoundState marble in marbles)
        {
            Vector3 newSpawnPosition = GetRandomSpawnPosition();

            Debug.Log(
                $"Assigned {marble.PlayerLabel} respawn: {newSpawnPosition}"
            );

            marble.SetRespawnPosition(newSpawnPosition);
        }
    }

    private void Awake()
    {
        Instance = this;
    }
}

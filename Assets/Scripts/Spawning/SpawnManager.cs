using UnityEngine;

public class SpawnManager : MonoBehaviour
{
    [Header("Arena")]
    [SerializeField] private GameObject arenaRoot;

    [Header("Spawn Settings")]
    [SerializeField] private float minSpawnDistance = 2f;
    [SerializeField] private int maxSpawnAttempts = 20;

    private SpawnArea[] spawnAreas;

    public static SpawnManager Instance { get; private set; }

    public Vector3 GetRandomSpawnPosition() 
    {
        if (arenaRoot == null || spawnAreas.Length == 0)
        {
            Debug.Log("arenaroot not provided or spawnareas missing");
            return Vector3.zero;
        }

        Vector3 candidatePosition = Vector3.zero;
        for (int attempt = 0; attempt < maxSpawnAttempts; attempt++)
        {
            //choose random x between min x and max x
            int randomAreaIndex = Random.Range(0, spawnAreas.Length);
            SpawnArea chosenArea = spawnAreas[randomAreaIndex];
            candidatePosition = chosenArea.GetRandomPointInArea();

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
        spawnAreas = arenaRoot.GetComponentsInChildren<SpawnArea>();
    }
}

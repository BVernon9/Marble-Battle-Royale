using System.Collections.Generic;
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
        // Single spawn into a live scene: avoid where marbles currently are.
        MarbleRoundState[] existingMarbles = FindObjectsByType<MarbleRoundState>(FindObjectsSortMode.None);
        List<Vector3> occupiedPositions = new List<Vector3>(existingMarbles.Length);

        foreach (MarbleRoundState marble in existingMarbles)
        {
            occupiedPositions.Add(marble.transform.position);
        }

        return GetRandomSpawnPosition(occupiedPositions);
    }

    private Vector3 GetRandomSpawnPosition(List<Vector3> occupiedPositions)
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

            if (IsSpawnPositionValid(candidatePosition, occupiedPositions))
            {
                return candidatePosition;
            }
        }

        Debug.LogWarning("Could not find a clear spawn position. Using last generated position.");
        return candidatePosition;
    }

    private bool IsSpawnPositionValid(Vector3 candidatePosition, List<Vector3> occupiedPositions)
    {
        Vector2 candidateXZ = new Vector2(candidatePosition.x, candidatePosition.z);

        foreach (Vector3 occupiedPosition in occupiedPositions)
        {
            Vector2 occupiedXZ = new Vector2(occupiedPosition.x, occupiedPosition.z);

            float distance = Vector2.Distance(candidateXZ, occupiedXZ);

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

        // Every marble is about to be moved, so their current positions don't matter.
        // Only the respawn points already handed out in this pass need keeping apart.
        List<Vector3> claimedPositions = new List<Vector3>(marbles.Length);

        foreach (MarbleRoundState marble in marbles)
        {
            Vector3 newSpawnPosition = GetRandomSpawnPosition(claimedPositions);
            claimedPositions.Add(newSpawnPosition);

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

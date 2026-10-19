using System.Collections;
using System.Collections.Generic;
using Fusion;
using TMPro;
using UnityEngine;

public class LobbyPlayerListController : MonoBehaviour
{
    private const float RefreshIntervalSeconds = 0.5f;

    [SerializeField] private LobbyPlayerRowView rowPrefab;
    [SerializeField] private Transform rowContainer;
    [SerializeField] private TMP_Text playerCountText;

    private readonly List<LobbyPlayerRowView> spawnedRows = new();
    private Coroutine refreshCoroutine;

    private void OnEnable()
    {
        refreshCoroutine = StartCoroutine(RefreshRosterLoop());
    }

    private void OnDisable()
    {
        if (refreshCoroutine != null)
        {
            StopCoroutine(refreshCoroutine);
        }
    }

    private IEnumerator RefreshRosterLoop()
    {
        while (true)
        {
            RefreshRoster();
            yield return new WaitForSeconds(RefreshIntervalSeconds);
        }
    }

    private void RefreshRoster()
    {
        LobbyPlayerState[] players =
            FindObjectsByType<LobbyPlayerState>(FindObjectsSortMode.None);

        playerCountText.text = players.Length.ToString();

        Color[] marbleColours = GetMarbleColours();
        PlayerRef hostPlayer = GetHostPlayer();

        // Rows are reused and re-bound rather than destroyed and
        // re-instantiated every refresh, so an idle lobby costs no
        // Instantiate/Destroy churn. Rows are only created or destroyed
        // when the player count actually changes, and a destroyed row
        // leaves spawnedRows in the same step, so the list always holds
        // exactly the rows this controller still owns - even though
        // Destroy() itself is deferred to the end of the frame.
        while (spawnedRows.Count < players.Length)
        {
            spawnedRows.Add(Instantiate(rowPrefab, rowContainer));
        }

        while (spawnedRows.Count > players.Length)
        {
            int lastIndex = spawnedRows.Count - 1;
            Destroy(spawnedRows[lastIndex].gameObject);
            spawnedRows.RemoveAt(lastIndex);
        }

        for (int index = 0; index < players.Length; index++)
        {
            LobbyPlayerState player = players[index];

            spawnedRows[index].Bind(
                player.DisplayName.ToString(),
                ResolveMarbleColour(marbleColours, player.MarbleColourIndex),
                player.Player == hostPlayer
            );
        }
    }

    private static Color ResolveMarbleColour(
        Color[] marbleColours,
        int colourIndex
    )
    {
        if (marbleColours == null || marbleColours.Length == 0)
        {
            return Color.white;
        }

        int safeIndex = Mathf.Clamp(
            colourIndex,
            0,
            marbleColours.Length - 1
        );

        return marbleColours[safeIndex];
    }

    private static Color[] GetMarbleColours()
    {
        NetworkSessionManager sessionManager = NetworkSessionManager.Instance;

        if (sessionManager == null || sessionManager.PlayerPrefab == null)
        {
            return null;
        }

        MarbleRoundState marbleRoundState =
            sessionManager.PlayerPrefab.GetComponent<MarbleRoundState>();

        return marbleRoundState != null
            ? marbleRoundState.MarbleColours
            : null;
    }

    private static PlayerRef GetHostPlayer()
    {
        return MatchSettingsState.Instance != null
            ? MatchSettingsState.Instance.HostPlayer
            : default;
    }
}

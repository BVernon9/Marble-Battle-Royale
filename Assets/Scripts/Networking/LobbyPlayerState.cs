using Fusion;
using UnityEngine;

public class LobbyPlayerState : NetworkBehaviour
{

    #region Networked Properties

    [Networked]
    public NetworkString<_16> DisplayName { get; private set; }

    [Networked]
    public int MarbleColourIndex { get; private set; }

    #endregion

    #region Public Properties

    public PlayerRef Player =>
        Object.InputAuthority;

    #endregion

    #region Unity Lifecycle

    public override void Spawned()
    {
        if (Object.HasStateAuthority)
        {
            if (DisplayName.Length == 0)
            {
                DisplayName = "Player";
            }
        }

        if (Object.HasInputAuthority)
        {
            SettingsManager settings = SettingsManager.Instance;

            string requestedName = settings != null
                ? settings.DisplayName
                : "Player";

            int requestedColourIndex = settings != null
                ? settings.MarbleColourIndex
                : 0;

            RpcSubmitLobbyData(
                requestedName,
                requestedColourIndex
                );
        }
    }

    [Rpc(RpcSources.InputAuthority,RpcTargets.StateAuthority)]
    private void RpcSubmitLobbyData(
        NetworkString<_16> requestedName,
        int requestedColourIndex
    )
    {
        string cleanedName =
            requestedName.ToString().Trim();

        if (string.IsNullOrWhiteSpace(cleanedName))
        {
            cleanedName = "Player";
        }

        int safeColourIndex =
            Mathf.Max(0, requestedColourIndex);

        DisplayName = cleanedName;
        MarbleColourIndex = safeColourIndex;
    }

    #endregion
}

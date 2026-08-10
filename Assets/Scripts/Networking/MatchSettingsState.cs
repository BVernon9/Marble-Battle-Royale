using Fusion;
using UnityEngine;

public class MatchSettingsState : NetworkBehaviour
{
    #region Networked Properties

    [Networked]
    public int AiCount { get; private set; }

    [Networked]
    public int MaxPlayers { get; private set; }

    #endregion

    #region Serialized Fields

    [SerializeField] private int defaultAiCount = 1;
    [SerializeField] private int defaultMaxPlayers = 4;

    #endregion

    public override void Spawned()
    {
        if (!Object.HasStateAuthority)
        {
            return;
        }

        AiCount = defaultAiCount;
        MaxPlayers = defaultMaxPlayers;
    }
}

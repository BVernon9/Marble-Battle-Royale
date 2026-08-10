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


    #region Unity Lifecycle
    public override void Spawned()
    {
        if (!Object.HasStateAuthority)
        {
            return;
        }

        AiCount = defaultAiCount;
        MaxPlayers = defaultMaxPlayers;
    }

    #endregion

    #region Host Configuration

    public void SetAiCount(int newAiCount)
    {
        if (!Object.HasStateAuthority)
        {
            return;
        }

        int safeAiCount = Mathf.Clamp(newAiCount, 0, 4);
        AiCount = safeAiCount;
    }

    public void SetMaxPlayers(int newMaxPlayers)
    {
        if (!Object.HasStateAuthority)
        {
            return;
        }

        int safeMaxPlayers = Mathf.Clamp(newMaxPlayers, 2, 8);
        MaxPlayers = safeMaxPlayers;
    }

    #endregion
}

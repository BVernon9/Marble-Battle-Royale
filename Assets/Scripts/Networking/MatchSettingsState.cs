using System;
using Fusion;
using UnityEngine;

public class MatchSettingsState : NetworkBehaviour
{
    public event Action<int> OnAiCountChanged;
    public event Action<int> OnMaxPlayersChanged;

    #region Network

    [Networked, OnChangedRender(nameof(OnAiCountRender))]
    public int AiCount { get; private set; }

    [Networked, OnChangedRender(nameof(OnMaxPlayersRender))]
    public int MaxPlayers { get; private set; }

    // Recorded explicitly rather than relying on Object.StateAuthority:
    // this object is spawned without input authority, so
    // StateAuthority reads as PlayerRef.None for every peer, host
    // included - there is no other reliable way to identify the host.
    [Networked]
    public PlayerRef HostPlayer { get; private set; }

    #endregion

    #region Serialized Fields

    [SerializeField] private int defaultAiCount = 1;
    [SerializeField] private int defaultMaxPlayers = 8;

    #endregion

    private void OnAiCountRender()
    {
        OnAiCountChanged?.Invoke(AiCount);
    }

    private void OnMaxPlayersRender()
    {
        OnMaxPlayersChanged?.Invoke(MaxPlayers);
    }


    #region Unity Lifecycle
    public override void Spawned()
    {
        Instance = this;

        if (!Object.HasStateAuthority)
        {
            return;
        }

        AiCount = defaultAiCount;
        MaxPlayers = defaultMaxPlayers;
        HostPlayer = Runner.LocalPlayer;
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        // Guard against a stale Despawned() call (e.g. from an old
        // session's object) clobbering a newer, still-valid Instance.
        if (Instance == this)
        {
            Instance = null;
        }
    }

    #endregion

    #region Host Configuration

    public void SetAiCount(int newAiCount)
    {
        if (!Object.HasStateAuthority)
        {
            return;
        }

        AiCount = Mathf.Clamp(newAiCount, 0, 4);
    }

    public void SetMaxPlayers(int newMaxPlayers)
    {
        if (!Object.HasStateAuthority)
        {
            return;
        }

        MaxPlayers = Mathf.Clamp(newMaxPlayers, 2, 8);
    }

    #endregion

    #region Singleton

    public static MatchSettingsState Instance { get; private set; }

    #endregion
}

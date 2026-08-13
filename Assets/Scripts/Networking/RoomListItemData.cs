// Holds the session information needed to display one room
// in the server browser without exposing Fusion-specific types.
public sealed class RoomListItemData
{
    #region Public Properties

    public string RoomName { get; }
    public int PlayerCount { get; }
    public int MaxPlayers { get; }
    public bool IsOpen { get; }
    public bool IsVisible { get; }
    public int AiCount { get; }
    public string MatchState { get; }
    public string HostName { get; }

    #endregion

    #region Construction

    public RoomListItemData(
        string roomName,
        int playerCount,
        int maxPlayers,
        bool isOpen,
        bool isVisible,
        int aiCount,
        string matchState,
        string hostName
    )
    {
        RoomName = roomName;
        PlayerCount = playerCount;
        MaxPlayers = maxPlayers;
        IsOpen = isOpen;
        IsVisible = isVisible;
        AiCount = aiCount;
        MatchState = matchState;
        HostName = hostName;
    }

    #endregion

    public bool CanJoin => PlayerCount < MaxPlayers &&
            IsOpen &&
            IsVisible;

}

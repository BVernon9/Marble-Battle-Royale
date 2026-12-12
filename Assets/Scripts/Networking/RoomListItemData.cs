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

    // Display-only room name: the technical RoomName (SessionName)
    // keeps its "'s Game" suffix for matchmaking uniqueness - this is
    // the "'s Room" label shown to players, derived from the host's
    // raw display name (HostName), not the technical session name.
    //
    // HostName is remote, player-supplied data and is stored raw, as is
    // the display name LobbyPanelController passes in from the
    // networked roster. Either way, pass the name through
    // DisplayNameSanitiser.ToSafeDisplayName() before formatting it for
    // a TMP_Text, or it is parsed as rich-text markup - see
    // RoomRowView.Bind. RoomName is row identity and matchmaking input
    // only, and is never rendered.
    public static string FormatRoomName(string hostName) =>
        $"{hostName}'s Room";

}

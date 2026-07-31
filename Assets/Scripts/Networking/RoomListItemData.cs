public class RoomListItemData
{
    public string RoomName { get; }
    public int PlayerCount { get; }
    public int MaxPlayers { get; }
    public bool IsOpen { get; }
    public bool IsVisible { get; }

    public RoomListItemData(
        string roomName,
        int playerCount,
        int maxPlayers,
        bool isOpen,
        bool isVisible
    )
    {
        RoomName = roomName;
        PlayerCount = playerCount;
        MaxPlayers = maxPlayers;
        IsOpen = isOpen;
        IsVisible = isVisible;
    }
}
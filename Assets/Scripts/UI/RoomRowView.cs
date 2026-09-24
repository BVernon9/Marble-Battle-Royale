using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RoomRowView : MonoBehaviour
{
    [SerializeField] private TMP_Text roomNameText;
    [SerializeField] private TMP_Text playerCountText;
    [SerializeField] private TMP_Text roundStateText;
    [SerializeField] private GameObject selectedOverlay;
    [SerializeField] private GameObject selectionBar;
    [SerializeField] private Button rowButton;

    public string RoomName { get; private set; }

    public void Bind(RoomListItemData data, Action<string> onRowSelected)
    {
        RoomName = data.RoomName;

        // HostName is a remote, player-supplied session property, so it
        // is sanitised before it reaches TMP. The cap applies to the
        // name alone rather than to the formatted label, or it would
        // eat the "'s Room" suffix.
        roomNameText.text = RoomListItemData.FormatRoomName(
            DisplayNameSanitiser.ToSafeDisplayName(data.HostName)
        );
        playerCountText.text = $"{data.PlayerCount} / {data.MaxPlayers}";
        roundStateText.text = GetRoundStateLabel(data);

        rowButton.onClick.RemoveAllListeners();
        rowButton.onClick.AddListener(() => onRowSelected?.Invoke(RoomName));
    }

    public void SetSelected(bool isSelected)
    {
        if (selectedOverlay != null)
        {
            selectedOverlay.SetActive(isSelected);
        }

        if (selectionBar != null)
        {
            selectionBar.SetActive(isSelected);
        }
    }

    private static string GetRoundStateLabel(RoomListItemData data)
    {
        if (data.PlayerCount >= data.MaxPlayers)
        {
            return "FULL";
        }

        if (data.MatchState == "InProgress")
        {
            return "IN PROGRESS";
        }

        return "OPEN";
    }
}

using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LobbyPlayerRowView : MonoBehaviour
{
    [SerializeField] private Image marbleIconImage;
    [SerializeField] private TMP_Text playerNameText;
    [SerializeField] private GameObject hostBadge;

    public void Bind(
        string playerName,
        Color marbleColour,
        bool isHost
    )
    {
        playerNameText.text = playerName;
        marbleIconImage.color = marbleColour;
        hostBadge.SetActive(isHost);
    }
}

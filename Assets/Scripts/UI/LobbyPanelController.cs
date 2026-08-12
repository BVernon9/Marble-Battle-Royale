using UnityEngine;
using UnityEngine.UI;

public class LobbyPanelController : MonoBehaviour
{
    [SerializeField] private Button leaveButton;
    [SerializeField] private GameObject serverBrowserPanel;

    private void OnEnable()
    {
        leaveButton.onClick.AddListener(HandleLeaveClicked);
    }

    private void OnDisable()
    {
        leaveButton.onClick.RemoveListener(HandleLeaveClicked);
    }

    private async void HandleLeaveClicked()
    {
        if (NetworkSessionManager.Instance != null)
        {
            await NetworkSessionManager.Instance.LeaveGame();
        }

        gameObject.SetActive(false);
        serverBrowserPanel.SetActive(true);
    }
}

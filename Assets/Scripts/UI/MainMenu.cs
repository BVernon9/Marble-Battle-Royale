using UnityEngine;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    [SerializeField] private Button playButton;
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject serverBrowserPanel;

    private void OnEnable()
    {
        playButton.onClick.AddListener(PlayButton);
    }

    private void OnDisable()
    {
        playButton.onClick.RemoveListener(PlayButton);
    }

    public void PlayButton()
    {
        mainMenuPanel.SetActive(false);
        serverBrowserPanel.SetActive(true);
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}

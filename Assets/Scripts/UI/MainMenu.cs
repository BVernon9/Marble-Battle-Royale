using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    public void PlayButton() 
    {
        SceneManager.LoadSceneAsync("MarbleGame");
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}

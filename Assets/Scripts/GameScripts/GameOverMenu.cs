using UnityEngine;
using UnityEngine.SceneManagement;

public class GameOverMenu : MonoBehaviour
{
    private void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;

        if (!string.IsNullOrEmpty(GameManager.DerniereSceneJouee)
            && Application.CanStreamedLevelBeLoaded(GameManager.DerniereSceneJouee))
        {
            SceneManager.LoadScene(GameManager.DerniereSceneJouee);
        }
        else if (Application.CanStreamedLevelBeLoaded("Scene 1"))
        {
            SceneManager.LoadScene("Scene 1");
        }
        else if (Application.CanStreamedLevelBeLoaded("Respawn Until GameOver"))
        {
            SceneManager.LoadScene("Respawn Until GameOver");
        }
        else
        {
            SceneManager.LoadScene(0);
        }
    }

    public void MainMenu()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (Application.CanStreamedLevelBeLoaded("MainMenu"))
        {
            SceneManager.LoadScene("MainMenu");
        }
    }
}

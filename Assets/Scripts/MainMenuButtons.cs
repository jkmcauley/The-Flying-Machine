using Project.Managers;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuButtons : MonoBehaviour
{
    public void LoadGame()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.PlayGame();
            return;
        }

        SceneManager.LoadScene("GameScene");
    }

    public void LoadOptions()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OpenOptions();
            return;
        }

        SceneManager.LoadScene("OptionsScene");
    }

    public void QuitGame()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.QuitApplication();
            return;
        }

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}

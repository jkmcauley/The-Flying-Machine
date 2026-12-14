using Project.Managers;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class OptionsButtons : MonoBehaviour
{
    static readonly Color Gold = new Color(0.99215686f, 0.7607843f, 0.003921569f, 1f);
    static readonly Color Chosen = new Color(0.24739294f, 0.8207547f, 0.12001601f, 1f);

    [SerializeField] GameObject _soundOn;
    [SerializeField] GameObject _soundOff;
    [SerializeField] Image _normalButton;
    [SerializeField] Image _hardButton;

    void OnEnable()
    {
        bool on = AudioManager.Instance == null || AudioManager.Instance.SoundEnabled;
        ShowSound(on);
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayMusic();
        ShowDifficulty();
        if (GameManager.Instance != null && GameManager.Instance.OptionsCoversGame)
            HideSceneCameras();
    }

    public void SetNormal()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.SetNormal();
        ShowDifficulty();
    }

    public void SetHard()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.SetHard();
        ShowDifficulty();
    }

    public void Back()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.BackFromOptions();
        else
            SceneManager.LoadScene("MainMenuScene");
    }

    public void SoundOn()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.SoundOn();
        ShowSound(true);
    }

    public void SoundOff()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.SoundOff();
        ShowSound(false);
    }

    void ShowSound(bool on)
    {
        if (_soundOn != null)
            _soundOn.SetActive(on);
        if (_soundOff != null)
            _soundOff.SetActive(!on);
    }

    void ShowDifficulty()
    {
        bool hard = GameManager.Instance != null
            && GameManager.Instance.CurrentDifficulty == Difficulty.Hard;
        if (_normalButton != null)
            _normalButton.color = hard ? Gold : Chosen;
        if (_hardButton != null)
            _hardButton.color = hard ? Chosen : Gold;
    }

    void HideSceneCameras()
    {
        Camera[] cameras = FindObjectsByType<Camera>(FindObjectsSortMode.None);
        for (int i = 0; i < cameras.Length; i++)
        {
            if (cameras[i] != null && cameras[i].gameObject.scene == gameObject.scene)
                cameras[i].enabled = false;
        }

        AudioListener[] listeners = FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
        for (int i = 0; i < listeners.Length; i++)
        {
            if (listeners[i] != null && listeners[i].gameObject.scene == gameObject.scene)
                listeners[i].enabled = false;
        }

        EventSystem[] systems = FindObjectsByType<EventSystem>(FindObjectsSortMode.None);
        if (systems.Length >= 2)
        {
            for (int i = 0; i < systems.Length; i++)
            {
                if (systems[i] != null && systems[i].gameObject.scene == gameObject.scene)
                    systems[i].gameObject.SetActive(false);
            }
        }

        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        for (int i = 0; i < canvases.Length; i++)
        {
            if (canvases[i] != null && canvases[i].gameObject.scene == gameObject.scene)
                canvases[i].sortingOrder = 100;
        }
    }
}

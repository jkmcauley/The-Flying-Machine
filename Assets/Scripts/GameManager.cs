
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Project.Architecture;


namespace Project.Managers
{
    public enum GameState
    {
        MainMenu,
        OptionsMenu,
        Playing,
        Paused,
        GameOver
    }

    public class GameManager : PersistentSingleton<GameManager>
    {
        public GameState CurrentState { get; private set; }
        public int Score { get; private set; }

        public void AddScore(int points)
        {
            if (points <= 0)
                return;

            Score += points;
        }
        public const int MaxLives = 4;
        public int Lives { get; private set; } = 3;
        public bool WaitingForStart { get; private set; }

        public static bool WaitingToStart => Instance != null && Instance.WaitingForStart;

        GameObject _startPrompt;
        bool _startArmed;

        private void OnEnable()
        {
            if (Instance != null && Instance != this)
                return;


            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            if (Instance != null && Instance != this)
                return;


            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {


        }

        private void OnPlayerDeath(int livesRemaining)
        {
            SetLives(livesRemaining);
            if (Lives <= 0)
                ChangeState(GameState.GameOver);
        }

        private void Start()
        {
            if (Instance != this)
                return;

            ChangeState(GameState.MainMenu);


        }

        private void Update()
        {
            if (WaitingForStart)
            {
                if (!_startArmed && StartPressed())
                    _startArmed = true;
                return;
            }

            if (PausePressed())
            {
                if (CurrentState == GameState.Paused)
                    ResumeGame();
                else
                    PauseGame();
            }
        }

        private void LateUpdate()
        {
            if (!WaitingForStart || !_startArmed)
                return;

            WaitingForStart = false;
            _startArmed = false;
            if (_startPrompt != null)
                _startPrompt.SetActive(false);

            if (CurrentState != GameState.Playing)
                ChangeState(GameState.Playing);
            else
                Time.timeScale = 1f;
        }

        public void HoldForStart()
        {
            WaitingForStart = true;
            _startArmed = false;
            Time.timeScale = 0f;

        }





        static string OreLabel(string oreName)
        {
            if (string.IsNullOrEmpty(oreName))
                return "";

            if (oreName.Length == 1)
                return oreName.ToUpperInvariant();

            return char.ToUpperInvariant(oreName[0]) + oreName.Substring(1);
        }

        public static int PointsFor(string ore)
        {
            switch (ore)
            {
                case "diamond": return 200;
                case "gold": return 150;
                case "silver": return 100;
                case "copper": return 75;
                case "iron": return 50;
                case "coal": return 25;
                default: return 0;
            }
        }

        public void ChangeState(GameState newState)
        {
            CurrentState = newState;

            if (WaitingForStart || CurrentState == GameState.Paused)
                Time.timeScale = 0f;
            else
                Time.timeScale = 1f;
        }

        public void PauseGame()
        {
            if (WaitingForStart || CurrentState != GameState.Playing)
                return;

            ChangeState(GameState.Paused);

        }

        public void ResumeGame()
        {
            if (CurrentState != GameState.Paused)
                return;

            ChangeState(GameState.Playing);

        }

        public void QuitToMenu()
        {

            LoadScene("MainMenuScene");
        }

        public void QuitApplication()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void GrantLife()
        {
            SetLives(Lives + 1);
        }

        public void PlayGame()
        {
            SetLives(3);

            LoadScene("GameScene");
        }

        public void ContinueAfterDeath()
        {


            ChangeState(GameState.GameOver);
            LoadScene("MainMenuScene");
        }

        public void LoadScene(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
                return;

            if (sceneName == "OptionsScene")
                ChangeState(GameState.OptionsMenu);
            else if (IsPlayfield(sceneName))
                ChangeState(GameState.Playing);
            else if (sceneName == "MainMenuScene")
                ChangeState(GameState.MainMenu);

            SceneManager.LoadScene(sceneName);
        }

        void SetLives(int value)
        {
            Lives = Mathf.Clamp(value, 0, MaxLives);

        }

        static bool IsPlayfield(string sceneName)
        {
            return sceneName == "GameScene" || sceneName == "CaveScene";
        }

        static bool StartPressed()
        {
            if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
                return true;

            Mouse mouse = Mouse.current;
            if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))
                return true;

            Touchscreen screen = Touchscreen.current;
            if (screen != null)
            {
                for (int i = 0; i < screen.touches.Count; i++)
                {
                    if (screen.touches[i].press.wasPressedThisFrame)
                        return true;
                }
            }

            for (int i = 0; i < Gamepad.all.Count; i++)
            {
                Gamepad pad = Gamepad.all[i];
                if (pad == null)
                    continue;

                if (pad.buttonSouth.wasPressedThisFrame || pad.buttonNorth.wasPressedThisFrame
                                                        || pad.buttonEast.wasPressedThisFrame ||
                                                        pad.buttonWest.wasPressedThisFrame
                                                        || pad.startButton.wasPressedThisFrame
                                                        || pad.leftShoulder.wasPressedThisFrame ||
                                                        pad.rightShoulder.wasPressedThisFrame)
                    return true;
            }

            return false;
        }

        static bool PausePressed()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                return true;

            for (int i = 0; i < Gamepad.all.Count; i++)
            {
                Gamepad pad = Gamepad.all[i];
                if (pad != null && pad.startButton.wasPressedThisFrame)
                    return true;
            }

            return false;
        }


    }
}

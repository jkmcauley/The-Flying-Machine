
using System.Collections;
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

    public enum Difficulty
    {
        Normal,
        Hard
    }

    public class GameManager : PersistentSingleton<GameManager>
    {
        public GameState CurrentState { get; private set; }
        public int Score { get; private set; }
        public int HighScore => PlayerPrefs.GetInt(HighScoreKey(_difficulty), 0);
        const string LegacyHighScoreKey = "Game.HighScore";
        const string NormalHighScoreKey = "Game.HighScore.Normal";
        const string HardHighScoreKey = "Game.HighScore.Hard";
        public int Health { get; private set; }
        public int MaxHealth { get; private set; }

        public const int MaxLives = 4;
        public int Lives { get; private set; } = 3;
        public bool WaitingForStart { get; private set; }

        public static bool WaitingToStart => Instance != null && Instance.WaitingForStart;
        public Difficulty CurrentDifficulty => _difficulty;
        [SerializeField] private Difficulty _difficulty = Difficulty.Normal;
        [SerializeField] private TextMeshProUGUI _GameoverText;

        GameObject _startPrompt;
        bool _startArmed;
        bool _loading;
        bool _optionsOverGame;
        string _returnScene = "MainMenuScene";
        Image _fade;

        protected override void Awake()
        {
            base.Awake();
            if (Instance == this)
            {
                SplitHighScores();
                ListenForScore();
            }
        }

        static string HighScoreKey(Difficulty mode)
        {
            return mode == Difficulty.Hard ? HardHighScoreKey : NormalHighScoreKey;
        }

        static void SplitHighScores()
        {
            bool normalMissing = !PlayerPrefs.HasKey(NormalHighScoreKey);
            bool hardMissing = !PlayerPrefs.HasKey(HardHighScoreKey);
            if (!normalMissing && !hardMissing)
                return;

            int legacy = PlayerPrefs.GetInt(LegacyHighScoreKey, 0);
            if (normalMissing)
                PlayerPrefs.SetInt(NormalHighScoreKey, legacy);
            if (hardMissing)
                PlayerPrefs.SetInt(HardHighScoreKey, legacy);
            PlayerPrefs.Save();
        }

        public void ResetHighScore()
        {
            if (Instance != this)
                return;

            PlayerPrefs.SetInt(HighScoreKey(_difficulty), 0);
            PlayerPrefs.Save();
        }

        bool CommitHighScore()
        {
            if (Score <= HighScore)
                return false;

            PlayerPrefs.SetInt(HighScoreKey(_difficulty), Score);
            PlayerPrefs.Save();
            return true;
        }

        private void OnEnable()
        {
            if (Instance != null && Instance != this)
                return;

            ListenForScore();
            GameEvents.OnPlayerHealthChanged += StoreHealth;
            GameEvents.OnPlayerDeath += OnPlayerDeath;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void ListenForScore()
        {
            GameEvents.ApplyCoin = AddCoinPoints;
            GameEvents.OnPlayerScoreChanged -= StoreTotal;
            GameEvents.OnPlayerScoreChanged += StoreTotal;
        }

        private void OnDisable()
        {
            if (Instance != null && Instance != this)
                return;

            GameEvents.OnPlayerHealthChanged -= StoreHealth;
            GameEvents.OnPlayerDeath -= OnPlayerDeath;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        protected override void OnDestroy()
        {
            if (Instance == this)
            {
                if (GameEvents.ApplyCoin == AddCoinPoints)
                    GameEvents.ApplyCoin = null;
                GameEvents.OnPlayerScoreChanged -= StoreTotal;
            }

            base.OnDestroy();
        }

        private int AddCoinPoints(int coinPoints)
        {
            if (coinPoints <= 0)
                return Score;

            Score = Mathf.Max(0, Score + coinPoints);
            return Score;
        }

        private void StoreTotal(int coinPoints, int newTotal)
        {
            if (coinPoints <= 0)
                return;

            Score = Mathf.Max(0, newTotal);
        }

        private void StoreHealth(int currentHealth, int maxHealth)
        {
            Health = Mathf.Max(0, currentHealth);
            MaxHealth = Mathf.Max(Health, maxHealth);
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            StartCoroutine(Fade(0f));

            if (!IsPlayfield(scene.name))
                return;

            Background.RunFrozen = false;
            Background.SpeedMultiplier = 1f;
            ApplyDifficulty();
            _resetting = false;
        }

        bool _resetting;

        private void OnPlayerDeath(int livesRemaining)
        {
            SetLives(livesRemaining);
            if (_resetting)
                return;

            if (Lives <= 0)
            {
                ShowGameOver();
                return;
            }

            _resetting = true;
            StartCoroutine(ResetAfterDelay());
        }

        IEnumerator ResetAfterDelay()
        {
            const float maxWait = 1.6f;
            float waited = 0f;
            while (waited < maxWait)
            {
                yield return null;
                waited += Time.unscaledDeltaTime;
                if (waited >= 0.5f && PlayerIsOnGround())
                    break;
            }

            LoadScene("GameScene");
        }

        static bool PlayerIsOnGround()
        {
            FlappyMachineController player = FindAnyObjectByType<FlappyMachineController>();
            if (player == null)
                return true;

            Rigidbody2D body = player.GetComponent<Rigidbody2D>();
            if (body == null)
                return true;

            ContactFilter2D filter = new ContactFilter2D();
            filter.useTriggers = false;
            return body.GetContacts(filter, new Collider2D[4]) > 0;
        }

        void ShowGameOver()
        {
            ChangeState(GameState.GameOver);
            bool newHighScore = CommitHighScore();
            if (_GameoverText == null)
                BindGameOverText();
            if (_GameoverText != null)
            {
                Transform root = _GameoverText.transform.parent;
                if (root != null)
                    root.gameObject.SetActive(true);
                _GameoverText.gameObject.SetActive(true);
            }

            GameEvents.TriggerGameOverScores(Score, HighScore, newHighScore);
        }

        void BindGameOverText()
        {
            TextMeshProUGUI[] labels = FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < labels.Length; i++)
            {
                TextMeshProUGUI label = labels[i];
                if (label != null && label.gameObject.name == "gameovertext")
                {
                    _GameoverText = label;
                    return;
                }
            }
        }

        private void Start()
        {
            if (Instance != this)
                return;

            if (IsPlayfield(SceneManager.GetActiveScene().name))
                ApplyDifficulty();

            ChangeState(GameState.MainMenu);
        }

        void ApplyDifficulty()
        {
            ApplyDifficulty(true);
        }

        void ApplyDifficulty(bool freshRun)
        {
            bool hard = _difficulty == Difficulty.Hard;
            Background.DifficultyMultiplier = hard ? 1.25f : 1f;

            ChunkSpawner spawner = FindAnyObjectByType<ChunkSpawner>();
            if (spawner != null)
            {
                if (hard)
                    spawner.ApplySpawnTiming(40f, 35f, 30f, freshRun);
                else
                    spawner.ApplySpawnTiming(25f, 25f, 20f, freshRun);
            }

            PlayerPower power = FindAnyObjectByType<PlayerPower>();
            if (power != null)
                power.SetDuration(8f);

            PlayerHealth health = FindAnyObjectByType<PlayerHealth>();
            if (health != null)
                health.SetMaxHealth(hard ? 85 : 100, freshRun);
        }

        private void Update()
        {
            if (WaitingForStart)
            {
                if (!_startArmed && StartPressed())
                    _startArmed = true;
                return;
            }

            if (Background.RunFrozen || _optionsOverGame)
                return;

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
            if (_optionsOverGame)
                return;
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

        public void SetNormal()
        {
            _difficulty = Difficulty.Normal;
        }

        public void SetHard()
        {
            _difficulty = Difficulty.Hard;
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
            Score = 0;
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
            if (string.IsNullOrEmpty(sceneName) || _loading)
                return;

            StartCoroutine(FadeAndLoad(sceneName));
        }

        public void OpenOptions()
        {
            if (_loading || _optionsOverGame)
                return;

            if (SceneManager.GetActiveScene().name == "GameScene")
            {
                StartCoroutine(OpenOptionsOverGame());
                return;
            }

            _optionsOverGame = false;
            string from = SceneManager.GetActiveScene().name;
            _returnScene = string.IsNullOrEmpty(from) ? "MainMenuScene" : from;
            LoadScene("OptionsScene");
        }

        public void BackFromOptions()
        {
            if (_optionsOverGame)
            {
                StartCoroutine(CloseOptionsOverGame());
                return;
            }

            LoadScene(string.IsNullOrEmpty(_returnScene) ? "MainMenuScene" : _returnScene);
        }

        public bool OptionsCoversGame => _optionsOverGame;

        IEnumerator OpenOptionsOverGame()
        {
            _loading = true;
            _optionsOverGame = true;
            _returnScene = "GameScene";
            Time.timeScale = 0f;
            yield return Fade(1f);
            SetGameHud(false);
            SceneManager.LoadScene("OptionsScene", LoadSceneMode.Additive);
            Time.timeScale = 0f;
            _loading = false;
        }

        IEnumerator CloseOptionsOverGame()
        {
            _loading = true;
            yield return Fade(1f);
            AsyncOperation unload = SceneManager.UnloadSceneAsync("OptionsScene");
            if (unload != null)
            {
                while (!unload.isDone)
                    yield return null;
            }

            _optionsOverGame = false;
            SetGameHud(true);
            ApplyDifficulty(false);
            yield return Fade(0f);
            Time.timeScale = WaitingForStart ? 0f : 1f;
            _loading = false;
        }

        static void SetGameHud(bool visible)
        {
            Scene game = SceneManager.GetSceneByName("GameScene");
            if (!game.IsValid())
                return;

            GameObject[] roots = game.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] != null && roots[i].name == "Canvas")
                    roots[i].SetActive(visible);
            }
        }

        IEnumerator FadeAndLoad(string sceneName)
        {
            _loading = true;
            yield return Fade(1f);

            if (sceneName == "OptionsScene")
                ChangeState(GameState.OptionsMenu);
            else if (IsPlayfield(sceneName))
                ChangeState(GameState.Playing);
            else if (sceneName == "MainMenuScene")
                ChangeState(GameState.MainMenu);

            SceneManager.LoadScene(sceneName);
            _loading = false;
        }

        IEnumerator Fade(float target)
        {
            EnsureFade();
            float start = _fade.color.a;
            float duration = 0.4f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float alpha = Mathf.Lerp(start, target, Mathf.Clamp01(elapsed / duration));
                _fade.color = new Color(0f, 0f, 0f, alpha);
                yield return null;
            }

            _fade.color = new Color(0f, 0f, 0f, target);
            _fade.raycastTarget = target > 0.5f;
        }

        void EnsureFade()
        {
            if (_fade != null)
                return;

            GameObject canvasObject = new GameObject("SceneFade");
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5000;

            GameObject shadeObject = new GameObject("Black");
            shadeObject.transform.SetParent(canvasObject.transform, false);
            RectTransform rect = shadeObject.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            _fade = shadeObject.AddComponent<Image>();
            _fade.color = new Color(0f, 0f, 0f, 0f);
            _fade.raycastTarget = false;
        }

        void SetLives(int value)
        {
            Lives = Mathf.Clamp(value, 0, MaxLives);

        }

        static bool IsPlayfield(string sceneName)
        {
            return sceneName == "GameScene";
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

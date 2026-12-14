using System;
using Project.Architecture;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace Project.Managers
{
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        [SerializeField] TMP_Text _scoreLabel;
        [SerializeField] Image[] Hearts;
        [SerializeField] Slider _healthBar;
        [SerializeField] TMP_Text _yourScoreLabel;
        [SerializeField] TMP_Text _highScoreLabel;
        [SerializeField] GameObject _gameOverRoot;
        [SerializeField] GameObject _crown;
        [SerializeField] Transform _confetti;
        [SerializeField] GameObject _gameplayHud;
        [SerializeField] GameObject _pauseButton;
        [SerializeField] GameObject _bombWarning;
        bool _listening;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            BindScoreLabel();
            ListenForScore();
        }

        public void OpenOptions()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OpenOptions();
        }

        public void ResetHighScore()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.ResetHighScore();

            int highScore = GameManager.Instance != null ? GameManager.Instance.HighScore : 0;
            WriteHighScore(highScore);
        }

        void OnDestroy()
        {
            if (_listening)
                GameEvents.OnPlayerScoreChanged -= ShowTotal;

            if (Instance == this)
                Instance = null;
        }

        void OnEnable()
        {
            if (Instance != this)
                return;

            BindScoreLabel();
            ListenForScore();
            int score = GameManager.Instance != null ? GameManager.Instance.Score : 0;
            ApplyScore(score);
            GameEvents.OnPlayerDeath -= UpdateLivesUI;
            GameEvents.OnPlayerDeath += UpdateLivesUI;
            int lives = GameManager.Instance != null ? GameManager.Instance.Lives : 3;
            UpdateLivesUI(lives);
            GameEvents.OnPlayerHealthChanged -= ShowHealth;
            GameEvents.OnPlayerHealthChanged += ShowHealth;
            int health = GameManager.Instance != null ? GameManager.Instance.Health : 100;
            int maxHealth = GameManager.Instance != null && GameManager.Instance.MaxHealth > 0
                ? GameManager.Instance.MaxHealth
                : 100;
            ShowHealth(health, maxHealth);
            GameEvents.OnGameOverScores -= ShowGameOverScores;
            GameEvents.OnGameOverScores += ShowGameOverScores;
            ShowGameplay();
        }

        void OnDisable()
        {
            GameEvents.OnPlayerDeath -= UpdateLivesUI;
            GameEvents.OnPlayerHealthChanged -= ShowHealth;
            GameEvents.OnGameOverScores -= ShowGameOverScores;
        }

        void ListenForScore()
        {
            GameEvents.OnPlayerScoreChanged -= ShowTotal;
            GameEvents.OnPlayerScoreChanged += ShowTotal;
            _listening = true;
        }

        void ShowTotal(int coinPoints, int newTotal)
        {
            ApplyScore(newTotal);
        }

        void ApplyScore(int total)
        {
            if (_scoreLabel == null || IsGameOverLabel(_scoreLabel))
            {
                _scoreLabel = null;
                BindScoreLabel();
            }
            if (_scoreLabel == null)
                return;

            _scoreLabel.text = "Score : " + Mathf.Max(0, total);
        }

        void BindScoreLabel()
        {
            if (_scoreLabel != null && IsGameOverLabel(_scoreLabel))
                _scoreLabel = null;
            if (_scoreLabel != null)
                return;

            TMP_Text[] labels = FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            TMP_Text byContents = null;
            for (int i = 0; i < labels.Length; i++)
            {
                TMP_Text label = labels[i];
                if (label == null || IsGameOverLabel(label))
                    continue;

                if (label.gameObject.name == "scoreText")
                {
                    _scoreLabel = label;
                    return;
                }

                if (NameIsScore(label.gameObject.name))
                {
                    _scoreLabel = label;
                    return;
                }

                if (byContents == null && label.text != null &&
                    label.text.IndexOf("Score", StringComparison.OrdinalIgnoreCase) >= 0)
                    byContents = label;
            }

            _scoreLabel = byContents;
        }

        static bool NameIsScore(string objectName)
        {
            if (string.IsNullOrEmpty(objectName))
                return false;

            if (objectName.IndexOf("high", StringComparison.OrdinalIgnoreCase) >= 0)
                return false;
            if (objectName.IndexOf("your", StringComparison.OrdinalIgnoreCase) >= 0)
                return false;

            return objectName.IndexOf("Score", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        static bool IsGameOverLabel(TMP_Text label)
        {
            if (label == null)
                return false;

            string objectName = label.gameObject.name;
            if (!string.IsNullOrEmpty(objectName))
            {
                if (objectName.IndexOf("high", StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
                if (objectName.IndexOf("your", StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }

            Transform parent = label.transform.parent;
            return parent != null && parent.name == "Gameover";
        }

        void ShowGameplay()
        {
            BindGameOver();
            SetGameplayHud(true);
            if (_gameOverRoot != null)
                _gameOverRoot.SetActive(false);
            if (_crown != null)
                _crown.SetActive(false);
            SetConfetti(false);
        }

        void ShowGameOverScores(int score, int highScore, bool newHighScore)
        {
            if (Instance != this)
                return;

            BindGameOver();
            SetGameplayHud(false);
            if (_gameOverRoot != null)
                _gameOverRoot.SetActive(true);
            if (_crown != null)
                _crown.SetActive(true);
            WriteYourScore(score);
            WriteHighScore(highScore);
            SetConfetti(newHighScore);
        }

        void SetGameplayHud(bool visible)
        {
            if (_gameplayHud != null)
                _gameplayHud.SetActive(visible);
            if (_pauseButton != null)
                _pauseButton.SetActive(visible);
            if (!visible && _bombWarning != null)
                _bombWarning.SetActive(false);
        }

        void WriteYourScore(int score)
        {
            if (_yourScoreLabel == null)
                BindGameOver();
            if (_yourScoreLabel != null)
                _yourScoreLabel.text = "Your Score: " + Mathf.Max(0, score);
        }

        void WriteHighScore(int highScore)
        {
            if (_highScoreLabel == null)
                BindGameOver();
            if (_highScoreLabel != null)
                _highScoreLabel.text = "Highscore: " + Mathf.Max(0, highScore) + "  <size=55%>" + DifficultyWord() + "</size>";
        }

        static string DifficultyWord()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentDifficulty == Difficulty.Hard)
                return "Hard";
            return "Normal";
        }

        void SetConfetti(bool play)
        {
            if (_confetti == null)
                BindGameOver();
            if (_confetti == null)
                return;

            ParticleSystem burst = _confetti.GetComponent<ParticleSystem>();
            if (!play)
            {
                if (burst != null)
                    burst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                _confetti.gameObject.SetActive(false);
                return;
            }

            _confetti.gameObject.SetActive(true);
            PlaceConfettiOnCrown();
            ParticleSystem[] systems = _confetti.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < systems.Length; i++)
            {
                PrepareConfetti(systems[i]);
                if (systems[i] == null)
                    continue;

                systems[i].Clear(false);
                systems[i].Play(false);
            }
        }

        void PlaceConfettiOnCrown()
        {
            Camera cam = Camera.main;
            if (cam == null)
                return;

            Vector2 viewport = CrownViewport();
            float viewHeight = cam.orthographicSize * 2f;
            float viewWidth = viewHeight * cam.aspect;
            Vector3 world = cam.transform.position;
            world.x += (viewport.x - 0.5f) * viewWidth;
            world.y += (viewport.y - 0.5f) * viewHeight;
            world.z = 0f;

            _confetti.SetParent(cam.transform, false);
            _confetti.localScale = Vector3.one;
            _confetti.position = world;
            _confetti.rotation = Quaternion.identity;
        }

        Vector2 CrownViewport()
        {
            RectTransform crown = _crown != null ? _crown.GetComponent<RectTransform>() : null;
            Canvas canvas = crown != null ? crown.GetComponentInParent<Canvas>() : null;
            RectTransform canvasRect = canvas != null ? canvas.GetComponent<RectTransform>() : null;
            if (crown == null || canvasRect == null)
                return new Vector2(0.78f, 0.36f);

            Vector3[] crownCorners = new Vector3[4];
            Vector3[] canvasCorners = new Vector3[4];
            crown.GetWorldCorners(crownCorners);
            canvasRect.GetWorldCorners(canvasCorners);
            Vector3 crownCenter = (crownCorners[0] + crownCorners[2]) * 0.5f;
            float width = canvasCorners[2].x - canvasCorners[0].x;
            float height = canvasCorners[2].y - canvasCorners[0].y;
            if (width < 1f || height < 1f)
                return new Vector2(0.78f, 0.36f);

            return new Vector2(
                (crownCenter.x - canvasCorners[0].x) / width,
                (crownCenter.y - canvasCorners[0].y) / height);
        }

        void PrepareConfetti(ParticleSystem system)
        {
            if (system == null)
                return;

            const float pieceSize = 7f;
            const float burstSpeed = 12f;
            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = false;
            main.loop = true;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Local;
            main.startSizeMultiplier = pieceSize;
            main.startColor = ConfettiColors();

            float fastest = main.startSpeed.constantMax;
            if (fastest < 0.01f)
                fastest = main.startSpeed.constant;
            if (fastest > burstSpeed)
                main.startSpeedMultiplier = burstSpeed / fastest;

            float gravity = main.gravityModifier.constantMax;
            if (gravity < 0.01f)
                gravity = main.gravityModifier.constant;
            if (gravity > 1f)
                main.gravityModifierMultiplier = 0.2f;

            ParticleSystemRenderer renderer = system.GetComponent<ParticleSystemRenderer>();
            if (renderer == null || renderer.renderMode == ParticleSystemRenderMode.None)
                return;

            renderer.enabled = true;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            Material material = ConfettiMaterial();
            if (material != null)
                renderer.sharedMaterial = material;
            renderer.sortingOrder = 50;
            renderer.maxParticleSize = 1f;
            renderer.enableGPUInstancing = false;
        }

        static ParticleSystem.MinMaxGradient ConfettiColors()
        {
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1f, 0.2f, 0.25f), 0f),
                    new GradientColorKey(new Color(1f, 0.84f, 0.1f), 0.35f),
                    new GradientColorKey(new Color(0.2f, 0.85f, 0.45f), 0.7f),
                    new GradientColorKey(new Color(0.35f, 0.55f, 1f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(1f, 1f)
                });
            return new ParticleSystem.MinMaxGradient(gradient)
            {
                mode = ParticleSystemGradientMode.RandomColor
            };
        }

        static Material _confettiMaterial;

        static Material ConfettiMaterial()
        {
            if (_confettiMaterial != null)
                return _confettiMaterial;

            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");
            if (shader == null)
                return null;

            _confettiMaterial = new Material(shader);
            _confettiMaterial.SetFloat("_Surface", 1f);
            _confettiMaterial.SetFloat("_Blend", 2f);
            _confettiMaterial.SetFloat("_SrcBlend", 5f);
            _confettiMaterial.SetFloat("_DstBlend", 1f);
            _confettiMaterial.SetFloat("_ZWrite", 0f);
            _confettiMaterial.SetFloat("_ColorMode", 0f);
            _confettiMaterial.SetColor("_BaseColor", Color.white);
            _confettiMaterial.SetColor("_Color", Color.white);
            _confettiMaterial.SetTexture("_BaseMap", SoftDisc());
            _confettiMaterial.SetTexture("_MainTex", _confettiMaterial.GetTexture("_BaseMap"));
            _confettiMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _confettiMaterial.SetOverrideTag("RenderType", "Transparent");
            _confettiMaterial.renderQueue = 3000;
            return _confettiMaterial;
        }

        static Texture2D SoftDisc()
        {
            const int size = 32;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(1f - distance);
                    alpha *= alpha;
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            texture.Apply();
            return texture;
        }

        void BindGameOver()
        {
            if (_gameOverRoot == null)
                _gameOverRoot = FindNamed("Gameover");
            if (_crown == null)
                _crown = FindNamed("CrownImage");
            if (_gameplayHud == null)
                _gameplayHud = FindNamed("HUD");
            if (_pauseButton == null)
                _pauseButton = FindNamed("PauseButton");
            if (_bombWarning == null)
                _bombWarning = FindNamed("BombWarning");

            if (_yourScoreLabel == null || _highScoreLabel == null)
            {
                TMP_Text[] labels = FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                for (int i = 0; i < labels.Length; i++)
                {
                    TMP_Text label = labels[i];
                    if (label == null)
                        continue;

                    if (_yourScoreLabel == null && label.gameObject.name == "yourscore.text")
                        _yourScoreLabel = label;
                    else if (_highScoreLabel == null && label.gameObject.name == "Highscore.text")
                        _highScoreLabel = label;
                }
            }

            if (_confetti == null && _crown != null && _crown.transform.childCount > 0)
                _confetti = _crown.transform.GetChild(0);
        }

        static GameObject FindNamed(string objectName)
        {
            Transform[] transforms = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < transforms.Length; i++)
            {
                Transform transform = transforms[i];
                if (transform != null && transform.name == objectName)
                    return transform.gameObject;
            }

            return null;
        }

        void UpdateLivesUI(int livesRemaining)
        {
            if (Hearts == null)
                return;

            for (int i = 0; i < Hearts.Length; i++)
            {
                Image heart = Hearts[i];
                if (heart == null)
                    continue;

                Color color = heart.color;
                color.a = i < livesRemaining ? 1f : 0.25f;
                heart.color = color;
            }
        }

        void ShowHealth(int currentHealth, int maxHealth)
        {
            if (_healthBar == null)
                BindHealthBar();
            if (_healthBar == null)
                return;

            int max = Mathf.Max(1, maxHealth);
            _healthBar.minValue = 0f;
            _healthBar.maxValue = max;
            _healthBar.value = Mathf.Clamp(currentHealth, 0, max);
        }

        void BindHealthBar()
        {
            Slider[] bars = FindObjectsByType<Slider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < bars.Length; i++)
            {
                Slider bar = bars[i];
                if (bar != null && bar.GetComponent<HealthBar>() != null)
                {
                    _healthBar = bar;
                    return;
                }
            }

            if (bars.Length > 0)
                _healthBar = bars[0];
        }
    }
}

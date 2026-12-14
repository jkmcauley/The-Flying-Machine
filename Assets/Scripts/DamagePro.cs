using Project.Architecture;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Project.Managers
{
    /// <summary>
    /// Pops up the value of the coin just collected. The running total stays on the score display.
    /// </summary>
    public class DamagePro : MonoBehaviour
    {
        const float NumberHeight = 7f;
        const float Rise = 16f;
        const float Lifetime = 0.8f;

        public static DamagePro Instance { get; private set; }

        bool _listening;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
            ListenForScore();
        }

        void OnDestroy()
        {
            if (_listening)
                GameEvents.OnPlayerScoreChanged -= ShowCoin;

            if (Instance == this)
                Instance = null;
        }

        void OnEnable()
        {
            if (Instance != this)
                return;

            ListenForScore();
        }

        void ListenForScore()
        {
            GameEvents.OnPlayerScoreChanged -= ShowCoin;
            GameEvents.OnPlayerScoreChanged += ShowCoin;
            _listening = true;
        }

        void ShowCoin(int coinPoints, int newTotal)
        {
            if (coinPoints <= 0)
                return;

            Vector3 at = PlayerPosition() + Vector3.up * 14f;
            at.x += Random.Range(-2f, 2f);

            GameObject popup = new GameObject("CoinScore");
            popup.transform.position = at;

            Canvas canvas = popup.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 500;
            Camera cam = Camera.main;
            if (cam != null)
            {
                canvas.worldCamera = cam;
                popup.transform.rotation = cam.transform.rotation;
            }

            RectTransform root = popup.GetComponent<RectTransform>();
            root.sizeDelta = new Vector2(200f, 80f);
            root.localScale = Vector3.one * (NumberHeight / 80f);

            GameObject labelObject = new GameObject("Value");
            labelObject.transform.SetParent(popup.transform, false);
            RectTransform rect = labelObject.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Graphic number = CreateNumber(labelObject, coinPoints.ToString());
            CoinScoreFloat motion = popup.AddComponent<CoinScoreFloat>();
            motion.Begin(number, Rise, Lifetime);
        }

        static Vector3 PlayerPosition()
        {
            FlappyMachineController player = FindAnyObjectByType<FlappyMachineController>();
            if (player != null)
                return player.transform.position;

            return Vector3.zero;
        }

        static Graphic CreateNumber(GameObject labelObject, string text)
        {
            Color gold = new Color(1f, 0.86f, 0.2f, 1f);

            if (TMP_Settings.defaultFontAsset != null)
            {
                TextMeshProUGUI tmp = labelObject.AddComponent<TextMeshProUGUI>();
                tmp.text = text;
                tmp.fontSize = 72f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = gold;
                tmp.outlineWidth = 0.25f;
                tmp.outlineColor = new Color(0.15f, 0.08f, 0f, 1f);
                tmp.raycastTarget = false;
                return tmp;
            }

            Text label = labelObject.AddComponent<Text>();
            label.text = text;
            label.font = BuiltinFont();
            label.fontSize = 72;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = gold;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;

            Outline outline = labelObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.15f, 0.08f, 0f, 0.9f);
            outline.effectDistance = new Vector2(2f, -2f);
            return label;
        }

        static Font BuiltinFont()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return font;
        }

        sealed class CoinScoreFloat : MonoBehaviour
        {
            Graphic _graphic;
            Vector3 _start;
            float _rise;
            float _lifetime;
            float _elapsed;
            Color _color;

            public void Begin(Graphic graphic, float rise, float lifetime)
            {
                _graphic = graphic;
                _start = transform.position;
                _rise = rise;
                _lifetime = Mathf.Max(0.05f, lifetime);
                _color = graphic != null ? graphic.color : Color.white;
            }

            void Update()
            {
                _elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(_elapsed / _lifetime);
                transform.position = _start + Vector3.up * (_rise * t);

                if (_graphic != null)
                {
                    Color color = _color;
                    color.a = 1f - t;
                    _graphic.color = color;
                }

                if (t >= 1f)
                    Destroy(gameObject);
            }
        }
    }
}
